using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

// one frame as straight (not premultiplied) ARGB pixels
class Frame
{
    public int Width, Height;
    public int[] Pixels;

    // first and last row with something drawn
    public (int top, int bottom) OpaqueRows()
    {
        int top = 0, bottom = Height - 1;
        while (top < Height - 1 && Empty(top)) top++;
        while (bottom > 0 && Empty(bottom)) bottom--;
        return (top, bottom);
    }

    bool Empty(int row)
    {
        for (int col = 0; col < Width; col++)
            if ((Pixels[row * Width + col] >> 24 & 255) > 128) return false;
        return true;
    }

    public Bitmap ToBitmap()
    {
        var handle = GCHandle.Alloc(Pixels, GCHandleType.Pinned);
        try
        {
            return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Unpremul, handle.AddrOfPinnedObject(),
                new PixelSize(Width, Height), new Vector(96, 96), Width * 4);
        }
        finally { handle.Free(); }
    }
}

// sprites embedded in the program; resource names are <breed>/<animation>_<frame>.png
static class Sprites
{
    static readonly Assembly Assembly = typeof(Sprites).Assembly;

    // "<breed>_<animation>_<frame>.png" -> resource name (the folder separator depends on the build OS)
    static readonly Dictionary<string, string> Resources = Assembly.GetManifestResourceNames()
        .Where(n => n.EndsWith(".png"))
        .ToDictionary(n => n.Replace('\\', '_').Replace('/', '_'), n => n);

    public static List<string> Breeds()
    {
        const string suffix = "_idle_0.png";
        return Resources.Keys.Where(n => n.EndsWith(suffix)).Select(n => n.Substring(0, n.Length - suffix.Length))
            .OrderBy(n => n, StringComparer.Ordinal).ToList();
    }

    public static Frame[] Load(string breedId, string anim, string coatId)
    {
        var breed = Breed.Get(breedId);
        var coat = breed.Find(coatId);
        var list = new List<Frame>();
        string resource;
        while (Resources.TryGetValue(breedId + "_" + anim + "_" + list.Count + ".png", out resource))
        {
            var frame = Decode(resource);
            if (coat != breed.Coats[0])
                for (int i = 0; i < frame.Pixels.Length; i++) frame.Pixels[i] = Recolor.Tint(frame.Pixels[i], breed, coat);
            list.Add(frame);
        }
        return list.ToArray();
    }

    static Frame Decode(string resource)
    {
        using var stream = Assembly.GetManifestResourceStream(resource);
        using var data = SKData.Create(stream);
        using var codec = SKCodec.Create(data);
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        using var bitmap = SKBitmap.Decode(codec, info);
        var frame = new Frame { Width = info.Width, Height = info.Height, Pixels = new int[info.Width * info.Height] };
        Marshal.Copy(bitmap.GetPixels(), frame.Pixels, 0, frame.Pixels.Length);
        return frame;
    }
}
