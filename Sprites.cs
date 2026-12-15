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
                    if (coat != breed.Coats[0]) Recolor(b, breed, coat);
                    l.Add(b);
                }
            }
        }
        return l.ToArray();
    }

    static void Recolor(Bitmap b, Breed breed, Coat coat)
    {
        var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        Marshal.Copy(data.Scan0, px, 0, px.Length);
        for (int i = 0; i < px.Length; i++) px[i] = Tint(px[i], breed, coat);
        Marshal.Copy(px, 0, data.Scan0, px.Length);
        b.UnlockBits(data);
    }

    // 0 below "from", 1 above "to", linear in between
    static float Ramp(float v, float from, float to)
    {
        return Math.Max(0, Math.Min(1, (v - from) / (to - from)));
    }

    static float Mix(float a, float b, float t) { return a + (b - a) * t; }

    // moves the average lightness "from" to "to" while keeping the shading
    static float Lightness(float v, float from, float to)
    {
        if (to < from || v < from) return Math.Min(1, v * to / from);
        return to + (v - from) * (1 - to) / (1 - from);
    }

    // only changes fur tones (orange/beige/brown, or grey for GrayFur breeds); collar, bandana, tongue and eyes stay.
    // Transitions are gradual so the drawing does not get blotchy.
    static int Tint(int argb, Breed breed, Coat coat)
    {
        var c = Color.FromArgb(argb);
        if (c.A == 0) return argb;
        float h = c.GetHue(), s = c.GetSaturation(), v = c.GetBrightness();
        if (coat.Saddle != 1 && s < 0.22f && v < 0.65f)
            return Color.FromArgb(c.A, (int)(c.R * coat.Saddle), (int)(c.G * coat.Saddle), (int)(c.B * coat.Saddle)).ToArgb();

        float tone = breed.GrayFur ? 1 - Ramp(s, 0.22f, 0.38f) : Ramp(h, 7, 14) * (1 - Ramp(h, 48, 56)) * Ramp(s, 0.08f, 0.2f);
        float weight = tone * Ramp(v, 0.07f, 0.14f);
        if (weight <= 0) return argb;
        if (breed.GrayFur) h = 30; // the hue of a grey pixel is noise

        float white = Ramp(v, breed.White - 0.06f, breed.White + 0.06f);
        float dark = breed.Dark > 0 ? 1 - Ramp(v, breed.Dark - 0.05f, breed.Dark + 0.05f) : 0;

        float nh = h, ns = s, nv = v;
        if (coat.L >= 0)
        {
            nh = coat.H;
            ns = coat.S;
            nv = Lightness(v, breed.Fur, coat.L);
        }
        if (coat.DarkL >= 0)
        {
            nh = Mix(nh, coat.DarkH, dark);
            ns = Mix(ns, coat.DarkS, dark);
            nv = Mix(nv, Lightness(v, breed.Dark * 0.7f, coat.DarkL), dark);
        }
        if (white > 0)
        {
            float ws = s, wv = v;
            if (coat.WhiteL >= 0)
            {
                ws = coat.WhiteS;
                wv = Lightness(v, 0.90f, coat.WhiteL);
            }
            nh = Mix(nh, h, white);
            ns = Mix(ns, ws, white);
            nv = Mix(nv, wv, white);
        }

        var n = FromHsl(nh, ns, nv);
        return Color.FromArgb(c.A,
            (int)Mix(c.R, n.R, weight),
            (int)Mix(c.G, n.G, weight),
            (int)Mix(c.B, n.B, weight)).ToArgb();
    }

    // only valid for 0 <= h < 120, which covers every fur color
    static Color FromHsl(float h, float s, float l)
    {
        float c = (1 - Math.Abs(2 * l - 1)) * s;
        float x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        float m = l - c / 2;
        float r = h < 60 ? c : x, g = h < 60 ? x : c;
        return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)(m * 255));
    }
}
