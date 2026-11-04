using System.Text.Json.Nodes;
using KDesktop.Assistant.Host.Audio;
using KDesktop.Assistant.Host.Engine;
using KDesktop.Assistant.Voice;
using KDesktop.Core;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Assistant.Voice;
using KDesktop.Core.Localization;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// The voice of the assistant (stage 5.4): what it answers is said aloud, sentence by sentence, while the AI still writes
/// it (<see cref="Ahead"/>), and the rest when the answer is final (<see cref="SayAsync"/>). One synthesis at a time (the
/// processor), one sentence after another, through the process's mixer, with the voice of Options → Assistant → Voz.
/// </summary>
internal sealed class ModuleVoice : IDisposable
{
    private readonly AssistantRuntime _runtime;
    private readonly ModulePersonal _personal;
    private readonly Lock _gate = new();
    private Speaker? _speaker;
    private volatile VoiceSettings _settings = new();
    private double _volume = 1;
    private CancellationTokenSource? _test;

    /// <summary>How often a sentence playing follows the listening volume.</summary>
    private static readonly TimeSpan GainEvery = TimeSpan.FromMilliseconds(50);

    public ModuleVoice(AssistantRuntime runtime, ModulePersonal personal)
    {
        _runtime = runtime;
        _personal = personal;
    }

    public Speech Speech { get; } = new();

    /// <summary>To K-Desktop: the voice of an answer for the phone that asked (<see cref="SpeechAudioMessage"/>).</summary>
    public Action<PipeMessage>? Send { get; set; }

    /// <summary>Where its answers sound now: <c>phone</c> or <c>both</c>; null: on the PC.</summary>
    private volatile string? _route;

    /// <summary>
    /// An order came from the phone wanting the answer there (<see cref="HeardMessage.Speak"/>), or the order is over (null):
    /// the turns that start meanwhile sound there.
    /// </summary>
    public void Route(string? speak)
    {
        _route = speak is HeardMessage.SpeakPhone or HeardMessage.SpeakBoth && Send is not null ? speak : null;
    }

    /// <summary>Most of a sentence in one message to K-Desktop (16-bit samples in base64, well under the pipe's line).</summary>
    private const double MaxPieceSeconds = 4;

    /// <summary>How the assistant speaks now: Options → Assistant → Voz.</summary>
    public VoiceSettings SettingsFor() => _settings;

    /// <summary>The language it speaks in: the process's.</summary>
    private static string LanguageOf() => Loc.Instance.Language;

    /// <summary>Options → Assistant → Voice (<c>config</c> section <c>voice</c>).</summary>
    public void Configure(JsonObject? voice)
    {
        if (voice is null) return;
        if (voice["piperFolders"] is JsonArray folders) PiperModels.UseFolders(folders.Select(f => f?.GetValue<string>() ?? string.Empty));
        if (voice["kokoroFolders"] is JsonArray kokoro) KokoroModels.UseFolders(kokoro.Select(f => f?.GetValue<string>() ?? string.Empty));
        var engine = VoiceSettings.ParseEngine(voice["engine"]?.GetValue<string>()) ?? SpeechEngineKind.Paradee;
        _settings = new VoiceSettings(engine, voice["kokoroVoice"]?.GetValue<string>(), voice["speed"]?.GetValue<double>() ?? 1,
            PiperVoice: voice["piperVoice"]?.GetValue<string>(), ParadeeVoice: voice["paradeeVoice"]?.GetValue<string>());
        Speech.ReleaseOthers(_settings);
        _volume = Math.Clamp(voice["volume"]?.GetValue<double>() ?? 1, 0, 1);
        Log.Info($"Asistente: voz {engine} (habla ahora: {Speech.Resolve(Loc.Instance.Language, _settings) != SpeechEngineKind.Off}), velocidad {_settings.Speed:0.00}, volumen {_volume:0.00}");
    }

    /// <summary>How loud the voice plays now: Options' volume.</summary>
    private double VolumeOf() => _volume;

    /// <summary>How loud its voice stays while you talk to it (K-Desktop listening): enough to know it was still talking.</summary>
    public const double ListeningGain = 0.2;

    /// <summary>K-Desktop is listening to the user now.</summary>
    private volatile bool _listening;

    /// <summary>K-Desktop listens: while it does, its voice steps back.</summary>
    public void Listening(bool active) => _listening = active;

    /// <summary>How loud its voice plays now.</summary>
    private double GainFor() => VolumeOf() * (_listening ? ListeningGain : 1);

