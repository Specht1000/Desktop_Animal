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
    public readonly string Breed, CoatId, HatId;
    public readonly System.Drawing.Color NameColor;
    public readonly Brain Brain;
    readonly Color nameColor;
    readonly Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();
    readonly Dictionary<string, (int x, int top)[]> heads = new Dictionary<string, (int x, int top)[]>(); // per frame: where a hat goes
    readonly Hat hat;
    readonly Bitmap hatArt;
    readonly int hatScale;
    readonly double scale; // screen units per sprite pixel

    public DogWindow(string petName, string breed, string coatId, string hatId, System.Drawing.Color color, float startX)
    {
        PetName = petName;
        Breed = breed;
        CoatId = coatId;
        NameColor = color;
        nameColor = Color.FromRgb(color.R, color.G, color.B);
        hat = Accessories.Find(hatId);
        HatId = hat == null ? "" : hat.Id;

        var loaded = new Dictionary<string, Frame[]>();
        foreach (var n in Brain.Animations)
        {
            loaded[n] = Sprites.Load(breed, n, coatId);
            frames[n] = loaded[n].Select(f => f.ToBitmap()).ToArray();
        }
        var standing = loaded["idle"][0];
        var (top, bottom) = standing.OpaqueRows();
        int dogHeight = global::Breed.Get(breed).Height, hatHeight = 0;
        if (hat != null)
        {
            hatScale = Accessories.Scale(dogHeight, hat);
            hatHeight = (hat.Art.Height - 2) * hatScale;
            hatArt = new Frame { Width = hat.Art.Width, Height = hat.Art.Height, Pixels = hat.Art.Pixels }.ToBitmap();
            foreach (var n in Brain.Animations)
                heads[n] = loaded[n].Select(f =>
                {
                    Accessories.Anchor(f.Pixels, f.Width, f.Height, out int x, out int t);
                    return (x, t);
                }).ToArray();
        }
        Brain = new Brain(standing.Width, standing.Height, top, bottom, dogHeight, n => frames[n].Length, Rng, hatHeight);
        Brain.Energy = global::Breed.Get(breed).Energy;
        Brain.Sleepiness = global::Breed.Get(breed).Sleepiness;
        scale = Brain.SpriteW / (double)standing.Width;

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

    public float X { get { return Brain.X; } }

    public void MoveTo(float x)
    {
        Brain.X = x;
        Position = ToDesktop(Brain.X, Brain.Y);
    }

    // shows the name and the heart, as after a click
    public void ShowName()
    {
        Brain.NameTicks = 90;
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
        int left, right, bottom;
        if (!Desk.Area(Screens, center, s, out left, out right, out bottom)) return;
        var cursor = GlobalCursor.Position;
        Brain.Target = Toy.Nearest(Brain.X + Brain.WinW / 2, bottom);
        Brain.Tick(Logical(cursor.X), Logical(cursor.Y), left, right, bottom);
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
            var target = new Rect((b.WinW - b.SpriteW) / 2, b.Top, b.SpriteW, b.SpriteH);
            var flip = b.FacingLeft ? new Matrix(-1, 0, 0, 1, b.WinW, 0) : Matrix.Identity;
            using (g.PushTransform(flip))
            {
                using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                    g.DrawImage(image, target);
                if (dog.hat != null) DrawHat(g);
            }
        }

        // on the head of the current frame; drawn inside the flip, so it follows the dog
        void DrawHat(DrawingContext g)
        {
            var b = dog.Brain;
            var head = dog.heads[b.Anim][b.FrameIndex];
            int w = dog.hat.Art.Width * dog.hatScale, h = dog.hat.Art.Height * dog.hatScale;
            double x = (b.WinW - b.SpriteW) / 2.0 + head.x * dog.scale, y = b.Top + head.top * dog.scale;
            using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
                g.DrawImage(dog.hatArt, new Rect(Math.Round(x - w / 2.0), Math.Round(y - h + Accessories.Overlap(dog.hatScale)), w, h));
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
                g.DrawText(Text("z", (8 + z * 2) * 1.33, brush), new Point(zx, b.HeadY + b.Top + 18 - z * 12));
            }
        }
    }
}

// the floor and the walls for something at a desktop point: its screen, widened over the screens next to it (logical units)
static class Desk
{
    public static bool Area(Screens screens, PixelPoint point, double scale, out int left, out int right, out int bottom)
    {
        left = right = bottom = 0;
        var all = screens.All;
        var here = screens.ScreenFromPoint(point) ?? screens.Primary ?? all.FirstOrDefault();
        if (here == null) return false;
        var areas = new System.Drawing.Rectangle[all.Count];
        int current = 0;
        for (int i = 0; i < areas.Length; i++)
        {
            var a = all[i].WorkingArea;
            areas[i] = new System.Drawing.Rectangle((int)(a.X / scale), (int)(a.Y / scale), (int)(a.Width / scale), (int)(a.Height / scale));
            if (a == here.WorkingArea) current = i;
        }
        Brain.Span(areas, current, out left, out right);
        bottom = areas[current].Bottom;
        return true;
    }
}
