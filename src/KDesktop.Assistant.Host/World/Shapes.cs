namespace KDesktop.Assistant.Host.World;

/// <summary>A rectangle of the screen, in physical pixels (right and bottom outside it).</summary>
internal readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public bool Intersects(PixelRect other) => other.Left < Right && Left < other.Right && other.Top < Bottom && Top < other.Bottom;

    public override string ToString() => $"{Left},{Top} {Width}x{Height}";
}

/// <summary>A monitor: its bounds, its work area (without the taskbar) and its scaling (1.0 = 100 %).</summary>
internal sealed record MonitorInfo(int Index, PixelRect Bounds, PixelRect WorkArea, double DpiScale, bool IsPrimary);

/// <summary>The taskbar of one monitor and, on the main one, the notification area and the clock.</summary>
internal sealed record TaskbarInfo(int Monitor, PixelRect Bounds, PixelRect? Tray, PixelRect? Clock, bool AutoHide);

/// <summary>A visible top-level window: its handle, real bounds (DWM), title and process (lower case, without «.exe»).</summary>
internal sealed record WindowInfo(long Handle, PixelRect Bounds, string Title, string? Process, bool IsMaximized = false, bool Elevated = false);
