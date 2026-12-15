using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// the window of a treat or a ball; clicks go through it
class ToyForm : Form
{
    public static List<ToyForm> All = new List<ToyForm>();

    readonly Toy toy;
    Bitmap art;
    Pixmap shown; // what art was made from: a bowl changes as it empties
    readonly int width, height;

    ToyForm(Toy toy)
    {
        this.toy = toy;
        shown = toy.Art;
        art = Sprites.FromPixmap(shown);
        width = art.Width * Toy.Pixel;
        height = art.Height * Toy.Pixel;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        Size = new Size(width, height);
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-1000, -1000);
        All.Add(this);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var c = base.CreateParams;
            c.ExStyle |= Layered.ExStyle | 0x20; // transparent to the mouse
            return c;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    public static void Drop(ToyKind kind)
    {
        if ((kind == ToyKind.FoodBowl || kind == ToyKind.WaterBowl) && Toy.Refill(kind)) return; // already there: just filled
        var area = Screen.PrimaryScreen.WorkingArea;
        new ToyForm(Toy.Drop(kind, area.Left, area.Right, area.Top)).Show();
    }

    public void Tick()
    {
        int left, right, bottom;
        Desk.Area(new Point((int)toy.X, (int)toy.Y), out left, out right, out bottom);
        if (toy.Alive) toy.Tick(left, right, bottom);
        if (!toy.Alive)
        {
            All.Remove(this);
            Toy.RemoveDead();
            Dispose();
            return;
        }
        if (toy.Art != shown)
        {
            art.Dispose();
            shown = toy.Art;
            art = Sprites.FromPixmap(shown);
        }
        using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(art, new Rectangle(0, 0, width, height), 0, 0, art.Width, art.Height, GraphicsUnit.Pixel);
            }
            Layered.Present(this, bmp, (int)toy.X - width / 2, (int)toy.Y - height / 2);
        }
    }
}
