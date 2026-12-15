using System;
using System.Runtime.InteropServices;
using Avalonia;

// Position of the mouse anywhere on the desktop, which Avalonia does not offer.
// Without it (for example on pure Wayland) the dogs still live, they just do not chase the mouse.
static class GlobalCursor
{
    // last position seen by our own windows, used when the system call is not available
    public static PixelPoint Last;

    static IntPtr display;
    static bool broken;

    public static PixelPoint Position
    {
        get
        {
            if (broken) return Last;
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    if (GetCursorPos(out var p)) Last = new PixelPoint(p.X, p.Y);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    var e = CGEventCreate(IntPtr.Zero);
                    if (e != IntPtr.Zero)
                    {
                        var p = CGEventGetLocation(e);
                        CFRelease(e);
                        Last = new PixelPoint((int)p.X, (int)p.Y);
                    }
                }
                else
                {
                    if (display == IntPtr.Zero) display = XOpenDisplay(IntPtr.Zero);
                    if (display == IntPtr.Zero) broken = true;
                    else if (XQueryPointer(display, XDefaultRootWindow(display), out _, out _, out int x, out int y, out _, out _, out _))
                        Last = new PixelPoint(x, y);
                }
            }
            catch (DllNotFoundException) { broken = true; }
            catch (EntryPointNotFoundException) { broken = true; }
            return Last;
        }
    }

    [StructLayout(LayoutKind.Sequential)] struct WinPoint { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out WinPoint p);

    [StructLayout(LayoutKind.Sequential)] struct CGPoint { public double X, Y; }
    const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    [DllImport(CoreGraphics)] static extern IntPtr CGEventCreate(IntPtr source);
    [DllImport(CoreGraphics)] static extern CGPoint CGEventGetLocation(IntPtr e);
    [DllImport(CoreFoundation)] static extern void CFRelease(IntPtr o);

    [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(IntPtr name);
    [DllImport("libX11.so.6")] static extern IntPtr XDefaultRootWindow(IntPtr display);
    [DllImport("libX11.so.6")] static extern bool XQueryPointer(IntPtr display, IntPtr window, out IntPtr root, out IntPtr child,
        out int rootX, out int rootY, out int winX, out int winY, out uint mask);
}
