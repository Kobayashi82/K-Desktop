using KDesktop.Core.Voice;

namespace KDesktop.Core.Assistant.Voice;

/// <summary>
/// The files of Paradee (Sahil Mahendrakar's Paradee 8M 1.2, Apache 2.0, distilled from Kokoro 82M): a very light voice,
/// English only, four of Kokoro's voices in one int8 ONNX of 8.5 MB (<c>Models\paradee\model.onnx</c>) and its
/// <c>config.json</c> (the voices in the order the model numbers them). It takes Kokoro's phonemes as misaki writes them,
/// so it needs espeak-ng (<see cref="EspeakFiles"/>) like Kokoro's English. Pinned to a commit of its Hugging Face
/// repository, by size and hash. K-Desktop downloads it (Options → Assistant → Voice → Voices); the assistant process only
/// reads it.
/// </summary>
public static class ParadeeModels
{
    private const string Repository = "https://huggingface.co/sahilmahendrakar/Paradee-8M-v1.2/resolve/ed2934d4df8a4fd891e29584c5e1104649409765/";

    private const long ModelSize = 8_462_119;
    private const string ModelSha256 = "a6989796692ac173597e15d405c971989202d5c73cfad65f22e90bd7b6c97da1";
    private const long ConfigSize = 1_827;
    private const string ConfigSha256 = "002535cf8dd08a434cdddb13372da8a7b4844152bdf9b5b4e7342e12ec30bcfb";

    /// <summary>The only language it speaks.</summary>
    public const string Language = "en";

    /// <summary>Its voices, in the order of its <c>config.json</c> (the model takes the position).</summary>
    public static readonly IReadOnlyList<string> Voices = ["af_heart", "bf_isabella", "am_puck", "bm_fable"];

    public static string Root => Path.Combine(AppPaths.ModelsDir, "paradee");

    public static string ModelFile => Path.Combine(Root, "model.onnx");

    public static string ConfigFile => Path.Combine(Root, "config.json");

    /// <summary>It speaks this language.</summary>
    public static bool Supports(string language) => language == Language;

    /// <summary>A voice of it, or its first one (af_heart).</summary>
    public static string VoiceOrDefault(string? voice) => voice is { } v && Voices.Contains(v) ? v : Voices[0];

    /// <summary>The number the model takes for a voice.</summary>
    public static int IndexOf(string voice) => Math.Max(0, Voices.ToList().IndexOf(VoiceOrDefault(voice)));

    /// <summary>What to download: the model, its config and, if it is not there yet, espeak-ng.</summary>
    public static IReadOnlyList<ModelFile> Files()
    {
        List<ModelFile> files =
        [
            new(Repository + "onnx/paradee_int8.onnx", ModelFile, ModelSize, ModelSha256),
            new(Repository + "config.json", ConfigFile, ConfigSize, ConfigSha256),
        ];
        if (!EspeakFiles.Installed) files.Add(EspeakFiles.Download);
        return files;
    }

    /// <summary>Bytes still to download.</summary>
    public static long Missing() => Files().Where(f => !Complete(f)).Sum(f => f.Size);

    /// <summary>The model and espeak-ng are on disk.</summary>
    public static bool Installed => Files().All(Complete) && EspeakFiles.Installed;

    /// <summary>The model is on disk (without looking at espeak-ng).</summary>
    public static bool ModelInstalled => File.Exists(ModelFile) && new FileInfo(ModelFile).Length == ModelSize;

    /// <summary>Size on disk of Paradee (espeak-ng apart: it is shared).</summary>
    public static long InstalledSize() =>
        Directory.Exists(Root) ? new DirectoryInfo(Root).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;

    /// <summary>Removes Paradee, and espeak-ng if nothing else needs it (the assistant process must have let them go first).</summary>
    public static void Delete()
    {
        try
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"No se ha podido borrar {Root}: {ex.Message}");
        }
        EspeakFiles.DeleteIfUnused();
    }

    private static bool Complete(ModelFile file) => File.Exists(file.Path) && new FileInfo(file.Path).Length == file.Size;
}
