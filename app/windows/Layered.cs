using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// the floor and the walls for something at a point: its screen, widened over the screens next to it
static class Desk
{
    public static void Area(Point p, out int left, out int right, out int bottom)
    {
        var screens = Screen.AllScreens;
        var areas = new Rectangle[screens.Length];
        var here = Screen.FromPoint(p);
        int current = 0;
        for (int i = 0; i < screens.Length; i++)
        {
            areas[i] = screens[i].WorkingArea;
            if (screens[i].Equals(here)) current = i;
        }
        Brain.Span(areas, current, out left, out right);
        bottom = areas[current].Bottom;
    }
}

// per-pixel transparent windows: what a dog or a toy needs to show a bitmap
static class Layered
{
    public const int ExStyle = 0x80 | 0x8 | 0x80000; // toolwindow, topmost, layered

    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref Point p, ref Size sz, IntPtr sdc, ref Point sp, int k, ref Blend b, int f);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }

    public static void Present(Form form, Bitmap bmp, int x, int y)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero), memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memDc, hBitmap);
        var position = new Point(x, y);
        var size = new Size(bmp.Width, bmp.Height);
        var source = new Point(0, 0);
        var blend = new Blend { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
        UpdateLayeredWindow(form.Handle, screenDc, ref position, ref size, memDc, ref source, 0, ref blend, 2);
        SelectObject(memDc, old);
        DeleteObject(hBitmap);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }
}
