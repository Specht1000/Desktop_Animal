using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

// one borderless transparent window per dog; behavior is in Brain.cs
class DogWindow : Window
{
    public static List<DogWindow> All = new List<DogWindow>();
    static readonly Random Rng = new Random();
    static readonly Typeface NameFace = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);

    public string PetName;
    public readonly string Breed, CoatId;
    public readonly Brain Brain;
    readonly Color nameColor;
    readonly Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();

    public DogWindow(string petName, string breed, string coatId, System.Drawing.Color color, float startX)
    {
        PetName = petName;
        Breed = breed;
        CoatId = coatId;
        nameColor = Color.FromRgb(color.R, color.G, color.B);

        var standing = Sprites.Load(breed, "idle", coatId)[0];
        var (top, bottom) = standing.OpaqueRows();
        foreach (var n in Brain.Animations)
            frames[n] = Sprites.Load(breed, n, coatId).Select(f => f.ToBitmap()).ToArray();
        Brain = new Brain(standing.Width, standing.Height, top, bottom, global::Breed.Get(breed).Height, n => frames[n].Length, Rng);

        SystemDecorations = SystemDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        CanResize = false;
        Width = Brain.WinW;
        Height = Brain.WinH;
        Title = petName;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = new Canvas_(this);

        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen != null)
        {
            double s = DesktopScaling;
            Brain.X = (float)((screen.WorkingArea.X + screen.WorkingArea.Width * startX) / s);
            Brain.Y = (float)(screen.WorkingArea.Bottom / s - Brain.WinH);
        }
        Position = ToDesktop(Brain.X, Brain.Y);
        All.Add(this);
    }

    PixelPoint ToDesktop(float x, float y)
    {
        return new PixelPoint((int)(x * DesktopScaling), (int)(y * DesktopScaling));
    }

    int Logical(int desktop)
    {
        return (int)(desktop / DesktopScaling);
    }

    public void Tick()
    {
        double s = DesktopScaling;
        var center = ToDesktop(Brain.X + Brain.WinW / 2, Brain.Y + Brain.WinH / 2);
        var screen = Screens.ScreenFromPoint(center) ?? Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen == null) return;
        var area = screen.WorkingArea;
        var cursor = GlobalCursor.Position;
        Brain.Tick(Logical(cursor.X), Logical(cursor.Y), (int)(area.X / s), (int)(area.Right / s), (int)(area.Bottom / s));
        Position = ToDesktop(Brain.X, Brain.Y);
        ((Control)Content).InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        GlobalCursor.Last = this.PointToScreen(point.Position);
        var cursor = GlobalCursor.Position;
        // the right button opens the picker: some Linux desktops have no tray
        if (point.Properties.IsRightButtonPressed) App.OpenPicker();
        else if (point.Properties.IsLeftButtonPressed)
            Brain.Press(Logical(cursor.X), Logical(cursor.Y), (int)point.Position.X, (int)point.Position.Y);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        GlobalCursor.Last = this.PointToScreen(e.GetPosition(this));
        var cursor = GlobalCursor.Position;
        Brain.Move(Logical(cursor.X), Logical(cursor.Y));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left) Brain.Release();
    }

    // Alt+F4 / Cmd+W must not close a dog; use the picker to remove it
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing && All.Contains(this) && !e.IsProgrammatic) e.Cancel = true;
        base.OnClosing(e);
    }

    // shows the new name right away, not only on the next click
    public void Rename(string name)
    {
        PetName = name;
        Title = name;
        Brain.NameTicks = 90;
    }

    public void Remove()
    {
        All.Remove(this);
        Close();
    }

    class Canvas_ : Control
    {
        readonly DogWindow dog;

        public Canvas_(DogWindow dog) { this.dog = dog; }

        public override void Render(DrawingContext g)
        {
            var b = dog.Brain;
            g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            if (b.NameTicks > 0) DrawName(g);
            if (b.ShowZzz) DrawZzz(g);

            var image = dog.frames[b.Anim][b.FrameIndex];
            var target = new Rect((b.WinW - b.SpriteW) / 2, Brain.Top, b.SpriteW, b.SpriteH);
            var flip = b.FacingLeft ? new Matrix(-1, 0, 0, 1, b.WinW, 0) : Matrix.Identity;
            using (g.PushTransform(flip))
            using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                g.DrawImage(image, target);
        }

        static FormattedText Text(string text, double size, IBrush brush)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, NameFace, size, brush);
        }

        // outlined name with a heart beside it
        void DrawName(DrawingContext g)
        {
            var b = dog.Brain;
            var text = Text(dog.PetName, 15, new SolidColorBrush(dog.nameColor));
            double tx = (b.WinW - text.Width - 18) / 2;
            var path = text.BuildGeometry(new Point(tx, b.HeadY + 4));
            var outline = new Pen(new SolidColorBrush(Color.FromArgb(230, 30, 30, 40)), 3.5, lineJoin: PenLineJoin.Round);
            if (path != null)
            {
                g.DrawGeometry(null, outline, path);
                g.DrawGeometry(new SolidColorBrush(dog.nameColor), null, path);
            }

            double hx = tx + text.Width + 2, hy = b.HeadY + 8;
            var heart = new StreamGeometry();
            using (var c = heart.Open())
            {
                c.BeginFigure(new Point(hx + 7, hy + 4), true);
                c.CubicBezierTo(new Point(hx + 7, hy - 2), new Point(hx, hy - 2), new Point(hx, hy + 4));
                c.CubicBezierTo(new Point(hx, hy + 8), new Point(hx + 5, hy + 11), new Point(hx + 7, hy + 14));
                c.CubicBezierTo(new Point(hx + 9, hy + 11), new Point(hx + 14, hy + 8), new Point(hx + 14, hy + 4));
                c.CubicBezierTo(new Point(hx + 14, hy - 2), new Point(hx + 7, hy - 2), new Point(hx + 7, hy + 4));
                c.EndFigure(true);
            }
            g.DrawGeometry(Brushes.Crimson, new Pen(new SolidColorBrush(Color.FromArgb(200, 60, 0, 10)), 2), heart);
        }

        void DrawZzz(DrawingContext g)
        {
            var b = dog.Brain;
            int count = (b.Ticks / 10) % 3;
            var brush = new SolidColorBrush(Color.FromArgb(230, 245, 245, 255));
            for (int z = 0; z <= count; z++)
            {
                double zx = b.FacingLeft ? 20 - z * 8 : b.WinW - 40 + z * 8;
                g.DrawText(Text("z", (8 + z * 2) * 1.33, brush), new Point(zx, b.HeadY + Brain.Top + 18 - z * 12));
            }
        }
    }
}
