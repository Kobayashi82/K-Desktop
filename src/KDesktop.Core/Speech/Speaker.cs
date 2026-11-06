using System.Text;
using KDesktop.Core.Platform;
using NAudio.Wave;

namespace KDesktop.Core.Speech;

/// <summary>How a text is said: the Paradee voice, the speed (1 = normal), the volume (0–100) and, while it speaks, how far
/// the other programs are turned down (% of their volume; null: they are left alone).</summary>
public sealed record SpeakOptions(string? Voice, double Speed = 1, int Volume = 100, int? DuckLevel = null);

/// <summary>
/// K-Desktop's own voice (5.1.0): «Decir en voz alta» and the test of Options › Voz para hablar say a text with Paradee,
/// sentence after sentence (the next one is made while one sounds), on the default device. One text at a time: another
/// waits for the one that is sounding. Without Paradee downloaded it says nothing. Thread-safe.
/// </summary>
public sealed class Speaker : IDisposable
{
    private static readonly Lazy<Speaker> SharedOne = new(() => new Speaker());

    /// <summary>The one K-Desktop uses.</summary>
    public static Speaker Shared => SharedOne.Value;

    /// <summary>Longest text said at once (the rest is left out).</summary>
    public const int MaxLength = 2000;

    private readonly ParadeeVoice _voice = new();
    private readonly SemaphoreSlim _turn = new(1, 1);
    private CancellationTokenSource _stop = new();

    /// <summary>Something is being said now.</summary>
    public bool IsSpeaking => _turn.CurrentCount == 0;

    /// <summary>It started or stopped speaking (any thread): see <see cref="IsSpeaking"/>.</summary>
    public event Action? StateChanged;

    /// <summary>
    /// A sentence is about to sound (any thread): the voice orders take it for K-Desktop's own voice, not an order, if a
    /// wake word hears it back (<see cref="SelfEcho"/>).
    /// </summary>
    public event Action<string>? Speaking;

    /// <summary>
    /// Says the text and completes when it has been said (true), or when it could not (Paradee not downloaded, nothing
    /// speakable, a failure) or was stopped (false).
    /// </summary>
    public async Task<bool> SayAsync(string text, SpeakOptions options, CancellationToken cancellationToken = default)
    {
        if (!ParadeeVoice.Available)
        {
            Log.Warn("Voz: Paradee no está descargado; no se dice nada");
            return false;
        }
        var sentences = Sentences(text);
        if (sentences.Count == 0) return false;
        // Linked before waiting for its turn: Stop also stops what was waiting.
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stop.Token);
        var token = linked.Token;
        try
        {
            await _turn.WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        StateChanged?.Invoke();
        try
        {
            using var duck = options.DuckLevel is { } level && level < 100 ? AudioDucker.Duck(level / 100.0) : null;
            Task<float[]> Make(string sentence) => _voice.SayAsync(sentence, options.Voice ?? string.Empty, options.Speed, token);
            var next = Make(sentences[0]);
            for (var i = 0; i < sentences.Count; i++)
            {
                var audio = await next.ConfigureAwait(false);
                if (i + 1 < sentences.Count) next = Make(sentences[i + 1]);
                Speaking?.Invoke(sentences[i]);
                await PlayAsync(Shape(audio, options.Volume), token).ConfigureAwait(false);
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Log.Warn($"Voz: Paradee ha fallado ({ex.Message})");
            return false;
        }
        finally
        {
            _turn.Release();
            StateChanged?.Invoke();
        }
    }

    /// <summary>Stops what is being said and what was waiting.</summary>
    public void Stop()
    {
        var old = Interlocked.Exchange(ref _stop, new CancellationTokenSource());
        old.Cancel();
        old.Dispose();
    }

    /// <summary>Stops speaking and lets Paradee and espeak-ng go now (switched off, or their files are about to be deleted).</summary>
    public void Release()
    {
        Stop();
        _voice.Release();
    }

    /// <summary>The text in sentences that can be said: no emojis or symbols, each ended by its mark or a new line.</summary>
    internal static List<string> Sentences(string text)
    {
        if (text.Length > MaxLength) text = text[..MaxLength];
        var sentences = new List<string>();
        var from = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is not ('.' or '!' or '?' or '…' or '\n')) continue;
            // A run of marks («?!», «...») stays with what it closes; «3.5» is not an end.
            var end = i + 1;
            while (end < text.Length && text[end] is '.' or '!' or '?' or '…' or '"' or '»' or ')') end++;
            if (text[i] != '\n' && end < text.Length && !char.IsWhiteSpace(text[end])) continue;
            Add(text[from..end]);
            from = end;
            i = end - 1;
        }
        Add(text[from..]);
        return sentences;

        void Add(string piece)
        {
            if (Speakable(piece) is { } said) sentences.Add(said);
        }
    }

    /// <summary>The punctuation that is read (it gives the intonation).</summary>
    private const string Punctuation = ".,;:!?¡¿'\"()-";

    /// <summary>What can be said aloud of a sentence: letters, digits and the usual punctuation. Null when no letter is left.</summary>
    internal static string? Speakable(string text)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var rune in text.Replace("…", "...", StringComparison.Ordinal).EnumerateRunes())
        {
            // The rest (emojis, symbols, spaces) separates words.
            var keep = Rune.IsLetterOrDigit(rune) || (rune.IsBmp && Punctuation.Contains((char)rune.Value, StringComparison.Ordinal));
            clean.Append(keep ? rune.ToString() : " ");
        }
        var spoken = string.Join(' ', clean.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return spoken.Any(char.IsLetterOrDigit) ? spoken : null;
    }

    /// <summary>
    /// The audio ready to play, as 16-bit samples: without the silence before the first sound (keeping a little), all at
    /// the same loudness (a gain from the loudest point, with a soft limit) and at the volume asked.
    /// </summary>
    internal static short[] Shape(float[] audio, int volume)
    {
        const float threshold = 0.02f;
        var first = Array.FindIndex(audio, s => Math.Abs(s) > threshold);
        if (first < 0) return [];
        var from = Math.Max(0, first - ParadeeVoice.SampleRate * 6 / 100);
        var peak = 1e-3f;
        for (var i = first; i < audio.Length; i++) peak = Math.Max(peak, Math.Abs(audio[i]));
        var gain = Math.Clamp(0.75f / peak, 0.6f, 3f);
        var level = Math.Clamp(volume, 0, 100) / 100f;
        var shaped = new short[audio.Length - from];
        for (var i = 0; i < shaped.Length; i++) shaped[i] = (short)(MathF.Tanh(audio[from + i] * gain) * level * short.MaxValue);
        return shaped;
    }

    /// <summary>Plays the samples on the default device and completes when they end (or when stopped).</summary>
    private static async Task PlayAsync(short[] samples, CancellationToken token)
    {
        if (samples.Length == 0) return;
        token.ThrowIfCancellationRequested();
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        using var stream = new RawSourceWaveStream(new MemoryStream(bytes, writable: false), new WaveFormat(ParadeeVoice.SampleRate, 16, 1));
        using var output = new WasapiPlayerBuilder().WithSharedMode().WithEventSync().WithLatency(60).Build();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        output.PlaybackStopped += (_, _) => done.TrySetResult();
        output.Init(stream);
        output.Play();
        await using (token.Register(() =>
        {
            try { output.Stop(); } catch { /* already gone */ }
        }).ConfigureAwait(false))
        {
            await done.Task.ConfigureAwait(false);
        }
        token.ThrowIfCancellationRequested();
    }

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _voice.Dispose();
        _turn.Dispose();
    }
}
