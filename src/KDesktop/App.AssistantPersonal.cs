using System.IO;
using System.Text.Json.Nodes;
using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Assistant.Voice;

namespace KDesktop;

/// <summary>
/// What the assistant has of its own: the prompt written for it (Options → Assistant → «Editar prompt»), sent to the
/// process in the <c>personal</c> section of <c>config</c>. Also the voice files it needs (its language and voice).
/// </summary>
public partial class App
{
    /// <summary>The <c>personal</c> section last sent, to send only changes.</summary>
    private string? _assistantPersonalSent;

    /// <summary>What the assistant has of its own (empty: nothing); kept under its id.</summary>
    public AssistantPersonal AssistantPersonalOf(string id) => Config.Settings.AssistantPersonal.GetValueOrDefault(AssistantTargeting.KDesktop) ?? new AssistantPersonal();

    /// <summary>The prompt the assistant uses: the one written for it, or the module's.</summary>
    public string AssistantPrompt => AssistantPersonalOf(AssistantTargeting.KDesktop).Prompt ?? AssistantPersona.Module().Prompt;

    /// <summary>The module's prompt (for «Restablecer»).</summary>
    public static string DefaultAssistantPrompt => AssistantPersona.Module().Prompt;

    /// <summary>Keeps the prompt written for the assistant (null or the module's: none of its own) and tells the process.</summary>
    public void SetAssistantPrompt(string? prompt)
    {
        var text = prompt?.Trim();
        if (text is { Length: 0 } || text == DefaultAssistantPrompt.Trim()) text = null;
        var all = new Dictionary<string, AssistantPersonal>(StringComparer.Ordinal);
        if (text is not null) all[AssistantTargeting.KDesktop] = new AssistantPersonal { Prompt = text };
        Config.Settings.AssistantPersonal = all;
        Log.Info(text is null ? "Asistente: prompt del módulo" : $"Asistente: prompt propio ({text.Length} letras)");
        AssistantChanged?.Invoke();
    }

    /// <summary>The language the assistant speaks in: the one of its voice.</summary>
    public string LanguageOfAssistant(string? id) => AssistantLanguage;

    /// <summary>The Kokoro voice of its language (the one chosen if it is of the language, else the language's first).</summary>
    public string KokoroVoiceOf(string? id) => KokoroModels.VoiceOrDefault(AssistantLanguage, Config.Settings.AssistantVoiceKokoro);

    /// <summary>What Kokoro needs on disk for the language and voice chosen.</summary>
    internal IReadOnlyList<Core.Voice.ModelFile> KokoroFiles() => KokoroModels.Files(KokoroLanguage, KokoroVoice);

    /// <summary>Something Kokoro needs is not on disk yet.</summary>
    public bool KokoroMissing => KokoroFiles().Any(f => !File.Exists(f.Path) || new FileInfo(f.Path).Length != f.Size);

    /// <summary>The Piper voice of its language (the one chosen if it is of the language, else the language's default).</summary>
    public string PiperVoiceOf(string? id) => PiperVoice;

    /// <summary>What Piper needs on disk: the voice chosen (a voice is 20–115 MB).</summary>
    internal IReadOnlyList<Core.Voice.ModelFile> PiperFiles() => [.. PiperModels.Files(PiperModels.KeyOf(PiperVoice))];

    /// <summary>Something Piper needs is not on disk yet.</summary>
    public bool PiperMissing => PiperFiles().Any(f => !File.Exists(f.Path) || new FileInfo(f.Path).Length != f.Size);

    private JsonObject AssistantPersonalConfig() =>
        AssistantPersonal.ToJson(Config.Settings.AssistantPersonal.Where(p => !p.Value.IsEmpty).ToDictionary(p => p.Key, p => p.Value));

    /// <summary>After a settings change: the personal section, if it changed (UI thread).</summary>
    private void SendAssistantPersonalConfig()
    {
        var personal = AssistantPersonalConfig();
        var json = personal.ToJsonString();
        if (json == _assistantPersonalSent || _assistant is not { IsRunning: true } supervisor) return;
        _assistantPersonalSent = json;
        supervisor.Send(new ConfigMessage("personal", personal));
    }

    /// <summary>The welcome's personal section (what the process knows from the start).</summary>
    private JsonObject AssistantPersonalWelcome()
    {
        var personal = AssistantPersonalConfig();
        _assistantPersonalSent = personal.ToJsonString();
        return personal;
    }
}
