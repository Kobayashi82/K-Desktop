using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KDesktop.Native;

internal static class UiNative
{
    // ── DWM ──────────────────────────────────────────────────────────────
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    public enum Backdrop { Auto = 0, None = 1, Mica = 2, Acrylic = 3, Tabbed = 4 }
    public enum Corner { Default = 0, DoNotRound = 1, Round = 2, RoundSmall = 3 }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

    public static bool SupportsBackdrop { get; } = Environment.OSVersion.Version.Build >= 22621;

    public static void SetDarkMode(IntPtr hwnd, bool dark)
    {
        var v = dark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref v, sizeof(int));
    }

    public static void SetCorners(IntPtr hwnd, Corner corner)
    {
        var v = (int)corner;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref v, sizeof(int));
    }

    /// <summary>Applies a system backdrop (acrylic/mica). Returns false when unsupported.</summary>
    public static bool SetBackdrop(IntPtr hwnd, Backdrop backdrop)
    {
        if (!SupportsBackdrop) return false;
        var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(hwnd, ref margins);
        var v = (int)backdrop;
        return DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref v, sizeof(int)) == 0;
    }

    // ── Window styles ────────────────────────────────────────────────────
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TRANSPARENT = 0x20, WS_EX_APPWINDOW = 0x40000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr value);

    public static void AddExStyle(IntPtr hwnd, bool toolWindow, bool noActivate, bool clickThrough = false)
    {
        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        style &= ~WS_EX_APPWINDOW;
        if (toolWindow) style |= WS_EX_TOOLWINDOW;
        if (noActivate) style |= WS_EX_NOACTIVATE;
        if (clickThrough) style |= WS_EX_TRANSPARENT;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
    }

    /// <summary>Lets the clicks go through a layered window to what is under it, or stops it.</summary>
    public static void SetClickThrough(IntPtr hwnd, bool on)
    {
        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        style = on ? style | WS_EX_TRANSPARENT : style & ~WS_EX_TRANSPARENT;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
    }

    // ── Positioning (physical pixels) ────────────────────────────────────
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetCursorPos(out POINT p);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    public const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    // ── keyboard layout (K-Board draws the keys of the one in use) ───────
    public const uint MAPVK_VSC_TO_VK_EX = 3;

    [DllImport("user32.dll")]
    public static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyExW")]
    public static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, [Out] char[] buffer, int size, uint flags, IntPtr hkl);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int processId);

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr hwnd);

    public static RECT WorkAreaAt(POINT p)
    {
        var mon = MonitorFromPoint(p, 2 /* MONITOR_DEFAULTTONEAREST */);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(mon, ref info);
        return info.rcWork;
    }

    public static POINT CursorPosition() => GetCursorPos(out var p) ? p : default;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    /// <summary>Whether a mouse button (left, right or middle) is held down right now, wherever it is.</summary>
    public static bool MouseButtonDown() => GetAsyncKeyState(0x01) < 0 || GetAsyncKeyState(0x02) < 0 || GetAsyncKeyState(0x04) < 0;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    /// <summary>The whole area and the work area (without the taskbar) of the monitor chosen in Options.</summary>
    public static (RECT Monitor, RECT Work) MonitorFor(Core.Model.ScreenChoice choice)
    {
        var mon = choice switch
        {
            Core.Model.ScreenChoice.Primary => MonitorFromPoint(default, 1 /* MONITOR_DEFAULTTOPRIMARY */),
            Core.Model.ScreenChoice.ActiveWindow when GetForegroundWindow() is var fg && fg != IntPtr.Zero => MonitorFromWindow(fg, 2),
            _ => MonitorFromPoint(CursorPosition(), 2 /* MONITOR_DEFAULTTONEAREST */),
        };
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(mon, ref info);
        return (info.rcMonitor, info.rcWork);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor, rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoEx(IntPtr hMonitor, ref MONITORINFOEX info);

    /// <summary>The monitor a window is on (the nearest one): its GDI name («\\.\DISPLAY1»), its whole area and its work area.</summary>
    public static (string Device, RECT Monitor, RECT Work) MonitorOf(IntPtr hwnd)
    {
        var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>(), szDevice = string.Empty };
        GetMonitorInfoEx(MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */), ref info);
        return (info.szDevice ?? string.Empty, info.rcMonitor, info.rcWork);
    }

    /// <summary>Whether <paramref name="hwnd"/> is the desktop (what «Mostrar el escritorio» brings to the front).</summary>
    public static bool IsDesktop(IntPtr hwnd) => hwnd != IntPtr.Zero && ClassName(hwnd) is "Progman" or "WorkerW";

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hwnd, [Out] char[] name, int max);

    private static string ClassName(IntPtr hwnd)
    {
        var name = new char[64];
        var length = GetClassName(hwnd, name, name.Length);
        return length > 0 ? new string(name, 0, length) : string.Empty;
    }

    /// <summary>
    /// Whether something covers <paramref name="monitor"/> whole: an exclusive full-screen game or a presentation
    /// (anywhere), or the window in front filling that monitor (a film, a borderless game). The desktop and K-Desktop's
    /// own windows never count.
    /// </summary>
    public static bool FullscreenOn(RECT monitor)
    {
        if (SHQueryUserNotificationState(out var state) == 0 && state is 3 /* D3D full screen */ or 4 /* presentation */) return true;
        // The window with the focus filling it; else (the focus elsewhere, also on the taskbar, the desktop or K-Desktop) the
        // window in front on that monitor decides: with the focus there, the film on the other screen showed the panel again.
        var fg = GetForegroundWindow();
        if (fg != IntPtr.Zero && GetWindowThreadProcessId(fg, out var pid) != 0 && pid != Environment.ProcessId
            && ClassName(fg) is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            && GetWindowRect(fg, out var r) && Fills(r, monitor)) return true;
        return FrontFills(monitor);
    }

    private static bool Fills(RECT r, RECT monitor) =>
        r.Left <= monitor.Left && r.Top <= monitor.Top && r.Right >= monitor.Right && r.Bottom >= monitor.Bottom;

    /// <summary>
    /// The window in front on <paramref name="monitor"/>, though the focus is on another one (a film on one screen while you
    /// work on the other): from the top down, the first real window over that monitor decides (overlays that let the
    /// mouse through, tool windows, cloaked ones, the shell and K-Desktop's own are passed by).
    /// </summary>
    private static bool FrontFills(RECT monitor)
    {
        var target = MonitorFromRect(ref monitor, 2 /* MONITOR_DEFAULTTONEAREST */);
        for (var w = GetTopWindow(IntPtr.Zero); w != IntPtr.Zero; w = GetWindow(w, 2 /* GW_HWNDNEXT */))
        {
            if (!IsWindowVisible(w) || IsIconic(w)) continue;
            var ex = GetWindowLongPtr(w, GWL_EXSTYLE).ToInt64();
            if ((ex & (WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0) continue;
            if (DwmGetWindowAttribute(w, 14 /* DWMWA_CLOAKED */, out var cloaked, sizeof(int)) == 0 && cloaked != 0) continue;
            if (!GetWindowRect(w, out var r) || r.Right - r.Left <= 0 || r.Bottom - r.Top <= 0) continue;
            // Not on this monitor: it says nothing about it. By the monitor Windows puts it on (where most of it is), not by
            // touching it: a window maximised on the next monitor sticks out a few invisible pixels of border into this one,
            // and it was taken for the one in front (the film full screen there never hid the panel).
            if (MonitorFromWindow(w, 2 /* MONITOR_DEFAULTTONEAREST */) != target) continue;
            GetWindowThreadProcessId(w, out var pid);
            if (pid == Environment.ProcessId) continue;
            var cls = ClassName(w);
            if (cls is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") continue;
            // The desktop, or a window that does not fill it, in front: nothing full screen there.
            if (cls is "Progman" or "WorkerW") return false;
            return Fills(r, monitor);
        }
        return false;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref RECT rect, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetTopWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hwnd);

    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    /// <summary>Left out of screenshots and screen recordings (Windows 10 2004 and later; before it, nothing).</summary>
    public const uint WDA_EXCLUDEFROMCAPTURE = 0x11;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    public static void MoveWindow(IntPtr hwnd, int x, int y) =>
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);

    /// <summary>
    /// Moves an overlay and puts it back over every window, also the topmost ones that came after it was created (a film
    /// or game at full screen goes topmost): a window that is only shown once and reused would otherwise stay under them.
    /// </summary>
    public static void MoveWindowOnTop(IntPtr hwnd, int x, int y) =>
        SetWindowPos(hwnd, new IntPtr(-1) /* HWND_TOPMOST */, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);

    public static IntPtr Handle(Window window) => new WindowInteropHelper(window).EnsureHandle();
}
