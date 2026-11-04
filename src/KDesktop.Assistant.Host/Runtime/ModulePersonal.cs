using System.Text.Json.Nodes;
using KDesktop.Core;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// The prompt written for the assistant (the <c>personal</c> section of <c>config</c>: <c>prompt</c>). It speaks in the
/// language of the process (the one of its voice, Options → Assistant → Voz). Any thread.
/// </summary>
internal sealed class ModulePersonal
{
    private volatile string? _prompt;

    public void Configure(JsonObject? section)
    {
        if (section is null) return;
        var now = section["prompt"] is JsonValue value && value.TryGetValue<string>(out var text) && text.Trim().Length > 0 ? text.Trim() : null;
        if (now == _prompt) return;
        _prompt = now;
        Log.Info(now is not null ? $"Asistente: personalidad propia ({now.Length} letras)" : "Asistente: personalidad del módulo");
    }

    /// <summary>The prompt written by the user; null: the module's.</summary>
    public string? Prompt => _prompt;
}
