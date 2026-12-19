using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GameModePortal;

internal static class NativeWindowHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWCP_ROUND = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, IntPtr lpvBits);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool DeleteObject(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct ICONINFO
    {
        public bool fIcon;
        public int xHotspot;
        public int yHotspot;
        public IntPtr hbmMask;
        public IntPtr hbmColor;
    }

    public static void ApplyWin11DarkChrome(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int dark = 1;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));

        int round = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

        // Seamless obsidian caption color (#11141B in COLORREF 0x00BBGGRR)
        int captionColor = 0x001B1411;
        DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

        // Subtle dark border (#2A3142)
        int borderColor = 0x0042312A;
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
    }

    /// <summary>
    /// Generates a crisp 32x32 BGRA icon using pure WPF DrawingVisual -> Win32 HICON (zero System.Drawing dependency!).
    /// </summary>
    private static byte[] RenderIconPixels(bool activeGameMode)
    {
        const int sz = 32;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var c1 = activeGameMode ? Color.FromRgb(42, 208, 134) : Color.FromRgb(79, 140, 255);
            var c2 = activeGameMode ? Color.FromRgb(22, 148, 96) : Color.FromRgb(44, 88, 198);
            var bg = new LinearGradientBrush(c1, c2, 45);
            dc.DrawRoundedRectangle(bg, null, new Rect(2, 2, 28, 28), 8, 8);

            var bolt = new StreamGeometry();
            using (var ctx = bolt.Open())
            {
                ctx.BeginFigure(new Point(18.5, 6.5), true, true);
                ctx.PolyLineTo(new[]
                {
                    new Point(10.5, 17.0),
                    new Point(16.0, 17.0),
                    new Point(13.5, 25.5),
                    new Point(21.5, 15.0),
                    new Point(16.0, 15.0)
                }, true, true);
            }
            bolt.Freeze();
            dc.DrawGeometry(Brushes.White, null, bolt);
        }

        var rtb = new RenderTargetBitmap(sz, sz, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var pixels = new byte[sz * sz * 4];
        rtb.CopyPixels(pixels, sz * 4, 0);
        return pixels;
    }

    public static IntPtr CreateTrayHIcon(bool activeGameMode)
    {
        const int sz = 32;
        byte[] pixels = RenderIconPixels(activeGameMode);
        IntPtr pColorBits = Marshal.AllocHGlobal(pixels.Length);
        IntPtr pMaskBits = Marshal.AllocHGlobal(sz * sz / 8);
        try
        {
            Marshal.Copy(pixels, 0, pColorBits, pixels.Length);
            var zeros = new byte[sz * sz / 8];
            Marshal.Copy(zeros, 0, pMaskBits, zeros.Length);

            IntPtr hColor = CreateBitmap(sz, sz, 1, 32, pColorBits);
            IntPtr hMask = CreateBitmap(sz, sz, 1, 1, pMaskBits);
            try
            {
                var ii = new ICONINFO { fIcon = true, hbmColor = hColor, hbmMask = hMask };
                return CreateIconIndirect(ref ii);
            }
            finally
            {
                DeleteObject(hColor);
                DeleteObject(hMask);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pColorBits);
            Marshal.FreeHGlobal(pMaskBits);
        }
    }

    public static void FreeHIcon(IntPtr hIcon)
    {
        if (hIcon != IntPtr.Zero) DestroyIcon(hIcon);
    }

    public static ImageSource CreateWindowIconSource()
    {
        IntPtr hIcon = CreateTrayHIcon(false);
        try
        {
            return Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
