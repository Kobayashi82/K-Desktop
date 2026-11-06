using System.Diagnostics;
using KDesktop.Core.Engine;
using KDesktop.Core.Localization;
using KDesktop.Core.Model;
using KDesktop.Core.Platform;

namespace KDesktop.Core.Voice;

/// <summary>
/// Voice orders: listen (while a key is held, or until the speaker goes quiet) → transcribe with Parakeet → pick the
/// command → run it. Nothing listens in between: the microphone is only open during a session.
/// </summary>
public sealed partial class VoiceService : IDisposable
{
    private static readonly TimeSpan EndSilence = TimeSpan.FromMilliseconds(800);
    private static readonly TimeSpan TapLimit = TimeSpan.FromMilliseconds(350);
    private static readonly TimeSpan NothingSaid = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaxSession = TimeSpan.FromSeconds(15);

    private readonly IUiServices _ui;
    private readonly Func<AppConfig> _config;
    private readonly Func<Command, Task> _run;
    private readonly Func<CommandAction, Task> _runAction;
    private readonly MicCapture _mic = new();
    private volatile bool _stopRequested;
    private int _active;

    /// <summary>The voice is on (Settings › Voice) and its models are there: something may listen.</summary>
    public bool Ready => _config().Settings.VoiceEnabled && VoiceModels.Ready;

    /// <summary>Why nothing can listen (off or without models), for an OSD; null: it can.</summary>
    public string? NotReadyText => !_config().Settings.VoiceEnabled ? Loc.T("voice.off") : !VoiceModels.Ready ? Loc.T("voice.noModels") : null;

    /// <param name="run">Runs a chosen command (with the voice trigger source).</param>
    /// <param name="runAction">Runs a single action outside any command (the media orders start and close programs).</param>
    public VoiceService(IUiServices ui, Func<AppConfig> config, Func<Command, Task> run, Func<CommandAction, Task> runAction)
    {
        _ui = ui;
        _config = config;
        _run = run;
        _runAction = runAction;
    }

    public SpeechToText SpeechToText { get; } = new();

    /// <summary>What an order means, when the words name no command (optional model, <see cref="SemanticMatcher"/>).</summary>
    public SemanticMatcher Semantic { get; } = new();

    /// <summary>The wake words recorded by the user (Settings › Voice).</summary>
    public WakeWordStore WakeWords { get; } = new();

    /// <summary>Downloads the models (Settings › Voice).</summary>
    public ModelDownloader Models { get; } = new();

    /// <summary>
    /// What K-Desktop is saying aloud («Decir en voz alta»): heard after a wake word, it is its own voice, not an order (the
    /// app tells it what they say).
    /// </summary>
    public Speech.SelfEcho OwnVoices { get; } = new();

    /// <summary>Frees the recognizer and removes the model files.</summary>
    public void DeleteModels()
    {
        SpeechToText.Unload();
        Semantic.Embedder.Unload();
        ModelDownloader.Delete();
        StateChanged?.Invoke();
    }

    public bool IsListening => _active != 0;

    /// <summary>Raised (any thread) when a session starts or ends.</summary>
    public event Action? StateChanged;

    /// <summary>The commands a voice order can run.</summary>
    public IEnumerable<Command> Commands() => VoiceCommands(_config());

    public static IEnumerable<Command> VoiceCommands(AppConfig config) =>
        config.Commands.Where(c => c.Enabled);

    private CancellationTokenSource? _abort;

