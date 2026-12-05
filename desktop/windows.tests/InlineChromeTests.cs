using Cage.Windows;

internal static class InlineChromeTests
{
    internal static void Run()
    {
        var assertions = 0;
        void Check(bool value, string message)
        {
            assertions++;
            if (!value) throw new InvalidOperationException(message);
        }

        // The resize band above the WebView scales with the display.
        Check(InlineChrome.ResizeBand(96) == 4, "100% band is 4 px");
        Check(InlineChrome.ResizeBand(144) == 6, "150% band is 6 px");
        Check(InlineChrome.ResizeBand(192) == 8, "200% band is 8 px");
        Check(InlineChrome.CornerWidth(96) == 16 && InlineChrome.CornerWidth(192) == 32, "corner grips scale with DPI");

        // Only the band resizes; the corners take the diagonal edges.
        Check(InlineChrome.TopEdgeHit(500, 0, 1200, 96, maximized: false) == InlineChrome.HtTop, "top edge resizes vertically");
        Check(InlineChrome.TopEdgeHit(500, 3, 1200, 96, maximized: false) == InlineChrome.HtTop, "last band row still resizes");
        Check(InlineChrome.TopEdgeHit(500, 4, 1200, 96, maximized: false) == InlineChrome.HtClient, "below the band is client area");
        Check(InlineChrome.TopEdgeHit(0, 1, 1200, 96, maximized: false) == InlineChrome.HtTopLeft, "left corner");
        Check(InlineChrome.TopEdgeHit(15, 1, 1200, 96, maximized: false) == InlineChrome.HtTopLeft, "left corner width");
        Check(InlineChrome.TopEdgeHit(16, 1, 1200, 96, maximized: false) == InlineChrome.HtTop, "left corner ends");
        Check(InlineChrome.TopEdgeHit(1184, 1, 1200, 96, maximized: false) == InlineChrome.HtTopRight, "right corner");
        Check(InlineChrome.TopEdgeHit(1183, 1, 1200, 96, maximized: false) == InlineChrome.HtTop, "right corner starts at the grip width");
        Check(InlineChrome.TopEdgeHit(500, 7, 1200, 192, maximized: false) == InlineChrome.HtTop, "band grows at 200%");
        Check(InlineChrome.TopEdgeHit(500, -1, 1200, 96, maximized: false) == InlineChrome.HtClient, "points above the client are not the band");

        // A maximized window has no band and cannot be resized from the top.
        Check(InlineChrome.TopEdgeHit(500, 0, 1200, 96, maximized: true) == InlineChrome.HtClient, "maximized window has no top resize");

        // Restored windows give the whole caption to the client area; maximized
        // windows keep the frame strip that lies beyond the monitor.
        Check(InlineChrome.ClientTop(100, maximized: false, 96) == 100, "restored client starts at the window top");
        int inset = InlineChrome.MaximizedTopInset(96);
        Check(inset > 0 && inset < 32, $"maximized inset is the frame thickness, got {inset}");
        Check(InlineChrome.ClientTop(-inset, maximized: true, 96) == 0, "maximized client starts at the monitor top");
        Check(InlineChrome.MaximizedTopInset(192) >= inset, "maximized inset grows with DPI");

        // WM_NCHITTEST packs signed screen coordinates.
        Check(InlineChrome.ScreenPoint((IntPtr)((200 << 16) | 300)) == new Point(300, 200), "screen point unpacks x and y");
        Check(InlineChrome.ScreenPoint((IntPtr)((10 << 16) | 0xFFF6)) == new Point(-10, 10), "negative x on a left monitor");
        Check(InlineChrome.ScreenPoint((IntPtr)unchecked((int)0xFFEC0005)) == new Point(5, -20), "negative y on an upper monitor");

        Console.WriteLine($"Inline chrome regression: {assertions} assertions passed");
    }
}
