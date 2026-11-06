using KDesktop.Core.Engine;
using KDesktop.Core.Input;
using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

/// <summary>Records what the engine would show; runs "UI" work inline.</summary>
internal sealed class FakeUi : IUiServices
{
    public List<(string Text, OsdKind Kind)> Osd { get; } = [];

    public void ShowOsd(string text, OsdKind kind = OsdKind.Info, TimeSpan? duration = null, OsdLook? look = null)
    {
        lock (Osd) Osd.Add((text, kind));
        if (look?.Icon == "Chat24") lock (Said) Said.Add(text);
    }

    /// <summary>What «Mostrar mensaje» showed (the OSD with its icon).</summary>
    public List<string> Said { get; } = [];

    public IDisposable ShowPersistentOsd(string text, DateTime? countdownTo = null, string? icon = null)
    {
        ShowOsd(text);
        return new Nothing();
    }

    public IVoiceOsd ShowVoiceOsd(string text) => throw new NotSupportedException();
    public void ShowQuickMenu(string menuId, ForegroundWindow previousForeground) { }
    public void ShowMainWindow() { }
    public void RunOnUi(Action action) => action();
    public void RequestExit() { }

    /// <summary>What was put in the clipboard (nothing touches the real one).</summary>
    public List<string> Copied { get; } = [];

    public bool SetClipboardText(string text)
    {
        lock (Copied) Copied.Add(text);
        return true;
    }

    private sealed class Nothing : IDisposable { public void Dispose() { } }
}
