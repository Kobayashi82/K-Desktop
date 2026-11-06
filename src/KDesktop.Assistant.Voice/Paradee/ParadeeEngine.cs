using KDesktop.Core.Speech;
using KDesktop.Assistant.Voice.Kokoro;
using KDesktop.Core;
using KDesktop.Core.Assistant.Voice;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace KDesktop.Assistant.Voice.Paradee;

/// <summary>
/// Speaking with Paradee (Kokoro distilled to 8M, English only): Kokoro's phonemes (espeak-ng with misaki's spelling, the
/// same as Kokoro's English) in, 24 kHz audio out; the voice is a number (its place in the model's list). Loaded on first
/// use, one sentence at a time (a long one in Kokoro's pieces), and out of memory after <see cref="IdleUnload"/> unused.
/// Thread-safe.
/// </summary>
public sealed class ParadeeEngine : IDisposable
{
    public static readonly TimeSpan IdleUnload = TimeSpan.FromMinutes(3);

    public const int SampleRate = 24_000;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Timer _idle;
    private InferenceSession? _session;

    public ParadeeEngine() => _idle = new Timer(_ => Unload());

    /// <summary>The model is in memory now.</summary>
    public bool IsLoaded => _session is not null;

    /// <summary>It can speak this language now (English, downloaded, with espeak-ng).</summary>
    public static bool Available(string language) => ParadeeModels.Supports(language) && ParadeeModels.Installed;

    /// <summary>One sentence in audio (24 kHz mono), handed to <paramref name="onAudio"/> piece by piece as it is made.</summary>
    public async Task<float[]> SayAsync(string text, string voice, double speed, CancellationToken cancellationToken, Action<float[]>? onAudio = null)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _idle.Change(Timeout.Infinite, Timeout.Infinite);
            return await Task.Run(() =>
            {
                var session = Ready();
                voice = ParadeeModels.VoiceOrDefault(voice);
                var phonemes = KokoroEngine.Phonemes(text, ParadeeModels.Language, voice);
                var audio = new List<float>();
                foreach (var piece in KokoroEngine.Pieces(phonemes))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var said = Say(session, piece, ParadeeModels.IndexOf(voice), (float)Math.Clamp(speed, 0.5, 2));
                    audio.AddRange(said);
                    onAudio?.Invoke(said);
                }
                return audio.ToArray();
            }, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _idle.Change(IdleUnload, Timeout.InfiniteTimeSpan);
            _gate.Release();
        }
    }

    /// <summary>Loads the model in the background so the first sentence does not wait for it (the AI is thinking).</summary>
    public void Warm()
    {
        if (_session is not null) return;
        _ = Task.Run(async () =>
        {
            if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return;
            try
            {
                _idle.Change(Timeout.Infinite, Timeout.Infinite);
                Ready();
            }
            catch (Exception ex)
            {
                Log.Warn($"Asistente: no se ha podido preparar Paradee: {ex.Message}");
            }
            finally
            {
                _idle.Change(IdleUnload, Timeout.InfiniteTimeSpan);
                _gate.Release();
            }
        });
    }

    /// <summary>The model ready (under the gate).</summary>
    private InferenceSession Ready()
    {
        if (_session is not null) return _session;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        using var options = new SessionOptions
        {
            // It is tiny: two threads are plenty, and it leaves the rest of the PC alone.
            IntraOpNumThreads = Math.Clamp(Environment.ProcessorCount / 4, 1, 2),
            InterOpNumThreads = 1,
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
        };
        _session = new InferenceSession(ParadeeModels.ModelFile, options);
        Log.Info($"Asistente: Paradee listo en {watch.ElapsedMilliseconds} ms");
        return _session;
    }

    /// <summary>Some phonemes (at most Kokoro's 510) said with a voice at a speed (1 = normal).</summary>
    private static float[] Say(InferenceSession session, string phonemes, int voice, float speed)
    {
        var tokens = KokoroModel.Tokens(phonemes);
        if (tokens.Count == 0) return [];
        if (tokens.Count > KokoroModel.MaxPhonemes) tokens = tokens[..KokoroModel.MaxPhonemes];
        var ids = new long[tokens.Count + 2];
        tokens.CopyTo(ids, 1);
        var inputs = session.InputMetadata.Keys.ToList();
        string Input(string part) => inputs.First(k => k.Contains(part, StringComparison.OrdinalIgnoreCase));
        var names = new List<string> { Input("input"), Input("speed") };
        using var idsValue = OrtValue.CreateTensorValueFromMemory(ids, [1, ids.Length]);
        using var speedValue = OrtValue.CreateTensorValueFromMemory(new[] { speed }, [1]);
        // 1.0 and 1.1 had one voice and no «voice» input.
        using var voiceValue = inputs.Any(k => k.Contains("voice", StringComparison.OrdinalIgnoreCase))
            ? OrtValue.CreateTensorValueFromMemory(new[] { (long)voice }, [1])
            : null;
        List<OrtValue> values = [idsValue, speedValue];
        if (voiceValue is not null)
        {
            names.Add(Input("voice"));
            values.Add(voiceValue);
        }
        using var run = new RunOptions();
        using var outputs = session.Run(run, names, values, session.OutputNames);
        return outputs[0].GetTensorDataAsSpan<float>().ToArray();
    }

    public void Dispose()
    {
        _idle.Dispose();
        Unload();
        _gate.Dispose();
    }

    /// <summary>Lets the model go now (it is turned off, or K-Desktop is about to delete its files).</summary>
    public void Release() => Unload();

    private void Unload()
    {
        if (!_gate.Wait(0)) return;
        try
        {
            if (_session is null) return;
            _session.Dispose();
            _session = null;
            Log.Info("Asistente: Paradee soltado de la memoria");
        }
        finally
        {
            _gate.Release();
        }
    }
}
