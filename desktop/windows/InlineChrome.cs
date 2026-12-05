using System.Runtime.InteropServices;

namespace Cage.Windows;

// The workbench draws its own title bar once it asks for one. The caption is
// removed from the non-client area while the resizable frame, shadow, snapping
// and Windows 11 rounded corners stay native. The WebView covers the client
// area, so a thin band at the top stays with the form for resizing.
internal static class InlineChrome
{
    internal const int WmNcCalcSize = 0x0083;
    internal const int WmNcHitTest = 0x0084;
    internal const int HtClient = 1;
    internal const int HtTop = 12;
    internal const int HtTopLeft = 13;
    internal const int HtTopRight = 14;

    private const int SmCyFrame = 33;
    private const int SmCxPaddedBorder = 92;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    // Windows 10 22H2 is the oldest supported release. High contrast keeps the
    // system caption, which follows the user's contrast theme.
    internal static bool Supported =>
        OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) && !SystemInformation.HighContrast;

    internal static int Dpi(IntPtr window)
    {
        uint dpi = GetDpiForWindow(window);
        return dpi == 0 ? 96 : (int)dpi;
    }

    // A maximized window extends past the monitor by the frame on every side.
    // The caption used to cover that strip at the top; the client area now must.
    internal static int MaximizedTopInset(int dpi) =>
        GetSystemMetricsForDpi(SmCyFrame, (uint)dpi) + GetSystemMetricsForDpi(SmCxPaddedBorder, (uint)dpi);

    internal static int ResizeBand(int dpi) => Math.Max(1, (int)Math.Round(4 * dpi / 96.0));

    internal static int CornerWidth(int dpi) => Math.Max(8, (int)Math.Round(16 * dpi / 96.0));

    internal static bool Maximized(IntPtr window) => IsZoomed(window);

    internal static void RefreshFrame(IntPtr window) =>
        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);

    // lParam of WM_NCCALCSIZE (wParam TRUE) points at NCCALCSIZE_PARAMS, whose
    // first RECT is the proposed window rectangle on entry and the client
    // rectangle once DefWindowProc returns.
    internal static int ProposedTop(IntPtr parameters) => Marshal.PtrToStructure<Rect>(parameters).Top;

    internal static void SetClientTop(IntPtr parameters, int top)
    {
        var client = Marshal.PtrToStructure<Rect>(parameters);
        client.Top = top;
        Marshal.StructureToPtr(client, parameters, false);
    }

    internal static int ClientTop(int windowTop, bool maximized, int dpi) =>
        windowTop + (maximized ? MaximizedTopInset(dpi) : 0);

    // Only the band above the WebView reaches the form's own hit test.
    internal static int TopEdgeHit(int x, int y, int clientWidth, int dpi, bool maximized)
    {
        if (maximized || y < 0 || y >= ResizeBand(dpi)) return HtClient;
        int corner = CornerWidth(dpi);
        if (x < corner) return HtTopLeft;
        if (x >= clientWidth - corner) return HtTopRight;
        return HtTop;
    }

    internal static Point ScreenPoint(IntPtr lParam)
    {
        long value = lParam.ToInt64();
        return new Point(unchecked((short)(value & 0xFFFF)), unchecked((short)((value >> 16) & 0xFFFF)));
    }
}
