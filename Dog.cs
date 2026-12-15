using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

enum State { Idle, Blink, Sit, Walk, Run, Sleep, Stretch, Love, Jump, Fall, Land, Drag }

class Dog : Form
{
    const int Top_ = 34; // room above the drawing for the name
    const int Forever = 999999;

    public static List<Dog> All = new List<Dog>();
    static readonly Random Rng = new Random();
    static readonly Font NameFont = new Font("Segoe UI", 11, FontStyle.Bold);

    // on-screen size of a frame, the dog's standing height and the empty space above its head
    readonly int spriteW, spriteH, dogH, headY, WinW, WinH;

    public string PetName;
    public readonly string Breed, CoatId;
    readonly Color nameColor;
    readonly Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();

    State state = State.Idle;
    string anim = "idle";
    int frame, ticks, duration, nameTicks, stillTicks;
    float x, y, fallSpeed;
    bool facingLeft;
    bool pressed, dragging;
    Point dragOffset, pressPoint, lastCursor;
    Bitmap current;

    public Dog(string petName, string breed, string coatId, Color nameColor, float startX)
    {
        PetName = petName;
        Breed = breed;
        CoatId = coatId;
        this.nameColor = nameColor;
        foreach (var n in new[] { "idle", "blink", "sit", "walk", "run", "sleep", "stretch", "love", "jump", "fall", "land", "drag" })
            frames[n] = Sprites.Load(breed, n, coatId);

        var standing = frames["idle"][0];
        int top = OpaqueRow(standing, 0, 1), bottom = OpaqueRow(standing, standing.Height - 1, -1);
        dogH = global::Breed.Get(breed).Height;
        float scale = dogH / (float)(bottom - top + 1);
        spriteW = (int)Math.Round(standing.Width * scale);
        spriteH = (int)Math.Round(standing.Height * scale);
        headY = (int)(top * scale);
        WinW = Math.Max(spriteW, 132) + 40; // 132: a 12-letter name must fit
        WinH = spriteH + Top_;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        Size = new Size(WinW, WinH);
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;

        var area = Screen.PrimaryScreen.WorkingArea;
        x = area.Left + area.Width * startX;
        y = area.Bottom - WinH;
        Location = new Point((int)x, (int)y);

        MouseDown += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true;
            dragging = false;
            dragOffset = e.Location;
            pressPoint = Cursor.Position;
        };
        MouseMove += (s, e) =>
        {
            if (!pressed) return;
            var c = Cursor.Position;
            if (!dragging && (Math.Abs(c.X - pressPoint.X) > 5 || Math.Abs(c.Y - pressPoint.Y) > 5))
            {
                dragging = true;
                SetState(State.Drag, Forever);
            }
        };
        MouseUp += (s, e) =>
        {
            if (!pressed) return;
            pressed = false;
            if (dragging)
            {
                dragging = false;
                fallSpeed = 0;
                SetState(State.Fall, Forever);
            }
            else
            {
                // click: show name and heart
                nameTicks = 90;
                SetState(State.Love, 60);
            }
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

    void SetState(State s, int length)
    {
        state = s;
        duration = length;
        ticks = 0;
        frame = 0;
    }

    public void Tick()
    {
        ticks++;
        if (nameTicks > 0) nameTicks--;
        var area = Screen.FromPoint(new Point((int)x + WinW / 2, (int)y + WinH / 2)).WorkingArea;
        float floor = area.Bottom - WinH;
        var cursor = Cursor.Position;
        bool cursorMoved = cursor != lastCursor;
        lastCursor = cursor;

        if (state == State.Drag)
        {
            x = cursor.X - dragOffset.X;
            y = cursor.Y - dragOffset.Y;
            if (cursorMoved) stillTicks = 0;
            else stillTicks++;
        }
        else if (state == State.Fall)
        {
            fallSpeed += 1.5f;
            y += fallSpeed;
            if (y >= floor)
            {
                y = floor;
                SetState(State.Land, 16);
            }
        }
        else
        {
            y = floor;
            float dx = cursor.X - (x + WinW / 2), dy = cursor.Y - (y + WinH - dogH / 2);
            double dist = Math.Sqrt(dx * dx + dy * dy);
            bool near = dist < 200;
            if (state != State.Love && state != State.Land)
            {
                if (state == State.Sleep)
                {
                    if (dist < 70 && cursorMoved) SetState(State.Stretch, 36);
                }
                else if (near && cursorMoved && dist > 45)
                {
                    if (state != State.Run) SetState(State.Run, Forever);
                    facingLeft = dx < 0;
                }
                else if (state == State.Run && (!near || !cursorMoved || dist <= 45))
                {
                    SetState(State.Idle, 60 + Rng.Next(80));
                }
            }
            float speed = state == State.Walk ? 2.5f : state == State.Run ? 8f : 0;
            x += facingLeft ? -speed : speed;
            if (x < area.Left) { x = area.Left; facingLeft = false; }
            if (x > area.Right - WinW) { x = area.Right - WinW; facingLeft = true; }
            if (ticks > duration) PickNext();
        }
        Animate();
    }

    void Animate()
    {
        int delay;
        switch (state)
        {
            case State.Walk: anim = "walk"; delay = 3; break;
            case State.Run: anim = "run"; delay = 2; break;
            case State.Idle: anim = "idle"; delay = 5; break;
            case State.Blink: anim = "blink"; delay = 4; break;
            case State.Sit: anim = "sit"; delay = 6; break;
            case State.Sleep: anim = "sleep"; delay = 8; break;
            case State.Stretch: anim = "stretch"; delay = 6; break;
            case State.Love: anim = "love"; delay = 5; break;
            case State.Jump: anim = "jump"; delay = 3; break;
            case State.Fall: anim = "fall"; delay = 3; break;
            case State.Land: anim = "land"; delay = 4; break;
            default: anim = "drag"; delay = 3; break;
        }
        if (ticks % delay == 0 && !(state == State.Drag && stillTicks > 2)) frame++;

        var list = frames[anim];
        int n = list.Length, i;
        if (state == State.Sit || state == State.Stretch || state == State.Fall || state == State.Land || state == State.Love)
            i = Math.Min(n - 1, frame); // plays once
        else if (state == State.Sleep)
            i = frame < n - 1 ? frame : n - 2 + frame % 2; // ends alternating the last two
        else
            i = frame % n;
        current = list[i];
        Render();
    }

    void PickNext()
    {
        if (state == State.Stretch || state == State.Land)
        {
            SetState(State.Idle, 60);
            return;
        }
        int r = Rng.Next(100);
        facingLeft = Rng.Next(2) == 0;
        if (r < 30) SetState(State.Walk, 80 + Rng.Next(150));
        else if (r < 40) SetState(State.Run, 25 + Rng.Next(25));
        else if (r < 55) SetState(State.Idle, 60 + Rng.Next(80));
        else if (r < 63) SetState(State.Blink, 24);
        else if (r < 75) SetState(State.Sit, 80 + Rng.Next(100));
        else if (r < 85) SetState(State.Sleep, 300 + Rng.Next(500));
        else if (r < 92) SetState(State.Stretch, 36);
        else SetState(State.Jump, 21);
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
        if (current == null) return;
        using (var bmp = new Bitmap(WinW, WinH, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                if (nameTicks > 0) DrawName(g);
                if (state == State.Sleep && frame >= frames["sleep"].Length - 1) DrawZzz(g);

                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var saved = g.Save();
                if (facingLeft)
                {
                    g.TranslateTransform(WinW, 0);
                    g.ScaleTransform(-1, 1);
                }
                g.DrawImage(current, (WinW - spriteW) / 2, Top_, spriteW, spriteH);
                g.Restore(saved);
            }
            Present(bmp);
        }
    }

    // outlined name with a heart beside it
    void DrawName(Graphics g)
    {
        var size = g.MeasureString(PetName, NameFont);
        float tx = (WinW - size.Width - 18) / 2;
        using (var path = new GraphicsPath())
        {
            path.AddString(PetName, NameFont.FontFamily, (int)FontStyle.Bold, 15, new PointF(tx, headY + 4), StringFormat.GenericDefault);
            using (var p = new Pen(Color.FromArgb(230, 30, 30, 40), 3.5f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
            using (var b = new SolidBrush(nameColor)) g.FillPath(b, path);
        }
        float hx = tx + size.Width + 2, hy = headY + 8;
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
        int count = (ticks / 10) % 3;
        for (int z = 0; z <= count; z++)
        {
            using (var font = new Font("Segoe UI", 8 + z * 2, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(230, 245, 245, 255)))
            {
                float zx = facingLeft ? 20 - z * 8 : WinW - 40 + z * 8;
                g.DrawString("z", font, b, zx, headY + Top_ + 18 - z * 12);
            }
        }
    }

    // per-pixel transparent window
    void Present(Bitmap bmp)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero), memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memDc, hBitmap);
        var position = new Point((int)x, (int)y);
        var size = new Size(WinW, WinH);
        var source = new Point(0, 0);
        var blend = new Blend { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
        UpdateLayeredWindow(Handle, screenDc, ref position, ref size, memDc, ref source, 0, ref blend, 2);
        SelectObject(memDc, old);
        DeleteObject(hBitmap);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }
}
