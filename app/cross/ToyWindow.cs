using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

// the window of a treat or a ball
class ToyWindow : Window
{
    public static List<ToyWindow> All = new List<ToyWindow>();

    readonly Toy toy;
    readonly Bitmap art;
    readonly int width, height;

    ToyWindow(ToyKind kind)
    {
        SystemDecorations = SystemDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;

        // falls from the top of the work area of the main screen
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        double s = DesktopScaling;
        var area = screen == null ? new PixelRect(0, 0, 1000, 800) : screen.WorkingArea;
        toy = Toy.Drop(kind, (int)(area.X / s), (int)(area.Right / s), (int)(area.Y / s));
        art = new Frame { Width = toy.Art.Width, Height = toy.Art.Height, Pixels = toy.Art.Pixels }.ToBitmap();
        width = toy.Art.Width * Toy.Pixel;
        height = toy.Art.Height * Toy.Pixel;
        Width = width;
        Height = height;
        Position = new PixelPoint(-1000, -1000);
        Content = new Image { Source = art, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapInterpolationMode((Image)Content, BitmapInterpolationMode.None);
        All.Add(this);
    }

    public static void Drop(ToyKind kind)
    {
        new ToyWindow(kind).Show();
    }
    public void Tick()
    {
        double s = DesktopScaling;
        var screen = Screens.ScreenFromPoint(new PixelPoint((int)(toy.X * s), (int)(toy.Y * s))) ?? Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen != null && toy.Alive) toy.Tick((int)(screen.WorkingArea.X / s), (int)(screen.WorkingArea.Right / s), (int)(screen.WorkingArea.Bottom / s));
        if (!toy.Alive)
        {
            All.Remove(this);
            Toy.RemoveDead();
            Close();
            return;
        }
        Position = new PixelPoint((int)((toy.X - width / 2) * s), (int)((toy.Y - height / 2) * s));
    }
}
