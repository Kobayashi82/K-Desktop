using Microsoft.ML.OnnxRuntime;

namespace KDesktop.Core.Speech;

/// <summary>
/// Speaking with Paradee (Kokoro distilled to 8M, English only): Kokoro's phonemes (espeak-ng with misaki's spelling) in,
/// 24 kHz audio out; the voice is a number (its place in the model's list). Loaded on first use and out of memory after
/// <see cref="IdleUnload"/> unused. Thread-safe.
/// </summary>
public sealed class ParadeeVoice : IDisposable
{
    public static readonly TimeSpan IdleUnload = TimeSpan.FromMinutes(3);

    public const int SampleRate = 24_000;

    /// <summary>Longest piece the model takes at once (in phonemes).</summary>
    private const int MaxPhonemes = 510;

    /// <summary>A sentence longer than this goes in pieces, cut after a mark or at a space.</summary>
    private const int PieceLength = 260;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Timer _idle;
    private InferenceSession? _session;

    public ParadeeVoice() => _idle = new Timer(_ => Unload());

    /// <summary>It can speak now (the model and espeak-ng downloaded).</summary>
    public static bool Available => ParadeeModels.Installed;

    /// <summary>One sentence in audio (24 kHz mono), whole. Throws when the files are not there or cannot load.</summary>
    public async Task<float[]> SayAsync(string text, string voice, double speed, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _idle.Change(Timeout.Infinite, Timeout.Infinite);
            return await Task.Run(() =>
            {
                var session = Ready();
                voice = ParadeeModels.VoiceOrDefault(voice);
                var phonemes = EnglishPhonemes.ToPhonemes(text, british: voice.StartsWith('b'), EspeakFiles.Folder);
                var audio = new List<float>();
                foreach (var piece in Pieces(phonemes))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    audio.AddRange(Say(session, piece, ParadeeModels.IndexOf(voice), (float)Math.Clamp(speed, 0.5, 2)));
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

    /// <summary>The phonemes of a sentence in pieces of at most <see cref="PieceLength"/>, cut after a mark or at a space.</summary>
    internal static IReadOnlyList<string> Pieces(string phonemes)
    {
        var pieces = new List<string>();
        var rest = phonemes.Trim();
        while (Tokens(rest).Count > PieceLength)
        {
            // The last mark (or else space) before the limit, by characters (close enough to the tokens).
            var limit = Math.Min(rest.Length - 1, PieceLength);
            var cut = rest.LastIndexOfAny([',', ';', ':', '.', '!', '?', '…', '—'], limit);
            if (cut < PieceLength / 3) cut = rest.LastIndexOf(' ', limit);
            if (cut <= 0) cut = limit;
            pieces.Add(rest[..(cut + 1)].Trim());
            rest = rest[(cut + 1)..].Trim();
        }
        if (rest.Length > 0) pieces.Add(rest);
        return pieces;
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
        Log.Info($"Voz: Paradee listo en {watch.ElapsedMilliseconds} ms");
        return _session;
    }

    /// <summary>Some phonemes (at most <see cref="MaxPhonemes"/>) said with a voice at a speed (1 = normal).</summary>
    private static float[] Say(InferenceSession session, string phonemes, int voice, float speed)
    {
        var tokens = Tokens(phonemes);
        if (tokens.Count == 0) return [];
        if (tokens.Count > MaxPhonemes) tokens = tokens[..MaxPhonemes];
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

    /// <summary>Kokoro's symbols (its <c>config.json</c> vocabulary, which Paradee keeps); anything else is left out.</summary>
    private static readonly Dictionary<char, long> Vocabulary = new()
    {
        [';'] = 1, [':'] = 2, [','] = 3, ['.'] = 4, ['!'] = 5, ['?'] = 6, ['—'] = 9, ['…'] = 10, ['"'] = 11, ['('] = 12, [')'] = 13,
        ['“'] = 14, ['”'] = 15, [' '] = 16, ['̃'] = 17, ['ʣ'] = 18, ['ʥ'] = 19, ['ʦ'] = 20, ['ʨ'] = 21, ['ᵝ'] = 22, ['ꭧ'] = 23,
        ['A'] = 24, ['I'] = 25, ['O'] = 31, ['Q'] = 33, ['S'] = 35, ['T'] = 36, ['W'] = 39, ['Y'] = 41, ['ᵊ'] = 42, ['a'] = 43,
        ['b'] = 44, ['c'] = 45, ['d'] = 46, ['e'] = 47, ['f'] = 48, ['h'] = 50, ['i'] = 51, ['j'] = 52, ['k'] = 53, ['l'] = 54,
        ['m'] = 55, ['n'] = 56, ['o'] = 57, ['p'] = 58, ['q'] = 59, ['r'] = 60, ['s'] = 61, ['t'] = 62, ['u'] = 63, ['v'] = 64,
        ['w'] = 65, ['x'] = 66, ['y'] = 67, ['z'] = 68, ['ɑ'] = 69, ['ɐ'] = 70, ['ɒ'] = 71, ['æ'] = 72, ['β'] = 75, ['ɔ'] = 76,
        ['ɕ'] = 77, ['ç'] = 78, ['ɖ'] = 80, ['ð'] = 81, ['ʤ'] = 82, ['ə'] = 83, ['ɚ'] = 85, ['ɛ'] = 86, ['ɜ'] = 87, ['ɟ'] = 90,
        ['ɡ'] = 92, ['ɥ'] = 99, ['ɨ'] = 101, ['ɪ'] = 102, ['ʝ'] = 103, ['ɯ'] = 110, ['ɰ'] = 111, ['ŋ'] = 112, ['ɳ'] = 113,
        ['ɲ'] = 114, ['ɴ'] = 115, ['ø'] = 116, ['ɸ'] = 118, ['θ'] = 119, ['œ'] = 120, ['ɹ'] = 123, ['ɾ'] = 125, ['ɻ'] = 126,
        ['ʁ'] = 128, ['ɽ'] = 129, ['ʂ'] = 130, ['ʃ'] = 131, ['ʈ'] = 132, ['ʧ'] = 133, ['ʊ'] = 135, ['ʋ'] = 136, ['ʌ'] = 138,
        ['ɣ'] = 139, ['ɤ'] = 140, ['χ'] = 142, ['ʎ'] = 143, ['ʒ'] = 147, ['ʔ'] = 148, ['ˈ'] = 156, ['ˌ'] = 157, ['ː'] = 158,
        ['ʰ'] = 162, ['ʲ'] = 164, ['↓'] = 169, ['→'] = 171, ['↗'] = 172, ['↘'] = 173, ['ᵻ'] = 177,
    };

    /// <summary>The ids of the phonemes the model knows.</summary>
    internal static List<long> Tokens(string phonemes)
    {
        var ids = new List<long>(phonemes.Length);
        foreach (var c in phonemes)
            if (Vocabulary.TryGetValue(c, out var id)) ids.Add(id);
        return ids;
    }

    public void Dispose()
    {
        _idle.Dispose();
        Unload();
        _gate.Dispose();
    }

    /// <summary>Lets the model and espeak-ng go now (their files are about to be deleted).</summary>
    public void Release()
    {
        Unload();
        EnglishPhonemes.Release();
    }

    private void Unload()
    {
        if (!_gate.Wait(0)) return;
        try
        {
            if (_session is null) return;
            _session.Dispose();
            _session = null;
            Log.Info("Voz: Paradee soltado de la memoria");
        }
        finally
        {
            _gate.Release();
        }
    }
}