    /// <summary>
    /// Options → Voz → «Probar»: <paramref name="say"/> says <paramref name="text"/> in a turn of its own, even with something
    /// full screen. A new test or <see cref="StopTest"/> stops the one before.
    /// </summary>
    public void Test(string text, Func<string, string, CancellationToken, Task> say)
    {
        var turn = "test-" + Guid.NewGuid().ToString("N")[..8];
        var stop = new CancellationTokenSource();
        Interlocked.Exchange(ref _test, stop)?.Cancel();
        Log.Info($"Asistente: prueba de voz: «{text}»");
        _ = say(turn, text, stop.Token).ContinueWith(_ =>
        {
            Interlocked.CompareExchange(ref _test, null, stop);
            stop.Dispose();
        }, TaskScheduler.Default);
    }

    /// <summary>Stops the test of Options that is sounding, if any.</summary>
    public void StopTest()
    {
        if (Interlocked.Exchange(ref _test, null) is not { } test) return;
        try { test.Cancel(); }
        catch (ObjectDisposedException) { return; }
        Log.Info("Asistente: prueba de voz parada");
    }

    /// <summary>Whether a turn is said aloud: a voice that can speak now and the sound on.</summary>
    private bool SpeaksNow(string turn)
    {
        // Asked from the phone: it is said there, whatever the PC's sound.
        if (_route is not null && _settings.Engine != SpeechEngineKind.Off) return true;
        return SpeaksOnPc(turn);
    }

    /// <summary>Whether it sounds on the PC: a voice chosen and the sound on.</summary>
    private bool SpeaksOnPc(string turn) => Speaks;

    /// <summary>How the voice is, for Options → Assistant → Voice.</summary>
    public VoiceStateMessage State()
    {
        var language = Loc.Instance.Language;
        var engine = _runtime.Audio.Enabled ? Speech.Resolve(language, _settings) : SpeechEngineKind.Off;
        return new VoiceStateMessage(engine.ToString().ToLowerInvariant(), Speech.Kokoro.IsLoaded, Speech.Piper.Loaded);
    }

    /// <summary>Whether answers are said aloud at all now (a voice chosen and the sound on).</summary>
    private bool Speaks => _settings.Engine != SpeechEngineKind.Off && _runtime.Audio.Enabled;

    /// <summary>The AI is thinking: Kokoro's model loads meanwhile, so the first sentence does not wait for it.</summary>
    public void Warm()
    {
        if (!Speaks) return;
        Speech.Warm(LanguageOf(), SettingsFor());
    }

    /// <summary>
    /// More of an answer being written (any thread): its finished sentences start being said. A new turn replaces the
    /// one before.
    /// </summary>
    public void Ahead(string turn, string textSoFar)
    {
        if (!SpeaksNow(turn)) return;
        var speaker = For(turn);
        foreach (var sentence in speaker.Splitter.Feed(textSoFar)) speaker.Queue(sentence);
    }

    /// <summary>
    /// A few words before a turn's answer («Un momento.»): queued on that turn's speaker without going through what the
    /// answer's text says, so it does not count as part of it.
    /// </summary>
    public void Preface(string turn, string phrase)
    {
        if (!SpeaksNow(turn)) return;
        Log.Info($"Asistente: «K-Desktop» piensa: «{phrase}»");
        For(turn).Queue(phrase);
    }

    /// <summary>
    /// The final answer: what was not said yet is said (all of it again if it is not what was being said). Completes when
    /// it has been said, or stopped (<paramref name="cancellationToken"/>, another turn).
    /// </summary>
    public Task SayAsync(string turn, string text, CancellationToken cancellationToken)
    {
        if (!SpeaksNow(turn)) return Task.CompletedTask;
        var speaker = For(turn);
        var rest = speaker.Splitter.Finish(text, out var diverged);
        if (diverged)
        {
            // Replaced (by the exact sentences of a tool, for example): what was going to be said goes; the final one, whole.
            speaker.Stop();
            speaker = For(turn + "+");
            rest = speaker.Splitter.Finish(text, out _);
        }
        Log.Info($"Asistente: respuesta final de «K-Desktop»: {rest.Count} frase(s) por decir{(diverged ? " (cambió: se dice entera)" : "")}");
        foreach (var sentence in rest) speaker.Queue(sentence);
        speaker.Close();
        cancellationToken.Register(speaker.Stop);
        return speaker.Done;
    }

