using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

class Dog : Form
{
    public static List<Dog> All = new List<Dog>();
    static readonly Random Rng = new Random();
    static readonly Font NameFont = new Font("Segoe UI", 11, FontStyle.Bold);
    static readonly Font[] ZFonts = { new Font("Segoe UI", 8, FontStyle.Bold), new Font("Segoe UI", 10, FontStyle.Bold), new Font("Segoe UI", 12, FontStyle.Bold) };
    static readonly SolidBrush ZBrush = new SolidBrush(Color.FromArgb(230, 245, 245, 255));

    public string PetName;
    public readonly string Breed, CoatId, HatId;
    public readonly Color NameColor;
    readonly Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();
    readonly Dictionary<string, Point[]> heads = new Dictionary<string, Point[]>(); // per frame: where a hat goes
    readonly Hat hat;
    readonly Bitmap hatArt;
    readonly int hatScale;
    readonly float scale; // screen pixels per sprite pixel
    readonly Brain brain;
    int lastX = int.MinValue, lastY, lastFrame, lastZ; // what was drawn last
    string lastAnim;
    bool lastFacing, lastName;

    public Dog(string petName, string breed, string coatId, string hatId, Color nameColor, float startX)
    {
        PetName = petName;
        Breed = breed;
        CoatId = coatId;
        NameColor = nameColor;
        hat = Accessories.Find(hatId);
        HatId = hat == null ? "" : hat.Id;
        foreach (var n in Brain.Animations)
            frames[n] = Sprites.Load(breed, n, coatId);

        var standing = frames["idle"][0];
        int top = OpaqueRow(standing, 0, 1), bottom = OpaqueRow(standing, standing.Height - 1, -1);
        int dogHeight = global::Breed.Get(breed).Height, hatHeight = 0;
        if (hat != null)
        {
            hatScale = Accessories.Scale(dogHeight, hat);
            hatHeight = (hat.Art.Height - 2) * hatScale;
            hatArt = Sprites.FromPixmap(hat.Art);
            foreach (var n in Brain.Animations)
            {
                var list = new List<Point>();
                foreach (var f in frames[n]) list.Add(Sprites.Head(f));
                heads[n] = list.ToArray();
            }
        }
        brain = new Brain(standing.Width, standing.Height, top, bottom, dogHeight, n => frames[n].Length, Rng, hatHeight);
        brain.Energy = global::Breed.Get(breed).Energy;
        brain.Sleepiness = global::Breed.Get(breed).Sleepiness;
        scale = brain.SpriteW / (float)standing.Width;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        Size = new Size(brain.WinW, brain.WinH);
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;

        var area = Screen.PrimaryScreen.WorkingArea;
        brain.X = area.Left + area.Width * startX;
        brain.Y = area.Bottom - brain.WinH;
        Location = new Point((int)brain.X, (int)brain.Y);

        MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Left) brain.Press(Cursor.Position.X, Cursor.Position.Y, e.X, e.Y);
        };
        MouseMove += (s, e) => brain.Move(Cursor.Position.X, Cursor.Position.Y);
        MouseUp += (s, e) =>
        {
            if (e.Button == MouseButtons.Left) brain.Release();
        };
        All.Add(this);
    }

    // first row with something drawn, scanning from "start" in the direction of "step"
    static int OpaqueRow(Bitmap b, int start, int step)
    {
        for (int row = start; row >= 0 && row < b.Height; row += step)
            for (int col = 0; col < b.Width; col++)
                if (b.GetPixel(col, row).A > 128) return row;
        return start;
    }

    // Alt+F4 must not close a dog; use the picker to remove it
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && All.Contains(this)) e.Cancel = true;
        base.OnFormClosing(e);
    }

    public float X { get { return brain.X; } }

    public void MoveTo(float x)
    {
        brain.X = x;
        Location = new Point((int)x, (int)brain.Y);
    }

    // shows the name and the heart, as after a click
    public void ShowName()
    {
        brain.NameTicks = 90;
    }

    public void Remove()
    {
        All.Remove(this);
        Close();
        foreach (var list in frames.Values)
            foreach (var b in list) b.Dispose();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var c = base.CreateParams;
            c.ExStyle |= Layered.ExStyle;
            return c;
        }
    }

    public void Tick()
    {
        var center = new Point((int)brain.X + brain.WinW / 2, (int)brain.Y + brain.WinH / 2);
        int left, right, bottom;
        Desk.Area(center, out left, out right, out bottom);
        brain.Target = Toy.Nearest(brain.X + brain.WinW / 2, bottom);
        brain.Tick(Cursor.Position.X, Cursor.Position.Y, left, right, bottom);
        // a sleeping or sitting dog looks the same as a moment ago: nothing to redraw
        int z = brain.ShowZzz ? (brain.Ticks / 10) % 3 : -1;
        bool name = brain.NameTicks > 0;
        if ((int)brain.X == lastX && (int)brain.Y == lastY && brain.Anim == lastAnim && brain.FrameIndex == lastFrame
            && brain.FacingLeft == lastFacing && name == lastName && z == lastZ) return;
        lastX = (int)brain.X; lastY = (int)brain.Y; lastAnim = brain.Anim; lastFrame = brain.FrameIndex;
        lastFacing = brain.FacingLeft; lastName = name; lastZ = z;
        Render();
    }

    void Render()
    {
        using (var bmp = new Bitmap(brain.WinW, brain.WinH, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                if (brain.NameTicks > 0) DrawName(g);
                if (brain.ShowZzz) DrawZzz(g);

                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var saved = g.Save();
                if (brain.FacingLeft)
                {
                    g.TranslateTransform(brain.WinW, 0);
                    g.ScaleTransform(-1, 1);
                }
                g.DrawImage(frames[brain.Anim][brain.FrameIndex], (brain.WinW - brain.SpriteW) / 2, brain.Top, brain.SpriteW, brain.SpriteH);
                if (hat != null) DrawHat(g);
                g.Restore(saved);
            }
            Layered.Present(this, bmp, (int)brain.X, (int)brain.Y);
        }
    }

    // on the head of the current frame; drawn inside the flip, so it follows the dog
    void DrawHat(Graphics g)
    {
        var head = heads[brain.Anim][brain.FrameIndex];
        int w = hat.Art.Width * hatScale, h = hat.Art.Height * hatScale;
        float x = (brain.WinW - brain.SpriteW) / 2f + head.X * scale, y = brain.Top + head.Y * scale;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(hatArt, new Rectangle((int)(x - w / 2f), (int)(y - h + Accessories.Overlap(hatScale)), w, h), 0, 0, hatArt.Width, hatArt.Height, GraphicsUnit.Pixel);
    }

    // outlined name with a heart beside it
    void DrawName(Graphics g)
    {
        var size = g.MeasureString(PetName, NameFont);
        float tx = (brain.WinW - size.Width - 18) / 2;
        using (var path = new GraphicsPath())
        {
            path.AddString(PetName, NameFont.FontFamily, (int)FontStyle.Bold, 15, new PointF(tx, brain.HeadY + 4), StringFormat.GenericDefault);
            using (var p = new Pen(Color.FromArgb(230, 30, 30, 40), 3.5f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
            using (var b = new SolidBrush(NameColor)) g.FillPath(b, path);
        }
        float hx = tx + size.Width + 2, hy = brain.HeadY + 8;
        using (var heart = new GraphicsPath())
        {
            heart.AddBezier(hx + 7, hy + 4, hx + 7, hy - 2, hx, hy - 2, hx, hy + 4);
            heart.AddBezier(hx, hy + 4, hx, hy + 8, hx + 5, hy + 11, hx + 7, hy + 14);
            heart.AddBezier(hx + 7, hy + 14, hx + 9, hy + 11, hx + 14, hy + 8, hx + 14, hy + 4);
            heart.AddBezier(hx + 14, hy + 4, hx + 14, hy - 2, hx + 7, hy - 2, hx + 7, hy + 4);
            using (var p = new Pen(Color.FromArgb(200, 60, 0, 10), 2)) g.DrawPath(p, heart);
            g.FillPath(Brushes.Crimson, heart);
        }
    }

    void DrawZzz(Graphics g)
    {
        int count = (brain.Ticks / 10) % 3;
        for (int z = 0; z <= count; z++)
        {
            float zx = brain.FacingLeft ? 20 - z * 8 : brain.WinW - 40 + z * 8;
            g.DrawString("z", ZFonts[z], ZBrush, zx, brain.HeadY + brain.Top + 18 - z * 12);
        }
    }
}
