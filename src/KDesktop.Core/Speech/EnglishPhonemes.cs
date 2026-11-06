using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace KDesktop.Core.Speech;

/// <summary>
/// English text to Kokoro's phonemes with espeak-ng, as misaki does it (its EspeakFallback for Kokoro 1.0): what Paradee
/// takes. espeak-ng is GPL: it is not part of K-Desktop; the user downloads it apart, like a model
/// (<see cref="EspeakFiles.Folder"/>), and it is loaded from there only when it is needed. One process-wide library, used
/// under a lock (it keeps global state).
/// </summary>
public static partial class EnglishPhonemes
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int InitializeFn(int output, int bufferLength, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int options);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SetVoiceByNameFn([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr TextToPhonemesFn(ref IntPtr text, int textMode, int phonemeMode);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int TerminateFn();

    private static readonly Lock Gate = new();
    private static string? _folder;
    private static SetVoiceByNameFn? _setVoice;
    private static TextToPhonemesFn? _toPhonemes;
    private static bool? _british;
    private static IntPtr _library;

    /// <summary>IPA (bit 1), with a tie (bit 7) U+0361 inside phonemes of several letters, as phonemizer asks for it.</summary>
    private const int PhonemeMode = 0x02 | 0x80 | ('͡' << 8);

    private const int Utf8 = 1;

    /// <summary>The marks misaki keeps; between them, espeak says each piece (phonemizer's «preserve_punctuation»).</summary>
    private const string Marks = ";:,.!?¡¿—…\"«»“”()";

    /// <summary>The phonemes of an English text, American or British, as misaki writes them for Kokoro.</summary>
    /// <param name="folder">Where espeak-ng was unpacked (its DLL and <c>espeak-ng-data</c>).</param>
    public static string ToPhonemes(string text, bool british, string folder)
    {
        // misaki: «» to curly quotes (kept as marks).
        text = text.Replace('«', '“').Replace('»', '”');
        var output = new StringBuilder();
        lock (Gate)
        {
            Load(folder);
            Use(british);
            var piece = new StringBuilder();
            foreach (var c in text)
            {
                if (Marks.Contains(c, StringComparison.Ordinal))
                {
                    Flush();
                    while (output.Length > 0 && output[^1] == ' ') output.Length--;
                    output.Append(c).Append(' ');
                }
                else piece.Append(c);
            }
            Flush();

            void Flush()
            {
                var said = piece.ToString().Trim();
                piece.Clear();
                if (said.Length == 0) return;
                output.Append(Clauses(said)).Append(' ');
            }
        }
        return English(output.ToString().Trim(), british);
    }

    /// <summary>Selects the voice by its file, as phonemizer does (under the gate).</summary>
    private static void Use(bool british)
    {
        if (_british == british) return;
        if (_setVoice!(british ? "gmw/en" : "gmw/en-US") != 0) throw new InvalidOperationException("espeak-ng no tiene la voz inglesa");
        _british = british;
    }

    /// <summary>espeak's phonemes of a piece without marks, clause after clause, without its language switches «(en)».</summary>
    private static string Clauses(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        var buffer = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, buffer, bytes.Length);
            var pointer = buffer;
            var parts = new List<string>();
            while (pointer != IntPtr.Zero)
            {
                var result = _toPhonemes!(ref pointer, Utf8, PhonemeMode);
                if (result != IntPtr.Zero && Marshal.PtrToStringUTF8(result) is { Length: > 0 } phonemes) parts.Add(phonemes.Trim());
            }
            var line = string.Join(' ', parts).Replace('\n', ' ');
            line = LanguageFlag().Replace(line, string.Empty);
            return Spaces().Replace(line, " ").Trim().Replace('͡', '^');
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static readonly (string From, string To)[] EnglishTies =
    [
        .. new (string, string)[]
        {
            ("ʔˌn̩", "ʔn"), ("ʔn̩", "ʔn"), ("a^ɪ", "I"), ("a^ʊ", "W"), ("d^ʒ", "ʤ"), ("e^ɪ", "A"), ("e", "A"), ("t^ʃ", "ʧ"),
            ("ɔ^ɪ", "Y"), ("ə^l", "ᵊl"), ("ʲo", "jo"), ("ʲə", "jə"), ("ʲ", ""), ("ɚ", "əɹ"), ("r", "ɹ"), ("x", "k"), ("ç", "k"),
            ("ɐ", "ə"), ("ɬ", "l"), ("̃", ""),
        }.OrderByDescending(t => t.Item1.Length),
    ];

    /// <summary>misaki's EspeakFallback for English (Kokoro 1.0).</summary>
    private static string English(string ps, bool british)
    {
        foreach (var (from, to) in EnglishTies) ps = ps.Replace(from, to, StringComparison.Ordinal);
        ps = Syllabic().Replace(ps, "ᵊ$1").Replace("̩", "", StringComparison.Ordinal);
        if (british)
        {
            ps = ps.Replace("e^ə", "ɛː", StringComparison.Ordinal).Replace("iə", "ɪə", StringComparison.Ordinal).Replace("ə^ʊ", "Q", StringComparison.Ordinal);
        }
        else
        {
            ps = ps.Replace("o^ʊ", "O", StringComparison.Ordinal).Replace("ɜːɹ", "ɜɹ", StringComparison.Ordinal).Replace("ɜː", "ɜɹ", StringComparison.Ordinal)
                .Replace("ɪə", "iə", StringComparison.Ordinal).Replace("ː", "", StringComparison.Ordinal);
        }
        ps = ps.Replace('o', 'ɔ').Replace("ɾ", "T", StringComparison.Ordinal).Replace("ʔ", "t", StringComparison.Ordinal);
        return ps.Replace("^", "", StringComparison.Ordinal);
    }

    private static void Load(string folder)
    {
        if (_folder == folder) return;
        Unload();
        var library = NativeLibrary.Load(Path.Combine(folder, "espeak-ng.dll"));
        _library = library;
        var initialize = Marshal.GetDelegateForFunctionPointer<InitializeFn>(NativeLibrary.GetExport(library, "espeak_Initialize"));
        _setVoice = Marshal.GetDelegateForFunctionPointer<SetVoiceByNameFn>(NativeLibrary.GetExport(library, "espeak_SetVoiceByName"));
        _toPhonemes = Marshal.GetDelegateForFunctionPointer<TextToPhonemesFn>(NativeLibrary.GetExport(library, "espeak_TextToPhonemes"));
        // Synchronous output (no audio device), the data next to the DLL: the folder that holds «espeak-ng-data».
        if (initialize(0x02, 0, folder, 0) <= 0) throw new InvalidOperationException("espeak-ng no ha arrancado");
        _folder = folder;
        _british = null;
    }

    /// <summary>Closes espeak-ng and lets its DLL go (it is about to be deleted).</summary>
    public static void Release()
    {
        lock (Gate) Unload();
    }

    private static void Unload()
    {
        if (_library == IntPtr.Zero) return;
        try
        {
            if (NativeLibrary.TryGetExport(_library, "espeak_Terminate", out var terminate))
                Marshal.GetDelegateForFunctionPointer<TerminateFn>(terminate)();
        }
        finally
        {
            NativeLibrary.Free(_library);
            _library = IntPtr.Zero;
            _folder = null;
            _british = null;
            _setVoice = null;
            _toPhonemes = null;
        }
    }

    [GeneratedRegex(@"\([a-z\-]{2,8}\)")]
    private static partial Regex LanguageFlag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(\S)̩")]
    private static partial Regex Syllabic();
}
