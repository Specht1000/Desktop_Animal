using System;
using System.Drawing;

// repaints one pixel; shared by the Windows and the Mac/Linux apps
static class Recolor
{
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
    public static int Tint(int argb, Breed breed, Coat coat)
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

    public static Color FromHsl(float h, float s, float l)
    {
        h = (h % 360 + 360) % 360;
        float c = (1 - Math.Abs(2 * l - 1)) * s;
        float x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        float m = l - c / 2, r, g, b;
        switch ((int)(h / 60))
        {
            case 0: r = c; g = x; b = 0; break;
            case 1: r = x; g = c; b = 0; break;
            case 2: r = 0; g = c; b = x; break;
            case 3: r = 0; g = x; b = c; break;
            case 4: r = x; g = 0; b = c; break;
            default: r = c; g = 0; b = x; break;
        }
        return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }
}
