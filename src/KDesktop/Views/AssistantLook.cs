using System.Windows.Media;
using KDesktop.Core.Assistant;
using KDesktop.Core.Localization;
using KDesktop.Services;

namespace KDesktop.Views;

/// <summary>A choice of wake word for the assistant (null id: none).</summary>
public sealed record WakeOption(string? Id, string Name)
{
    public override string ToString() => Name;
}

/// <summary>One of the assistant's wake words, as a chip with its ✕ (<paramref name="RemoveText"/>: its tooltip).</summary>
public sealed record WakeChip(string Id, string Name, string RemoveText);

/// <summary>A model to think with (stage 3.2): <paramref name="Value"/> empty is the general one.</summary>
public sealed record ModelOption(string Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>How K-Desktop's assistant looks in the pages: its icon and how it is doing.</summary>
public static class AssistantLook
{
    /// <summary>K-Desktop's own icon, as the assistant.</summary>
    public static ImageSource? SystemIcon => IconProvider.Asset("KDesktop");

    /// <summary>How the module is doing in a few words, and the brush of its colour (status icon, Options and the panel).</summary>
    public static (string Text, string Brush) Summary(App app) =>
        ProcessSummary(app)
        ?? (app.Config.Settings.AssistantDisabled
            ? (Loc.T("assistantState.disabled", App.AssistantName), "Kd.Warning")
            : (Loc.T("assistantState.systemActive", App.AssistantName), "Kd.Success"));

    /// <summary>How the assistant is doing (the hero of Panel → Assistant).</summary>
    public static (string Text, string Brush) Summary(App app, string id) => Summary(app);

    /// <summary>How it is called: «Se le llama «Dot» o con F8», «Sin palabra ni tecla».</summary>
    public static string CallText(App app)
    {
        var names = app.AssistantWakeWords.Select(id => app.Voice.WakeWords.Words.FirstOrDefault(w => w.Id == id)?.Name)
            .OfType<string>().Select(n => $"«{n}»").ToList();
        var word = names.Count > 0 ? string.Join(", ", names) : null;
        var key = app.AssistantTalkHotkey;
        return (word, key.Length > 0 ? key : null) switch
        {
            ({ } w, { } k) => Loc.T("assistantOptions.callBoth", w, k),
            ({ } w, null) => Loc.T("assistantOptions.callWord", w),
            (null, { } k) => Loc.T("assistantOptions.callKey", k),
            _ => Loc.T("assistantOptions.callNone"),
        };
    }

    /// <summary>The module off, or its process not running: that says it all.</summary>
    private static (string Text, string Brush)? ProcessSummary(App app)
    {
        if (app.Assistant is not { } supervisor) return (Loc.T("assistantState.off"), "TextFillColorTertiaryBrush");
        return supervisor.State switch
        {
            AssistantProcessState.Starting => (Loc.T("assistantState.starting"), "Kd.Warning"),
            AssistantProcessState.Restarting => (Loc.T("assistantState.restarting"), "Kd.Warning"),
            AssistantProcessState.Off => (Loc.T("assistantState.stopped"), "Kd.Danger"),
            _ => null,
        };
    }
}
