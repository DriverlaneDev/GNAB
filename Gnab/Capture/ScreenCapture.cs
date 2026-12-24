using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Gnab.UI;

namespace Gnab.Capture;

public static class ScreenCapture
{
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const int DwmwaExtendedFrameBounds = 9;

    private const int SmXVirtualScreen = 76;
    private const int SmYVirtualScreen = 77;
    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;

    /// <summary>
    /// True physical bounds of the whole virtual desktop, spanning every monitor. Queried straight from
    /// GetSystemMetrics rather than SystemInformation.VirtualScreen so the result is always raw device
    /// pixels regardless of per-monitor scaling. The origin can be negative when a secondary monitor sits
    /// above or to the left of the primary.
    /// </summary>
    public static Rectangle GetVirtualScreenBounds() => new(
        GetSystemMetrics(SmXVirtualScreen),
        GetSystemMetrics(SmYVirtualScreen),
        GetSystemMetrics(SmCxVirtualScreen),
        GetSystemMetrics(SmCyVirtualScreen));

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public static Bitmap CaptureFullScreen() => Grab(GetVirtualScreenBounds());

    private static Bitmap Grab(Rectangle bounds)
    {
        var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        return bmp;
    }

    public static Bitmap? CaptureActiveWindow()
    {
        var hWnd = ForegroundHelper.GetForegroundWindow();
        if (hWnd == IntPtr.Zero) return null;

        var hr = DwmGetWindowAttribute(hWnd, DwmwaExtendedFrameBounds, out var rect, Marshal.SizeOf<RECT>());
        if (hr != 0 && !GetWindowRect(hWnd, out rect))
        {
            return null;
        }

        var bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return bounds.Width <= 0 || bounds.Height <= 0 ? null : Grab(bounds);
    }
}
