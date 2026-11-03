using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static KDesktop.Assistant.Host.Interop.Native;

namespace KDesktop.Assistant.Host.World;

/// <summary>A picture of a window, for the tools' eyes (<see cref="Runtime.ModuleSight"/>).</summary>
internal static unsafe class WindowThumbnail
{
    /// <summary>
    /// The window as it draws itself (<c>PrintWindow</c> with DWM, so covered parts are there too); when it will not
    /// (elevated windows refuse a normal-user process), what the screen shows of it. Scaled to fit
    /// <paramref name="maxSize"/> and frozen.
    /// </summary>
    public static ImageSource? Of(long handle, int maxSize)
    {
        var hwnd = (nint)handle;
        if (maxSize < 1 || !IsWindow(hwnd) || !GetWindowRect(hwnd, out var outer) || !WindowScanner.TryGetBounds(hwnd, out var frame)) return null;
        int width = outer.Right - outer.Left, height = outer.Bottom - outer.Top;
        if (width < 1 || height < 1 || width > 16384 || height > 16384) return null;

        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var header = new BITMAPINFOHEADER
        {
            biSize = (uint)sizeof(BITMAPINFOHEADER),
            biWidth = width,
            biHeight = -height, // top-down
            biPlanes = 1,
            biBitCount = 32,
        };
        var bitmap = CreateDIBSection(screen, &header, 0, out var bits, 0, 0);
        try
        {
            if (bitmap == 0 || bits is null) return null;
            var previous = SelectObject(memory, bitmap);
            if (!PrintWindow(hwnd, memory, PW_RENDERFULLCONTENT))
                BitBlt(memory, 0, 0, width, height, screen, outer.Left, outer.Top, SRCCOPY);
            SelectObject(memory, previous);

            // Without the invisible borders and the shadow: what DWM calls the window.
            var crop = new Int32Rect(frame.Left - outer.Left, frame.Top - outer.Top, frame.Right - frame.Left, frame.Bottom - frame.Top);
            if (crop.X < 0 || crop.Y < 0 || crop.Width < 1 || crop.Height < 1 || crop.X + crop.Width > width || crop.Y + crop.Height > height)
                crop = new Int32Rect(0, 0, width, height);
            var stride = width * 4;
            var full = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, (nint)bits, stride * height, stride);
            BitmapSource picture = new CroppedBitmap(full, crop);
            var scale = Math.Min(1.0, maxSize / (double)Math.Max(crop.Width, crop.Height));
            if (scale < 1) picture = new TransformedBitmap(picture, new ScaleTransform(scale, scale));
            // Copied out of the DIB before it goes, and frozen so any thread can use it.
            var result = new WriteableBitmap(picture);
            result.Freeze();
            return result;
        }
        finally
        {
            if (bitmap != 0) DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(0, screen);
        }
    }
}