    /// <summary>Stops what it is saying (it was cancelled).</summary>
    public void Stop()
    {
        Speaker? speaker;
        lock (_gate) (speaker, _speaker) = (_speaker, null);
        speaker?.Stop();
    }

    /// <summary>
    /// <c>voice</c> <c>render</c> (telegram, phase 5.2): <paramref name="text"/> in its voice, as it is set, back to K-Desktop as <see cref="SpeechAudioMessage"/> with <paramref name="turn"/> and then
    /// <see cref="SpeechEndMessage"/> (<c>stopped</c> when there is no voice). Nothing sounds and nobody moves.
    /// </summary>
    public void Render(string turn, string text)
    {
        if (Send is not { } send) return;
        _ = Task.Run(async () =>
        {
            var index = 0;
            var ok = false;
            try
            {
                var language = LanguageOf();
                var settings = SettingsFor();
                if (Speech.Resolve(language, settings) != SpeechEngineKind.Off)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    foreach (var sentence in new SentenceSplitter().Finish(text, out _))
                        await foreach (var chunk in Speech.StreamAsync(sentence, language, settings, CancellationToken.None).ConfigureAwait(false))
                        {
                            var piece = (int)(chunk.SampleRate * MaxPieceSeconds);
                            for (var start = 0; start < chunk.Samples.Length; start += piece)
                                send(new SpeechAudioMessage(turn, index++, chunk.SampleRate, Pcm16(chunk.Samples, start, Math.Min(piece, chunk.Samples.Length - start))));
                        }
                    ok = index > 0;
                    Log.Info($"Asistente: voz de «K-Desktop» para mandar ({index} trozos en {watch.ElapsedMilliseconds} ms)");
                }
            }
            catch (Exception ex)
            {
                Log.Error("Asistente: no se ha podido hacer la voz para mandar", ex);
            }
            send(new SpeechEndMessage(turn, !ok));
        });
    }

    /// <summary>Samples as 16-bit PCM in base64 (what <see cref="SpeechAudioMessage"/> carries).</summary>
    private static string Pcm16(float[] samples, int start, int count)
    {
        var bytes = new byte[count * 2];
        for (var i = 0; i < count; i++)
        {
            var value = (short)Math.Round(Math.Clamp(samples[start + i], -1f, 1f) * short.MaxValue);
            bytes[2 * i] = (byte)value;
            bytes[2 * i + 1] = (byte)(value >> 8);
        }
        return Convert.ToBase64String(bytes);
    }

    /// <summary>The speaker for that turn (a new one, stopping the old one, for another turn).</summary>
    private Speaker For(string turn)
    {
        Speaker? old = null;
        Speaker current;
        lock (_gate)
        {
            if (_speaker is { } known && known.Turn == turn) return known;
            old = _speaker;
            var route = _route;
            var remote = route is not null && Send is not null;
            var local = !remote || (route == HeardMessage.SpeakBoth && SpeaksOnPc(turn));
            _speaker = current = new Speaker(this, turn, remote, local);
        }
        old?.Stop();
        return current;
    }

    public void Dispose()
    {
        Stop();
        Speech.Dispose();
    }

    /// <summary>One turn: its sentences synthesized and played in order.</summary>
    private sealed class Speaker : IDisposable
    {
        private readonly ModuleVoice _owner;
        private readonly CancellationTokenSource _stop = new();
        private readonly System.Threading.Channels.Channel<string> _sentences = System.Threading.Channels.Channel.CreateUnbounded<string>();
        private readonly System.Threading.Channels.Channel<SpeechLine> _lines = System.Threading.Channels.Channel.CreateUnbounded<SpeechLine>();
        private SpeechLine? _playing;

        /// <summary>Its voice goes to the phone that asked (<see cref="SpeechAudioMessage"/>).</summary>
        private readonly bool _remote;

        /// <summary>It sounds on the PC too (without it the mouth moves in silence, in time with the phone).</summary>
        private readonly bool _local;

        private int _sent;

        public Speaker(ModuleVoice owner, string turn, bool remote = false, bool local = true)
        {
            _owner = owner;
            _remote = remote;
            _local = local;
            Turn = turn;
            if (remote) Log.Info($"Asistente: «{Who}» contesta en el móvil{(local ? " y en el PC" : "")}");
            // Piper says a lone «Recibido.» badly: it goes with the next sentence.
            Splitter.JoinShort = Speech.Resolve(LanguageOf(), owner.SettingsFor()) == SpeechEngineKind.Piper;
            var token = _stop.Token;
            Done = Task.WhenAll(Task.Run(() => MakeAsync(token)), Task.Run(() => PlayAsync(token))).ContinueWith(_ =>
            {
                if (_remote) _owner.Send?.Invoke(new SpeechEndMessage(Turn, token.IsCancellationRequested));
                Dispose();
            }, TaskScheduler.Default);
        }

        public string Turn { get; }

        /// <summary>Its name for the log.</summary>
        private const string Who = "K-Desktop";

        public SentenceSplitter Splitter { get; } = new();

        public Task Done { get; }

        public void Queue(string sentence) => _sentences.Writer.TryWrite(sentence);

        /// <summary>Nothing more will come: it ends after the last one.</summary>
        public void Close() => _sentences.Writer.TryComplete();

        public void Stop()
        {
            _sentences.Writer.TryComplete();
            try { _stop.Cancel(); } catch (ObjectDisposedException) { }
            _playing?.Stop();
            while (_lines.Reader.TryRead(out var waiting)) waiting.Drop();
        }

        /// <summary>Over: its token goes (a later <see cref="Stop"/> does nothing).</summary>
        public void Dispose() => _stop.Dispose();

        /// <summary>
        /// The sentences into audio, one after another: each one goes to be played as soon as its first piece is there,
        /// and the rest arrives while it plays (and the next one is made meanwhile).
        /// </summary>
        private async Task MakeAsync(CancellationToken token)
        {
            var language = LanguageOf();
            try
            {
                await foreach (var sentence in _sentences.Reader.ReadAllAsync(token).ConfigureAwait(false))
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    SpeechLine? line = null;
                    var settings = _owner.SettingsFor();
                    var said = language;
                    await foreach (var chunk in _owner.Speech.StreamAsync(sentence, said, settings, token).ConfigureAwait(false))
                    {
                        if (line is null)
                        {
                            line = new SpeechLine(chunk.SampleRate);
                            _lines.Writer.TryWrite(line);
                            Log.Info($"Asistente: «{Who}» empieza «{sentence}» ({chunk.Engine}, primer trozo en {watch.ElapsedMilliseconds} ms)");
                        }
                        line.Append(chunk.Samples);
                    }
                    line?.Complete();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Stopped.
            }
            catch (Exception ex)
            {
                Log.Error($"Asistente: «{Who}» no ha podido hablar", ex);
            }
            finally
            {
                _lines.Writer.TryComplete();
            }
        }

        /// <summary>The sentences through the mixer in order.</summary>
        private async Task PlayAsync(CancellationToken token)
        {
            try
            {
                await foreach (var line in _lines.Reader.ReadAllAsync(token).ConfigureAwait(false))
                {
                    _playing = line;
                    if (_remote)
                    {
                        var sent = SendAsync(line);
                        if (!_local)
                        {
                            await sent.ConfigureAwait(false);
                            await SilentAsync(line, token).ConfigureAwait(false);
                            continue;
                        }
                    }
                    _owner._runtime.Audio.Speak(line, _owner.GainFor(), 0);
                    if (token.IsCancellationRequested) line.Stop();
                    // Quieter while K-Desktop listens.
                    while (!line.Ended.IsCompleted)
                    {
                        line.Gain = _owner.GainFor();
                        await Task.WhenAny(line.Ended, Task.Delay(GainEvery, CancellationToken.None)).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Stopped.
            }
        }

        /// <summary>A sentence for the phone once it is whole: in pieces of a few seconds, 16-bit, as they come.</summary>
        private async Task SendAsync(SpeechLine line)
        {
            await line.Completed.ConfigureAwait(false);
            if (line.Stopped || _owner.Send is not { } send) return;
            var samples = line.Snapshot();
            var piece = (int)(line.SampleRate * MaxPieceSeconds);
            for (var start = 0; start < samples.Length; start += piece)
            {
                send(new SpeechAudioMessage(Turn, _sent++, line.SampleRate, Pcm16(samples, start, Math.Min(piece, samples.Length - start))));
            }
        }

        /// <summary>Said on the phone only: it waits for as long as it lasts, in silence.</summary>
        private static async Task SilentAsync(SpeechLine line, CancellationToken token)
        {
            var length = TimeSpan.FromSeconds(line.Arrived);
            try { await Task.Delay(length, token).ConfigureAwait(false); }
            catch (OperationCanceledException) { /* stopped */ }
        }
    }
}
