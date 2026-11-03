using System.Text.Json.Nodes;
using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Localization;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// What the assistant has of its own (the <c>personal</c> section of <c>config</c>): the personality written for it. It
/// speaks in the language of the process (the one of its voice, Options → Assistant → Voz). Any thread.
/// </summary>
internal sealed class ModulePersonal
{
    private volatile AssistantPersonal? _own;

    public void Configure(JsonObject? section)
    {
        if (section is null) return;
        var now = AssistantPersonal.FromJson(section).GetValueOrDefault(AssistantTargeting.KDesktop);
        if (now == _own) return;
        _own = now;
        Log.Info(now?.Prompt is { } prompt ? $"Asistente: personalidad propia ({prompt.Length} letras)" : "Asistente: personalidad del módulo");
    }

    /// <summary>What the assistant has of its own (null: nothing), whoever <paramref name="id"/> is.</summary>
    public AssistantPersonal? Of(string? id) => _own;

    /// <summary>The language it speaks in: the process's.</summary>
    public static string LanguageOf(string? id) => Loc.Instance.Language;
}
