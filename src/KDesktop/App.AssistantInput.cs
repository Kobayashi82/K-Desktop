using System.Text.Json.Nodes;
using KDesktop.Core.Assistant.Pipe;

namespace KDesktop;

/// <summary>The module's own settings the assistant process needs (<c>config</c> of <c>general</c>, also in the welcome).</summary>
public partial class App
{
    private string? _assistantGeneralSent;

    /// <summary>
    /// The module's settings the process needs: its sound on, at full volume (how loud the assistant speaks is its voice's
    /// volume, Options → Assistant → Voz).
    /// </summary>
    private static JsonObject AssistantGeneral() => new() { ["sound"] = true, ["volume"] = 1.0 };

    /// <summary>After a settings change: the general section, if it changed (UI thread).</summary>
    private void SendAssistantGeneral()
    {
        var general = AssistantGeneral();
        var json = general.ToJsonString();
        if (json == _assistantGeneralSent) return;
        _assistantGeneralSent = json;
        _assistant?.Send(new ConfigMessage("general", general));
    }

    /// <summary>A new process: it got the general section in its welcome.</summary>
    private void ResetAssistantInput() => _assistantGeneralSent = AssistantGeneral().ToJsonString();

    /// <summary>Nothing of the hook is the assistant's (since the simplification: no game keys, no wheel).</summary>
    private static void UpdateAssistantInput() { }
}
