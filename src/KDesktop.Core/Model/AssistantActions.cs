using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using KDesktop.Core.Localization;

namespace KDesktop.Core.Model;

/// <summary>
/// «Asistente: acción», from when there were several assistants with extras of their own: only read, so an old config or
/// export still loads. It does nothing, and <see cref="AppConfig"/> takes it out of the commands when it loads.
/// </summary>
public sealed class AssistantExtraAction : CommandAction
{
    public override ActionKind Kind => ActionKind.AssistantExtra;

    public override string Summary => Loc.T("summary.extraGone");
}

/// <summary>What «Asistente: preguntar» does with the answer (D1, 5.0.370).</summary>
public enum AssistantAnswer
{
    /// <summary>The assistant says it, in its bubble and with its voice (as always); the command does not wait for it.</summary>
    Say,

    /// <summary>Pasted over the selection, in the window the command was run over.</summary>
    Paste,

    Copy,

    /// <summary>On the assistant's reading sheet.</summary>
    Sheet,

    /// <summary>Only in {resultado} (and its variable), for the next actions.</summary>
    Keep,
}

/// <summary>
/// «Asistente: preguntar»: an order for the assistant, as if it had been said to it («¿qué tenía apuntado?»), with the
/// same path as the voice and the chat (message <c>heard</c>, source <c>command</c>). Without text, the box to write it
/// opens (so a hotkey can open it). Except <see cref="AssistantAnswer.Say"/>, the command waits for the answer, quietly
/// (it neither speaks nor shows its bubble), and gives it to the next actions.
/// </summary>
public partial class AssistantAskAction : CommandAction
{
    /// <summary>The assistant's id (K-Desktop when new); empty, from before 5.0.113: none, and it is not run.</summary>
    [ObservableProperty] private string _assistant = global::KDesktop.Core.Assistant.AssistantTargeting.KDesktop;

    /// <summary>The order; empty: the box to write it opens.</summary>
    [ObservableProperty] private string _text = string.Empty;

    [ObservableProperty] private AssistantAnswer _answer;

    public override ActionKind Kind => ActionKind.AssistantAsk;

    public override bool GivesResult => Answer != AssistantAnswer.Say;

    partial void OnAnswerChanged(AssistantAnswer value) => OnPropertyChanged(nameof(GivesResult));

    public override string Summary
    {
        get
        {
            var asked = Text.Trim().Length == 0 ? Loc.T("summary.assistantAskBox") : $"«{Text.Trim()}»";
            return Answer == AssistantAnswer.Say ? asked : Loc.T("summary.assistantAnswer." + Answer, asked);
        }
    }
}

/// <summary>What «Asistente: cerebro» does: free the graphics card, or load the model before talking.</summary>
public enum AssistantBrainOp { Unload, Load }

/// <summary>
/// «Asistente: cerebro»: the assistants' model leaves the graphics card (before a game, a render…) or loads now (the
/// first answer does not wait for it). Message <c>brain</c> <c>unload</c> / <c>load</c>; without the module running there
/// is nothing loaded by it.
/// </summary>
public partial class AssistantBrainAction : CommandAction
{
    [ObservableProperty] private AssistantBrainOp _op;

    public override ActionKind Kind => ActionKind.AssistantBrain;

    public override string Summary => Loc.T("summary.assistantBrain." + Op.ToString().ToLowerInvariant());
}

/// <summary>
/// «Asistente: decir»: the assistant says something (message <c>say</c>), with its voice and in the chat, without the AI:
/// an event («the copy finished»), a reminder in a command, or what is selected ({seleccion}, D4) read whole.
/// </summary>
public partial class AssistantSayAction : CommandAction
{
    /// <summary>The assistant's id (K-Desktop when new); empty, from before 5.0.113: none, and it is not run.</summary>
    [ObservableProperty] private string _assistant = global::KDesktop.Core.Assistant.AssistantTargeting.KDesktop;

    [ObservableProperty] private string _text = string.Empty;

    public override ActionKind Kind => ActionKind.AssistantSay;

    public override string Summary => Text.Trim().Length == 0 ? Loc.T("summary.assistantSayEmpty") : $"«{Text.Trim()}»";
}

/// <summary>
/// «Usar una herramienta» (G1): one of the assistants' tools (built-in, JSON or MCP) run without the AI, with the
/// arguments written in the editor (variables expanded inside their texts), in the assistants' process by its
/// <c>ToolRunner</c> (message <c>tools</c> <c>run</c>). The command is the user's, so it does not ask, except a JSON script
/// new or changed and what the user set to «Preguntar siempre»; from an event, what would ask is not done. What it gives
/// back goes to {resultado}; failed or not done, the rest of the command is not run.
/// </summary>
public partial class AssistantToolAction : CommandAction
{
    /// <summary>The tool's name («telegram_send_message»).</summary>
    [ObservableProperty] private string _tool = string.Empty;

    /// <summary>Its arguments, a JSON object; text values may hold variables ({seleccion}, {resultado}…).</summary>
    [ObservableProperty] private string _arguments = "{}";

    /// <summary>Display-only: its name for people (from the tools the process has), null when it is not there now.</summary>
    [ObservableProperty]
    [property: JsonIgnore] private string? _toolName;

    /// <summary>
    /// The built-in tools that K-Desktop already has as an action or a variable (the editor does not offer them): open,
    /// control and place programs, the PC's settings, media, files, the clipboard, the phone, commands, the brain, the time.
    /// </summary>
    public static IReadOnlySet<string> Covered { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "run_command", "run_event", "stop_countdown", "open_app", "open_web", "open_file", "control_app", "arrange_windows", "end_process",
        "set_volume", "audio_device", "display", "windows_theme", "toggle_radio", "lock_pc", "power_pc", "take_screenshot", "power_plan",
        "keep_awake", "control_media", "set_clipboard", "read_clipboard", "clipboard_history", "send_to_phone", "copy_file", "move_file",
        "delete_file", "create_folder", "zip_files", "unzip", "free_brain", "get_time",
    };

    public override ActionKind Kind => ActionKind.AssistantTool;

    public override bool GivesResult => true;

    public override string Summary => Tool.Length == 0 ? Loc.T("summary.noTool") : ToolName ?? Tool;

    public override bool IsTransient(string? property) => property is nameof(ToolName) || base.IsTransient(property);
}

/// <summary>What «Asistente: chat» does with the chat window.</summary>
public enum AssistantChatMode { Toggle, Open, Close }

/// <summary>
/// «Asistente: chat» (D3, 5.0.371): the chat window, apart from the main one (the same conversation as Panel → Asistente),
/// opened, closed or one or the other. It starts with <see cref="Assistant"/>, or (empty) the last one it had.
/// </summary>
public partial class AssistantChatAction : CommandAction
{
    [ObservableProperty] private AssistantChatMode _mode;

    /// <summary>The assistant it opens with; empty: the last one used in the window.</summary>
    [ObservableProperty] private string _assistant = string.Empty;

    public override ActionKind Kind => ActionKind.AssistantChat;

    public override string Summary => Loc.T("summary.assistantChat." + Mode);
}
