using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

// sprites embedded in the exe: <breed>_<animation>_<frame>.png
static class Sprites
{
    public static List<string> Breeds()
    {
        const string suffix = "_idle_0.png";
        var l = new List<string>();
        foreach (var n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            if (n.EndsWith(suffix)) l.Add(n.Substring(0, n.Length - suffix.Length));
        l.Sort();
        return l;
    }

    public static Bitmap[] Load(string breedId, string anim, string coatId)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var breed = Breed.Get(breedId);
        var coat = breed.Find(coatId);
        var l = new List<Bitmap>();
        for (int i = 0; ; i++)
        {
            using (var s = assembly.GetManifestResourceStream(breedId + "_" + anim + "_" + i + ".png"))
            {
                if (s == null) break;
                using (var source = new Bitmap(s))
                {
                    var b = new Bitmap(source); // 32bpp copy, independent from the stream
                    if (coat != breed.Coats[0]) Repaint(b, breed, coat);
                    l.Add(b);
                }
            }
        }
        return l.ToArray();
    }

    public static Bitmap FromPixmap(Pixmap pixmap)
    {
        var b = new Bitmap(pixmap.Width, pixmap.Height, PixelFormat.Format32bppArgb);
        var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(pixmap.Pixels, 0, data.Scan0, pixmap.Pixels.Length);
        b.UnlockBits(data);
        return b;
    }

    // { column of the middle of the head, first row of the head } of a frame
    public static Point Head(Bitmap b)
    {
        var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        Marshal.Copy(data.Scan0, px, 0, px.Length);
        b.UnlockBits(data);
        int x, top;
        Accessories.Anchor(px, b.Width, b.Height, out x, out top);
        return new Point(x, top);
    }

    static void Repaint(Bitmap b, Breed breed, Coat coat)
    {
        var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        Marshal.Copy(data.Scan0, px, 0, px.Length);
        for (int i = 0; i < px.Length; i++) px[i] = Recolor.Tint(px[i], breed, coat);
        Marshal.Copy(px, 0, data.Scan0, px.Length);
        b.UnlockBits(data);
    }
}
