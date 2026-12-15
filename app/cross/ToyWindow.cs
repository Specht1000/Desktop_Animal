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
    Bitmap art;
    Pixmap shown; // what art was made from: a bowl changes as it empties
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
        shown = toy.Art;
        art = new Frame { Width = shown.Width, Height = shown.Height, Pixels = shown.Pixels }.ToBitmap();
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
        if ((kind == ToyKind.FoodBowl || kind == ToyKind.WaterBowl) && Toy.Refill(kind)) return; // already there: just filled
        new ToyWindow(kind).Show();
    }
    public void Tick()
    {
        double s = DesktopScaling;
        int left, right, bottom;
        if (toy.Alive && Desk.Area(Screens, new PixelPoint((int)(toy.X * s), (int)(toy.Y * s)), s, out left, out right, out bottom)) toy.Tick(left, right, bottom);
        if (!toy.Alive)
        {
            All.Remove(this);
            Toy.RemoveDead();
            Close();
            return;
        }
        if (toy.Art != shown)
        {
            shown = toy.Art;
            art = new Frame { Width = shown.Width, Height = shown.Height, Pixels = shown.Pixels }.ToBitmap();
            ((Image)Content).Source = art;
        }
        Position = new PixelPoint((int)((toy.X - width / 2) * s), (int)((toy.Y - height / 2) * s));
    }
}
