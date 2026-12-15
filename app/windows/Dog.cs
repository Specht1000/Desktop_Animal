using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Dog : Form
{
    public static List<Dog> All = new List<Dog>();
    static readonly Random Rng = new Random();
    static readonly Font NameFont = new Font("Segoe UI", 11, FontStyle.Bold);

    public string PetName;
    public readonly string Breed, CoatId;
    readonly Color nameColor;
    readonly Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();
    readonly Brain brain;

    public Dog(string petName, string breed, string coatId, Color nameColor, float startX)
    {
        PetName = petName;
        Breed = breed;
        CoatId = coatId;
        this.nameColor = nameColor;
        foreach (var n in Brain.Animations)
            frames[n] = Sprites.Load(breed, n, coatId);

        var standing = frames["idle"][0];
        int top = OpaqueRow(standing, 0, 1), bottom = OpaqueRow(standing, standing.Height - 1, -1);
        brain = new Brain(standing.Width, standing.Height, top, bottom, global::Breed.Get(breed).Height, n => frames[n].Length, Rng);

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

    // shows the new name right away, not only on the next click
    public void Rename(string name)
    {
        PetName = name;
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
            c.ExStyle |= 0x80 | 0x8 | 0x80000; // toolwindow, topmost, layered
            return c;
        }
    }

    public void Tick()
    {
        var center = new Point((int)brain.X + brain.WinW / 2, (int)brain.Y + brain.WinH / 2);
        var area = Screen.FromPoint(center).WorkingArea;
        brain.Tick(Cursor.Position.X, Cursor.Position.Y, area.Left, area.Right, area.Bottom);
        Render();
    }

    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref Point p, ref Size sz, IntPtr sdc, ref Point sp, int k, ref Blend b, int f);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }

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
                g.DrawImage(frames[brain.Anim][brain.FrameIndex], (brain.WinW - brain.SpriteW) / 2, Brain.Top, brain.SpriteW, brain.SpriteH);
                g.Restore(saved);
            }
            Present(bmp);
        }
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
            using (var b = new SolidBrush(nameColor)) g.FillPath(b, path);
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
            using (var font = new Font("Segoe UI", 8 + z * 2, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(230, 245, 245, 255)))
            {
                float zx = brain.FacingLeft ? 20 - z * 8 : brain.WinW - 40 + z * 8;
                g.DrawString("z", font, b, zx, brain.HeadY + Brain.Top + 18 - z * 12);
            }
        }
    }

    // per-pixel transparent window
    void Present(Bitmap bmp)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero), memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memDc, hBitmap);
        var position = new Point((int)brain.X, (int)brain.Y);
        var size = new Size(brain.WinW, brain.WinH);
        var source = new Point(0, 0);
        var blend = new Blend { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
        UpdateLayeredWindow(Handle, screenDc, ref position, ref size, memDc, ref source, 0, ref blend, 2);
        SelectObject(memDc, old);
        DeleteObject(hBitmap);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }
}
