using KDesktop.Core.Speech;
using KDesktop.Assistant.Voice.Kokoro;
using KDesktop.Assistant.Voice.Paradee;
using KDesktop.Assistant.Voice.Piper;
using KDesktop.Core;
using KDesktop.Core.Assistant.Voice;

namespace KDesktop.Assistant.Voice;

/// <summary>Which voice says the answers (Options → Assistant → Voice). With one that cannot speak now, it does not speak.</summary>
public enum SpeechEngineKind
{
    /// <summary>It does not speak: only the text.</summary>
    Off,

    /// <summary>Paradee (5.0.479): Kokoro distilled to 8M, very light, English only. The default.</summary>
    Paradee,

    Kokoro,

    /// <summary>Piper (5.0.110): voices of its own for each language.</summary>
    Piper,
}

/// <summary>How the assistant speaks.</summary>
/// <param name="Engine">The voice chosen in Options.</param>
/// <param name="KokoroVoice">The voice of Kokoro, or a mix («ef_dora:0.7,em_alex:0.3»); null: the language's default.</param>
/// <param name="Speed">1 = normal.</param>
/// <param name="PiperVoice">The Piper voice («key» or «key#speaker»); null: the language's default.</param>
/// <param name="ParadeeVoice">The Paradee voice; null: its first one (af_heart).</param>
public sealed record VoiceSettings(SpeechEngineKind Engine = SpeechEngineKind.Paradee, string? KokoroVoice = null, double Speed = 1,
    string? PiperVoice = null, string? ParadeeVoice = null)
{
    /// <summary>Its speed, within what the voices take.</summary>
    public double EffectiveSpeed => Math.Clamp(Speed, 0.5, 2);

    public string KokoroVoiceFor(string language) => KokoroModels.VoiceOrDefault(language, KokoroVoice);

    public string PiperVoiceFor(string language) => PiperModels.VoiceOrDefault(language, PiperVoice);

    /// <summary>Reads an engine as saved (<c>paradee</c>, <c>kokoro</c>, <c>piper</c>, <c>off</c>); anything else: null.</summary>
    public static SpeechEngineKind? ParseEngine(string? engine) => engine?.ToLowerInvariant() switch
    {
        "off" => SpeechEngineKind.Off,
        "paradee" => SpeechEngineKind.Paradee,
        "kokoro" => SpeechEngineKind.Kokoro,
        "piper" => SpeechEngineKind.Piper,
        _ => null,
    };
}

/// <summary>A piece of a sentence being said: mono samples at their rate, and which voice says it.</summary>
public sealed record SpokenChunk(float[] Samples, int SampleRate, SpeechEngineKind Engine);

/// <summary>A sentence said: mono samples at their rate, and which voice said it.</summary>
public sealed record SpokenAudio(float[] Samples, int SampleRate, SpeechEngineKind Engine)
{
    public TimeSpan Duration => TimeSpan.FromSeconds(Samples.Length / (double)SampleRate);
}

/// <summary>
/// The voice of the assistant process (stage 5.4): one sentence into audio with the engine chosen. When it cannot (not
/// downloaded, not of the language, a failure) nothing is said: the text is there anyway. Thread-safe.
/// </summary>
public sealed class Speech : IDisposable
{

    public KokoroEngine Kokoro { get; } = new();

    public PiperEngine Piper { get; } = new();

    public ParadeeEngine Paradee { get; } = new();

    /// <summary>The engine that will really speak: the one chosen if it can speak the language now, else none.</summary>
    public static SpeechEngineKind Resolve(string language, VoiceSettings settings) =>
        CanSpeak(settings.Engine, language, settings) ? settings.Engine : SpeechEngineKind.Off;

    /// <summary>That voice can speak the language now (downloaded and of the language).</summary>
    public static bool CanSpeak(SpeechEngineKind engine, string language, VoiceSettings settings) => engine switch
    {
        SpeechEngineKind.Kokoro => KokoroModels.Supports(language) && KokoroEngine.Available(language, settings.KokoroVoiceFor(language)),
        SpeechEngineKind.Piper => PiperEngine.Available(language, settings.PiperVoiceFor(language)),
        SpeechEngineKind.Paradee => ParadeeEngine.Available(language),
        _ => false,
    };

    /// <summary>Gets the voice ready while the AI thinks (Kokoro's model takes about half a second to load).</summary>
    public void Warm(string language, VoiceSettings settings)
    {
        switch (Resolve(language, settings))
        {
            case SpeechEngineKind.Kokoro:
                Kokoro.Warm(settings.KokoroVoiceFor(language));
                break;
            case SpeechEngineKind.Piper:
                Piper.Warm(settings.PiperVoiceFor(language));
                break;
            case SpeechEngineKind.Paradee:
                Paradee.Warm();
                break;
        }
    }

    /// <summary>Lets the natural voices and espeak-ng go now (K-Desktop is about to delete their files).</summary>
    public void Release()
    {
        Kokoro.Release();
        Piper.Release();
        Paradee.Release();
    }

