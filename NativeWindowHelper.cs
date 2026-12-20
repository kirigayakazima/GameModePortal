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

    public static void ApplyWin11ThemeChrome(Window window, bool isDark, int captionColorRef, int borderColorRef)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int dark = isDark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));

        int round = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

        DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColorRef, sizeof(int));
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColorRef, sizeof(int));
    }

    /// <summary>
    /// Generates a crisp vector BGRA icon matching Assets\app.ico using pure WPF DrawingVisual -> Win32 HICON (zero System.Drawing dependency!).
    /// </summary>
    private static byte[] RenderIconPixels(int sz, bool activeGameMode)
    {
        double s = sz;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            double pad = s * 0.045;
            double box = s - pad * 2.0;
            double radius = box * 0.27;

            var c1 = activeGameMode ? Color.FromRgb(42, 214, 138) : Color.FromRgb(79, 140, 255);
            var cMid = activeGameMode ? Color.FromRgb(26, 178, 118) : Color.FromRgb(54, 168, 214);
            var c2 = activeGameMode ? Color.FromRgb(16, 138, 92) : Color.FromRgb(40, 192, 124);

            var bg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            bg.GradientStops.Add(new GradientStop(c1, 0.0));
            bg.GradientStops.Add(new GradientStop(cMid, 0.52));
            bg.GradientStops.Add(new GradientStop(c2, 1.0));
            bg.Freeze();
            dc.DrawRoundedRectangle(bg, null, new Rect(pad, pad, box, box), radius, radius);

            var gloss = new LinearGradientBrush { StartPoint = new Point(0.15, 0), EndPoint = new Point(0.85, 0.65) };
            gloss.GradientStops.Add(new GradientStop(Color.FromArgb(80, 255, 255, 255), 0.0));
            gloss.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));
            gloss.Freeze();
            double penW = Math.Max(1.0, s * 0.025);
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)), penW);
            pen.Freeze();
            dc.DrawRoundedRectangle(gloss, pen, new Rect(pad + penW * 0.5, pad + penW * 0.5, box - penW, box - penW), radius * 0.96, radius * 0.96);

            var bolt = new StreamGeometry();
            using (var ctx = bolt.Open())
            {
                ctx.BeginFigure(new Point(s * 0.565, s * 0.165), true, true);
                ctx.PolyLineTo(new[]
                {
                    new Point(s * 0.295, s * 0.535),
                    new Point(s * 0.490, s * 0.535),
                    new Point(s * 0.425, s * 0.835),
                    new Point(s * 0.705, s * 0.455),
                    new Point(s * 0.510, s * 0.455)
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

    public static IntPtr CreateTrayHIcon(bool activeGameMode, int sz = 32)
    {
        byte[] pixels = RenderIconPixels(sz, activeGameMode);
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
        IntPtr hIcon = CreateTrayHIcon(false, 48);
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