    /// <summary>Drops the current session without running anything (Escape).</summary>
    public void Cancel()
    {
        try { _abort?.Cancel(); } catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// One listening session (the voice hotkey, later the wake word). With <paramref name="held"/> it lasts while
    /// that returns true (a quick tap instead switches to «until silence»); without it, until the speaker goes
    /// quiet. A second call during a session ends the first one early, keeping what was said.
    /// </summary>
    public Task ListenAsync(Func<bool>? held) => ListenCoreAsync(held, NothingSaid, brief: false, default);

    private async Task ListenCoreAsync(Func<bool>? held, TimeSpan nothingSaid, bool brief, CancellationToken stop)
    {
        if (Interlocked.CompareExchange(ref _active, 1, 0) != 0)
        {
            if (!brief) _stopRequested = true;
            return;
        }
        using var abort = CancellationTokenSource.CreateLinkedTokenSource(stop);
        _abort = abort;
        try
        {
            if (NotReadyText is { } notReady)
            {
                if (!brief) _ui.ShowOsd(notReady, OsdKind.Warning, TimeSpan.FromSeconds(4), new OsdLook("MicOff24", Topic: OsdTopic.Voice));
                return;
            }
            _stopRequested = false;
            StateChanged?.Invoke();
            await SessionAsync(held, nothingSaid, brief, abort.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Error("Error en la orden de voz", ex);
        }
        finally
        {
            _abort = null;
            _active = 0;
            StateChanged?.Invoke();
            DictateIfAsked();
        }
    }

    /// <param name="nothingSaid">How long to wait for speech before giving up.</param>
    /// <param name="brief">A follow-up listening: when nothing is said, or it is stopped, the OSD just goes away.</param>
    private async Task SessionAsync(Func<bool>? held, TimeSpan nothingSaid, bool brief, CancellationToken abort)
    {
        var settings = _config().Settings;
        PreloadModels(settings); // they load while the user speaks

        var audio = new List<float>(MicCapture.SampleRate * 6);
        using var vad = new VoiceActivity(EndSilence);
        var gate = new object();
        void OnSamples(float[] samples)
        {
            lock (gate)
            {
                audio.AddRange(samples);
                vad.Accept(samples);
            }
        }

        using var osd = _ui.ShowVoiceOsd(Loc.T("voice.listening"));
        ListenSound(settings);
        // A brief listening that hears nothing just goes away: the user did not ask for it.
        void End(string text)
        {
            if (brief) osd.Dispose();
            else osd.Finish(text, OsdKind.Info);
        }
        using var fake = new CancellationTokenSource();
        var simulated = Environment.GetEnvironmentVariable("KDESKTOP_VOICE_FAKE_STREAM") is { Length: > 0 } || Environment.GetEnvironmentVariable("KDESKTOP_VOICE_FAKE") is { Length: > 0 };
        if (simulated)
        {
            // Tests with simulated audio never open the real microphone; KDESKTOP_VOICE_FAKE_SESSION (a .wav) is what is said.
            if (Environment.GetEnvironmentVariable("KDESKTOP_VOICE_FAKE_SESSION") is not { Length: > 0 } said || !File.Exists(said))
            {
                Log.Info("Escucha simulada: la sesión no abre el micrófono");
                End(Loc.T("voice.nothingHeard"));
                return;
            }
            Log.Info($"Escucha simulada: la sesión oye {said}");
            PlayFake(VoiceDiagnostics.ReadWav(said), OnSamples, fake.Token);
        }
        else _mic.Samples += OnSamples;
        using var duck = new DuckScope(Duck(settings));
        try
        {
            _mic.EchoCancel = settings.VoiceEchoCancel;
            if (!simulated) _mic.Start(settings.VoiceMicId);
        }
        catch (Exception ex)
        {
            _mic.Samples -= OnSamples;
            Log.Error("No se pudo abrir el micrófono", ex);
            osd.Finish(Loc.T("voice.micError"), OsdKind.Warning);
            return;
        }

        var watch = Stopwatch.StartNew();
        try
        {
            while (true)
            {
                await Task.Delay(40, CancellationToken.None).ConfigureAwait(false);
                osd.SetLevel(_mic.Level);
                if (abort.IsCancellationRequested)
                {
                    End(Loc.T("voice.cancelled"));
                    return;
                }
                if (_stopRequested) break;
                if (held is not null)
                {
                    if (held()) continue;
                    // A tap rather than a hold: keep listening until the speaker goes quiet.
                    if (watch.Elapsed < TapLimit) held = null;
                    else break;
                }
                bool ended, heard;
                lock (gate) (ended, heard) = (vad.Ended, vad.HeardSpeech);
                if (ended || watch.Elapsed > MaxSession) break;
                if (!heard && watch.Elapsed > nothingSaid) break;
            }
        }
        finally
        {
            fake.Cancel();
            _mic.Samples -= OnSamples;
            if (!simulated) _mic.Stop();
        }

        float[] clip;
        lock (gate)
        {
            vad.Flush();
            clip = Trim(audio, vad.Segments, vad.HeardSpeech);
        }
        if (clip.Length < MicCapture.SampleRate / 5)
        {
            End(Loc.T("voice.nothingHeard"));
            return;
        }

        osd.SetText(Loc.T("voice.thinking"));
        string text;
        try
        {
            text = await Task.Run(() => SpeechToText.Transcribe(clip), CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Error("Error transcribiendo la orden de voz", ex);
            osd.Finish(Loc.T("voice.sttError"), OsdKind.Warning);
            return;
        }
        finally
        {
            // The order is said: the others sound again (before it runs: «pausa» pauses them anyway).
            duck.Dispose();
        }
        if (abort.IsCancellationRequested)
        {
            End(Loc.T("voice.cancelled"));
            return;
        }
        await HandleTextAsync(text, osd).ConfigureAwait(false);
    }

    /// <summary>
    /// The transcribed order (without a leading wake word) → run it, telling the user on the OSD.
    /// </summary>
    private async Task HandleTextAsync(string text, IVoiceOsd osd)
    {
        if (text.Length == 0)
        {
            osd.Finish(Loc.T("voice.notUnderstood"), OsdKind.Warning);
            return;
        }

        // «KDesktop, abre Firefox»: the wake word at the start is not part of the order.
        if (WakeWordVerifier.FindAny(text, WakeWords.Active) is { Start: <= 1 } wake)
        {
            Log.Info($"Voz: palabra de activación «{wake.Word.Name}» ({wake.Score:0.00}) al principio de la orden");
            text = wake.Rest;
            if (text.Length == 0)
            {
                osd.Finish(Loc.T("voice.wakeOnly", wake.Word.Name), OsdKind.Info);
                return;
            }
        }

        await RunTextAsync(text, osd).ConfigureAwait(false);
    }

    /// <summary>The spoken order → the command → run it, telling the user on the OSD.</summary>
    private async Task RunTextAsync(string text, IVoiceOsd osd) => await RunPlanAsync(await PlanAsync(text, Commands().ToList()).ConfigureAwait(false), osd).ConfigureAwait(false);

    /// <summary>What to run for a text: the words, then (if they name nothing clearly) the meaning. Off the caller's thread.</summary>
    private Task<IntentPlan> PlanAsync(string text, IReadOnlyCollection<Command> commands)
    {
        var media = MediaEnabled;
        var dictation = _config().Settings.DictationVoice;
        return Task.Run(() => IntentMatcher.Plan(text, commands, media, Semantic, dictation));
    }

    /// <summary>How long the models stay in memory without use (0 = «Nunca»: they stay loaded).</summary>
    private static TimeSpan UnloadAfter(AppSettings settings) =>
        settings.VoiceUnloadMinutes <= 0 ? Timeout.InfiniteTimeSpan : TimeSpan.FromMinutes(settings.VoiceUnloadMinutes);

    private bool? _appliedEnabled;

    /// <summary>
    /// The voice options changed (call after the wake words were refreshed, so Parakeet is no longer pinned). The voice
    /// switched off frees both models at once, whatever «Nunca» says. Switched on, the wake words load Parakeet again.
    /// </summary>
    public void ApplySettings(AppSettings settings)
    {
        var enabled = settings.VoiceEnabled;
        SpeechToText.IdleUnload = UnloadAfter(settings);
        Semantic.IdleUnload = enabled ? UnloadAfter(settings) : TimeSpan.FromMinutes(10);
        if (_appliedEnabled == enabled) return;
        var wasEnabled = _appliedEnabled;
        _appliedEnabled = enabled;
        if (enabled || wasEnabled is null) return;
        Task.Run(() =>
        {
            SpeechToText.Unload();
            Semantic.Embedder.Unload();
        });
    }

    /// <summary>Parakeet and the meaning model load in the background while the user is still speaking.</summary>
    private void PreloadModels(AppSettings settings)
    {
        var idle = UnloadAfter(settings);
        SpeechToText.IdleUnload = idle;
        Semantic.IdleUnload = idle;
        SpeechToText.Preload();
        Semantic.Preload(Commands().ToList(), settings.VoiceMedia, settings.DictationVoice);
    }

    /// <summary>The built-in media orders are on (Settings › Multimedia).</summary>
    private bool MediaEnabled => _config().Settings.VoiceMedia;

    /// <summary>Runs what the order asked for (one command or several, in order), telling the user on the OSD.</summary>
    private async Task RunPlanAsync(IntentPlan plan, IVoiceOsd osd)
    {
        var whole = plan.Whole;
        var text = whole.Text;
        Log.Info($"Voz → {(plan.Parts.Count == 0 ? "nada" : string.Join(" + ", plan.Parts.Select(p => p.Winner!.Describe)))} · " +
                 string.Join(", ", whole.Candidates.Select(c => $"{c.Describe} {c.Score:0.00}")) +
                 (plan.Parts.Count > 1 || plan.Unmatched.Count > 0
                     ? " · por partes: " + string.Join(" | ", plan.Parts.Select(p => $"«{p.Text}» → {p.Winner!.Describe} {p.Confidence:0.00}")
                         .Concat(plan.Unmatched.Select(u => $"«{u}» → nada")))
                     : "") +
                 (whole.Note is { } note ? " · " + note : ""));
        var heard = $"«{text}»";
        if (plan.Parts.Count == 0)
        {
            var unsure = whole.Candidates.Count > 0 && whole.Confidence >= 0.6;
            var why = unsure ? Loc.T("voice.unsure", text, whole.Candidates[0].Name) : Loc.T("voice.noMatch", text);
            osd.Finish(why, OsdKind.Warning);
            History?.Add(new HistoryEntry(DateTime.Now, null, heard, TriggerSource.Voice, null, RunOutcome.NotUnderstood,
                unsure ? Loc.T("history.voiceUnsure", whole.Candidates[0].Name) : null, 0));
            return;
        }
        if (plan.Parts is [{ Winner.Media: { } single }] && plan.Unmatched.Count == 0)
        {
            // A media order says how it went («Volumen: 30 %», «No suena nada»).
            OrderRun?.Invoke(plan.Parts[0].Winner!);
            var started = Environment.TickCount64;
            var (message, kind) = await RunMediaAsync(single).ConfigureAwait(false);
            osd.Finish(Loc.T("voice.running", text, message), kind);
            History?.Add(new HistoryEntry(DateTime.Now, null, plan.Parts[0].Winner!.Name, TriggerSource.Voice, heard,
                kind == OsdKind.Warning ? RunOutcome.Error : RunOutcome.Ok, message, (int)(Environment.TickCount64 - started)));
            return;
        }
        if (plan.Parts.Count == 1 && plan.Unmatched.Count == 0)
            osd.Finish(Loc.T("voice.running", text, plan.Parts[0].Winner!.Name), OsdKind.Success);
        else
            osd.Finish(Loc.T("voice.runningMany", string.Join(" · ", plan.Parts.Select(p => p.Winner!.Name)))
                       + (plan.Unmatched.Count > 0 ? "\n" + Loc.T("voice.partNotUnderstood", string.Join("», «", plan.Unmatched)) : ""),
                       plan.Unmatched.Count > 0 ? OsdKind.Warning : OsdKind.Success);
        foreach (var part in plan.Parts) OrderRun?.Invoke(part.Winner!);
        // Not awaited: a command may take long (a countdown, a macro) and the next order — «cancela» — must be heard.
        _ = Task.Run(async () =>
        {
            using var origin = ExecutionHistory.Describe(heard);
            foreach (var part in plan.Parts)
            {
                try
                {
                    if (part.Winner!.Media is { } media) await RunMediaAsync(media).ConfigureAwait(false);
                    else await _run(part.Winner.Command!).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Log.Error($"Error ejecutando «{part.Winner!.Name}» por voz", ex);
                }
            }
        });
    }

    // ── wake word ────────────────────────────────────────────────────────

    private readonly object _featuresGate = new();
    private OwwFeatures? _features;

    /// <summary>openWakeWord's feature models, loaded on first use and shared (ONNX sessions are thread-safe).</summary>
    public OwwFeatures Features
    {
        get
        {
            lock (_featuresGate) return _features ??= new OwwFeatures();
        }
    }

    /// <summary>How long, after the wake word, the user may wait before starting the order.</summary>
    private static readonly TimeSpan WaitForOrder = TimeSpan.FromSeconds(5);

    /// <summary>How long the order may still take after something that was not one (the end of the word, a noise).</summary>
    private static readonly TimeSpan WaitAfterPause = TimeSpan.FromSeconds(3);

    /// <summary>The order alone has this many words more than with the wake word in front: the latter lost some.</summary>

    /// <summary>
    /// The always-on detector heard <paramref name="word"/> (phase 1, <paramref name="score"/>). Phase 2: Parakeet
    /// transcribes the word alone (trimmed, as in the set-up) and it must sound like the word; when the detector is very
    /// sure, a somewhat looser transcription is enough. Then the order: <paramref name="capture"/> has been recording
    /// since the trigger without a gap, so it may already be on its way or come after a pause («Escuchando…»).
    /// </summary>
    public async Task HandleWakeAsync(WakeWord word, double score, WakeCapture capture)
    {
        if (Interlocked.CompareExchange(ref _active, 1, 0) != 0)
        {
            capture.Stop();
            return;
        }
        using var abort = new CancellationTokenSource();
        _abort = abort;
        _stopRequested = false;
        var wakeAt = DateTime.Now;
        try
        {
            if (!Ready) return;
            var settings = _config().Settings;
            PreloadModels(settings);

            // Nothing shows, sounds or turns the music down until the word is confirmed (5.0.200): most triggers are not
            // the word (some 85 a day, from videos and films), and Parakeet stays loaded while listening (the check takes
            // a moment). The capture records meanwhile, so the order that follows is not lost.
            Task<string> TranscribeWord(float[] clip) => Task.Run(() => SpeechToText.Transcribe(clip));

            // Phase 2, on the word itself.
            var sure = score >= word.DetectorThreshold + 0.25;
            bool Accepted(double verification) =>
                verification >= word.EffectiveThreshold
                || (sure && verification >= word.EffectiveThreshold - 0.15)
                || (settings.VoiceWakeTrust && score >= Math.Max(0.9, word.DetectorThreshold + 0.25));
            var wordClip = LastUtterance(capture.Preroll);
            var wordText = wordClip.Length > 0 ? await TranscribeWord(wordClip).ConfigureAwait(false) : "";
            var match = WakeWordVerifier.Find(wordText, word);
            if (!Accepted(match?.Score ?? 0) && capture.Preroll.Length > 0)
            {
                // With sound in the background (what the echo canceller leaves of music, a noisy room) the speech
                // detector may cut the word badly: the last moments as they are, uncut.
                var tail = capture.Preroll[Math.Max(0, capture.Preroll.Length - MicCapture.SampleRate * 8 / 5)..];
                var tailText = await TranscribeWord(tail).ConfigureAwait(false);
                if (WakeWordVerifier.Find(tailText, word) is { } tailMatch && tailMatch.Score > (match?.Score ?? 0))
                {
                    Log.Info($"Palabra de activación «{word.Name}»: recortada «{wordText}», entera «{tailText}»");
                    (wordClip, wordText, match) = (tail, tailText, tailMatch);
                }
            }
            // K-Desktop saying the word itself («Decir en voz alta»): the words around it are its sentence.
            if (OwnVoices.IsEcho(wordText, wakeAt, out var echoed))
            {
                Log.Info($"Palabra de activación «{word.Name}» descartada: «{wordText}» es la voz de K-Desktop («{echoed}»)");
                return;
            }
            var verification = match?.Score ?? 0;
            var accepted = Accepted(verification);
            // The detector very sure but the word alone not understood (alone and with music behind, Parakeet may take it
            // for another language): it is confirmed afterwards with the order, transcribed together with it.
            var provisional = !accepted && sure;
            if (!accepted && !provisional)
            {
                Log.Info($"Palabra de activación «{word.Name}» descartada por la verificación: «{wordText}» → {verification:0.00} " +
                         $"(necesita {word.EffectiveThreshold:0.00}{(sure ? $" o {word.EffectiveThreshold - 0.15:0.00} con el detector tan seguro" : "")}; detector {score:0.00})");
                return;
            }
            // Said in passing («le estaba enseñando a mi hermano el KDesktop»): it is being talked about, not to.
            if (accepted && match is not null && WakeWordVerifier.SaidInPassing(wordText, match))
            {
                Log.Info($"Palabra de activación «{word.Name}» descartada: en «{wordText}» se habla de él, no se le habla");
                return;
            }
            Log.Info($"Palabra de activación «{word.Name}»: detector {score:0.00}, verificación «{wordText}» {verification:0.00}" +
                     (provisional ? " (dudosa: se confirmará con la orden)" : ""));
            // Turned down now, so the order that follows is heard over the music.
            using var duck = new DuckScope(Duck(settings));
            WakeHeard?.Invoke(word);
            StateChanged?.Invoke();

            // The order: until the speaker goes quiet, or nothing said in a few seconds. The detector fires before the
            // word is over, so what comes first may be only its last syllable: if that says nothing, the order may
            // still come after a pause («KDesktop… apaga el ordenador») and the listening goes on.
            using var osd = _ui.ShowVoiceOsd(Loc.T("voice.listening"));
            ListenSound(settings);
            var commands = Commands().ToList();
            (List<IntentPlan> Plans, bool Confirmed)? found = null;
            static bool IsOrder((List<IntentPlan> Plans, bool Confirmed) f) => f.Plans.Any(p => p.Parts.Count > 0);
            var checkedSegments = 0;
            var waitFrom = TimeSpan.Zero;
            // Stage 5.7: at each short pause, what was said so far is already transcribed; if the order ends there, that
            // is used instead of transcribing it again after the end silence.
            var guessedPauses = 0;
            (List<(int Start, int Length)> Segments, Task<(List<IntentPlan>, bool)> Plans)? guess = null;
            while (true)
            {
                await Task.Delay(40, CancellationToken.None).ConfigureAwait(false);
                osd.SetLevel(capture.Level);
                if (abort.IsCancellationRequested)
                {
                    osd.Finish(Loc.T("voice.cancelled"), OsdKind.Info);
                    return;
                }
                if (_stopRequested || capture.Elapsed > MaxSession) break;
                if (capture.SegmentCount <= checkedSegments && capture.PauseCount > guessedPauses)
                {
                    guessedPauses = capture.PauseCount;
                    if (capture.Guess() is { } sofarGuess)
                        guess = (sofarGuess.Segments, OrderPlansAsync(sofarGuess.Audio, sofarGuess.Segments, checkedSegments));
                }
                if (capture.SegmentCount > checkedSegments)
                {
                    var (sofar, finished) = capture.Snapshot();
                    if (guess is { } ready && WakeCapture.SameSpeech(ready.Segments, finished))
                    {
                        found = await ready.Plans.ConfigureAwait(false);
                        Log.Info("Voz: la orden ya estaba transcrita en la pausa");
                    }
                    else found = await OrderPlansAsync(sofar, finished, checkedSegments).ConfigureAwait(false);
                    guess = null;
                    if (!found.Value.Confirmed || IsOrder(found.Value)) break;
                    Log.Info("Voz: lo oído tras la palabra no es una orden (" + string.Join(" | ", found.Value.Plans.Select(p => $"«{p.Whole.Text}»")) +
                             "); se sigue escuchando");
                    checkedSegments = finished.Count;
                    waitFrom = capture.Elapsed;
                    continue;
                }
                if (checkedSegments == 0 && !capture.HeardSpeech && capture.Elapsed > WaitForOrder) break;
                if (checkedSegments > 0 && !capture.Speaking && capture.Elapsed - waitFrom > WaitAfterPause) break;
            }
            var (after, segments) = capture.Stop();
            osd.SetText(Loc.T("voice.thinking"));
            if (found is null || segments.Count > checkedSegments && !IsOrder(found.Value))
                found = await OrderPlansAsync(after, segments, checkedSegments).ConfigureAwait(false);
            duck.Dispose();
            if (!found.Value.Confirmed)
            {
                osd.Finish(Loc.T("voice.nothingHeard"), OsdKind.Info);
                return;
            }
            if (abort.IsCancellationRequested)
            {
                osd.Finish(Loc.T("voice.cancelled"), OsdKind.Info);
                return;
            }
            // What followed the word is what K-Desktop was saying: its own voice, not an order.
            var heardText = found.Value.Plans.MaxBy(p => p.Score)?.Whole.Text;
            if (heardText is not null && OwnVoices.IsEcho(heardText, wakeAt, out var echo))
            {
                Log.Info($"Voz: «{heardText}» tras «{word.Name}» es la voz de K-Desktop («{echo}»): se ignora");
                osd.Finish(Loc.T("voice.nothingHeard"), OsdKind.Info);
                return;
            }
            var plans = found.Value.Plans;
            if (plans.Count == 0)
            {
                osd.Finish(Loc.T("voice.nothingHeard"), OsdKind.Info);
                return;
            }
            Log.Info("Voz: orden tras la palabra, opciones: " + string.Join(" | ", plans.Select(p => $"«{p.Whole.Text}» {p.Score:0.00}")));
            await RunPlanAsync(plans.MaxBy(p => p.Score)!, osd).ConfigureAwait(false);

            // What to take as the order: what came after the trigger (and, after a pause, only what came after the
            // pause); or, said without a pause, the word and the order transcribed together with the word cut out; or
            // the start of the order caught in the word's own clip.
            async Task<(List<IntentPlan>, bool)> OrderPlansAsync(float[] audio, List<(int Start, int Length)> parts, int fresh)
            {
                var options = new List<string>();
                var confirmed = !provisional;
                if (!provisional && match?.Rest is { Length: > 0 } inWord) options.Add(inWord);
                if (parts.Count > 0)
                {
                    var orderClip = Span(audio, parts, 0);
                    var whole = await Task.Run(() => SpeechToText.Transcribe(orderClip)).ConfigureAwait(false);
                    options.Add(whole);
                    if (fresh > 0 && fresh < parts.Count)
                    {
                        var afterPause = Span(audio, parts, fresh);
                        var afterPauseText = await Task.Run(() => SpeechToText.Transcribe(afterPause)).ConfigureAwait(false);
                        options.Add(afterPauseText);
                    }
                    var joined = new float[wordClip.Length + orderClip.Length];
                    wordClip.CopyTo(joined, 0);
                    orderClip.CopyTo(joined, wordClip.Length);
                    var full = await Task.Run(() => SpeechToText.Transcribe(joined)).ConfigureAwait(false);
                    if (WakeWordVerifier.Find(full, word) is { } cut && cut.Score >= word.EffectiveThreshold - 0.15)
                    {
                        confirmed = true;
                        if (cut.Rest.Length > 0) options.Add(cut.Rest);
                    }
                    if (provisional) Log.Info($"Palabra de activación «{word.Name}» con la orden: «{full}» → {(confirmed ? "confirmada" : "no está")}");
                }
                var plans = new List<IntentPlan>();
                foreach (var option in options.Select(o => o.Trim()).Where(o => o.Any(char.IsLetterOrDigit)).Distinct())
                    plans.Add(await PlanAsync(option, commands).ConfigureAwait(false));
                return (plans, confirmed);
            }

        }
        catch (Exception ex)
        {
            Log.Error("Error tras la palabra de activación", ex);
        }
        finally
        {
            capture.Stop();
            _abort = null;
            _active = 0;
            StateChanged?.Invoke();
            DictateIfAsked();
        }
    }

    /// <summary>Tests only: <paramref name="audio"/> in real time as if from the microphone (in 30 ms pieces), then silence.</summary>
    private static void PlayFake(float[] audio, Action<float[]> samples, CancellationToken stop) => Task.Run(async () =>
    {
        var watch = Stopwatch.StartNew();
        var sent = 0L;
        while (!stop.IsCancellationRequested)
        {
            await Task.Delay(30, CancellationToken.None).ConfigureAwait(false);
            var due = watch.ElapsedMilliseconds * MicCapture.SampleRate / 1000 - sent;
            if (due <= 0) continue;
            var chunk = new float[due];
            for (var i = 0; i < chunk.Length; i++) chunk[i] = sent + i < audio.Length ? audio[sent + i] : 0;
            sent += due;
            samples(chunk);
        }
    }, CancellationToken.None);

    /// <summary>The order's audio from segment <paramref name="first"/> to the last, a little silence around it.</summary>
    private static float[] Span(float[] audio, List<(int Start, int Length)> segments, int first)
    {
        var pad = MicCapture.SampleRate / 5;
        var from = Math.Max(0, segments[first].Start - pad);
        var to = Math.Min(audio.Length, segments[^1].Start + segments[^1].Length + pad);
        return audio[from..to];
    }

    /// <summary>
    /// «I'm listening» (Settings › Voz): short, so it is over before the order starts; the echo canceller takes it out of
    /// the microphone like any other sound of the PC.
    /// </summary>
    private static void ListenSound(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.VoiceListenSound)) return;
        try { Sounds.Play(settings.VoiceListenSound); }
        catch (Exception ex) { Log.Warn($"No se pudo reproducir el sonido de escucha: {ex.Message}"); }
    }

    /// <summary>The other programs turned down while an order is said (Settings › Voz), or null.</summary>
    private static AudioDucker? Duck(AppSettings settings) =>
        settings.VoiceDuck && settings.VoiceDuckLevel < 100 ? AudioDucker.Duck(settings.VoiceDuckLevel / 100.0) : null;

    /// <summary>The volume turned down for one order: put back as soon as it has been said, or when the order ends.</summary>
    private sealed class DuckScope(AudioDucker? ducker) : IDisposable
    {
        private AudioDucker? _ducker = ducker;
        public void Dispose() => Interlocked.Exchange(ref _ducker, null)?.Dispose();
    }

    /// <summary>The last stretch of speech in <paramref name="audio"/> (the wake word), a little silence around it.</summary>
    private static float[] LastUtterance(float[] audio)
    {
        var segments = WakeWordRecorder.Segments(audio);
        if (segments.Count == 0) return audio[Math.Max(0, audio.Length - MicCapture.SampleRate * 6 / 5)..];
        var pad = MicCapture.SampleRate / 8;
        var (start, length) = segments[^1];
        return audio[Math.Max(0, start - pad)..Math.Min(audio.Length, start + length + pad)];
    }

    /// <summary>Raised (any thread) for each order run by voice (statistics).</summary>
    public event Action<IntentCandidate>? OrderRun;

    /// <summary>The «Registro»: orders not understood and built-in media orders go there too (commands, by the engine).</summary>
    public ExecutionHistory? History { get; set; }

    /// <summary>Raised (any thread) when a wake word passed both phases.</summary>
    public event Action<WakeWord>? WakeHeard;

    /// <summary>
    /// The audio to transcribe: from a little before the first speech to a little after the last. Without detected
    /// speech, all of it when the key was held (VAD may miss a single short word), else nothing.
    /// </summary>
    private static float[] Trim(List<float> audio, List<(int Start, int Length)> segments, bool heard)
    {
        if (segments.Count == 0) return heard ? audio.ToArray() : [];
        var pad = MicCapture.SampleRate * 3 / 10;
        var start = Math.Clamp(segments[0].Start - pad, 0, audio.Count);
        var end = Math.Clamp(segments[^1].Start + segments[^1].Length + pad, start, audio.Count);
        return audio.GetRange(start, end - start).ToArray();
    }

    public void Dispose()
    {
        Models.Dispose();
        _mic.Dispose();
        SpeechToText.Dispose();
        Semantic.Dispose();
        WakeWords.Dispose();
        lock (_featuresGate) _features?.Dispose();
    }
}