    /// <summary>Lets the voices not chosen go from memory now (the chosen one leaves by itself after a while unused).</summary>
    public void ReleaseOthers(VoiceSettings settings)
    {
        if (settings.Engine != SpeechEngineKind.Kokoro) Kokoro.Release();
        if (settings.Engine != SpeechEngineKind.Piper) Piper.Release();
        if (settings.Engine != SpeechEngineKind.Paradee) Paradee.Release();
    }

    /// <summary>One sentence in audio, whole, or null when it is not said aloud (off, nothing speakable, cancelled).</summary>
    public async Task<SpokenAudio?> SayAsync(string sentence, string language, VoiceSettings settings, CancellationToken cancellationToken)
    {
        var audio = new List<float>();
        SpokenChunk? last = null;
        await foreach (var chunk in StreamAsync(sentence, language, settings, cancellationToken).ConfigureAwait(false))
        {
            audio.AddRange(chunk.Samples);
            last = chunk;
        }
        return last is null ? null : new SpokenAudio([.. audio], last.SampleRate, last.Engine);
    }

    /// <summary>
    /// One sentence in audio as it is made (Kokoro gives a long sentence in pieces, the first one sounding while the rest
    /// is made, Piper one sentence after another; the other voices come whole), without the silence at the start and all at
    /// the same loudness. Nothing when it is not said aloud (off, it cannot speak now, nothing speakable, cancelled, a
    /// failure).
    /// </summary>
    public async IAsyncEnumerable<SpokenChunk> StreamAsync(string sentence, string language, VoiceSettings settings,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (SentenceSplitter.Speakable(sentence) is not { } text) yield break;
        var engine = Resolve(language, settings);
        if (engine == SpeechEngineKind.Off) yield break;
        {
            var pieces = System.Threading.Channels.Channel.CreateUnbounded<float[]>();
            var rate = engine switch
            {
                SpeechEngineKind.Kokoro => KokoroModel.SampleRate,
                SpeechEngineKind.Paradee => ParadeeEngine.SampleRate,
                _ => PiperEngine.SampleRateOf(settings.PiperVoiceFor(language)),
            };
            void Put(float[] piece)
            {
                if (piece.Length > 0) pieces.Writer.TryWrite(piece);
            }
            var making = Task.Run(async () =>
            {
                try
                {
                    switch (engine)
                    {
                        case SpeechEngineKind.Kokoro:
                            var shaper = new Shaper(rate);
                            await Kokoro.SayAsync(text, language, settings.KokoroVoiceFor(language), settings.EffectiveSpeed, cancellationToken,
                                piece => { if (shaper.Shape(piece) is { Length: > 0 } shaped) Put(shaped); }).ConfigureAwait(false);
                            break;
                        case SpeechEngineKind.Paradee:
                            var paradeeShaper = new Shaper(rate);
                            await Paradee.SayAsync(text, settings.ParadeeVoice ?? string.Empty, settings.EffectiveSpeed, cancellationToken,
                                piece => { if (paradeeShaper.Shape(piece) is { Length: > 0 } shaped) Put(shaped); }).ConfigureAwait(false);
                            break;
                        default:
                            var piperShaper = new Shaper(rate);
                            await Piper.SayAsync(text, settings.PiperVoiceFor(language), settings.EffectiveSpeed, cancellationToken,
                                piece => { if (piperShaper.Shape(piece) is { Length: > 0 } shaped) Put(shaped); }).ConfigureAwait(false);
                            break;
                    }
                    pieces.Writer.TryComplete();
                }
                catch (Exception ex)
                {
                    pieces.Writer.TryComplete(ex);
                }
            }, CancellationToken.None);

            var reader = pieces.Reader;
            while (true)
            {
                float[]? piece = null;
                try
                {
                    if (!await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false)) break;
                    reader.TryRead(out piece);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    yield break;
                }
                catch (Exception ex)
                {
                    // The sentence ends there (only the text, if nothing was said yet).
                    Log.Warn($"Asistente: la voz {engine} ha fallado ({ex.Message})");
                    break;
                }
                if (piece is null) continue;
                yield return new SpokenChunk(piece, rate, engine);
            }
            await making.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The pieces of a voice that comes bit by bit, shaped on the way: the silence before the first sound goes (keeping a
    /// little), and a gain chosen from the first loud stretch is kept for the whole sentence, with a soft limit.
    /// </summary>
    private sealed class Shaper(int sampleRate)
    {
        private const float Threshold = 0.02f;
        private bool _started;
        private float _gain = 1;

        public float[] Shape(float[] piece)
        {
            var from = 0;
            if (!_started)
            {
                var first = Array.FindIndex(piece, s => Math.Abs(s) > Threshold);
                if (first < 0) return [];
                _started = true;
                from = Math.Max(0, first - sampleRate * 6 / 100);
                var peak = 1e-3f;
                for (var i = first; i < piece.Length; i++) peak = Math.Max(peak, Math.Abs(piece[i]));
                _gain = Math.Clamp(0.75f / peak, 0.6f, 3f);
            }
            var shaped = new float[piece.Length - from];
            for (var i = 0; i < shaped.Length; i++) shaped[i] = MathF.Tanh(piece[from + i] * _gain);
            return shaped;
        }
    }

    public void Dispose()
    {
        Kokoro.Dispose();
        Piper.Dispose();
        Paradee.Dispose();
    }
}
