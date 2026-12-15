// Cuts the sheets in tools/sheets (8 columns x 6 rows) into the frames in res/. Run from the project root:
//   csc /out:tools\Slicer.exe tools\Slicer.cs && tools\Slicer.exe
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

static class Slicer
{
    const int Cols = 8, Rows = 6;

    class Part
    {
        public List<int> Pixels = new List<int>();
        public int X0 = int.MaxValue, Y0 = int.MaxValue, X1, Y1;
    }

    static void Main()
    {
        // frames written as row * 10 + column. Rows: 0 standing, 1 walking, 2 sitting, 3 running, 4 sleeping, 5 extras
        var shared = new Dictionary<string, int[]>
        {
            { "idle", new[] { 0, 1, 3, 4, 5, 6, 7 } },
            { "walk", new[] { 10, 11, 12, 13, 14, 15, 16, 17 } },
            { "run", new[] { 30, 31, 32, 33, 34, 35, 36, 37 } },
            { "sit", new[] { 20, 21, 22, 23, 24, 25, 26, 27 } },
            { "sleep", new[] { 40, 41, 42, 43, 44, 45, 46, 47 } },
            { "jump", new[] { 30, 32, 33, 34, 35, 0 } },
            { "fall", new[] { 33, 34 } },
            { "land", new[] { 37, 0 } },
            { "drag", new[] { 31, 32 } },
        };
        // the dachshund and husky sheets have a standing wink (frame 2)
        Slice("golden", shared, new[] { 0, 0, 0 }, new[] { 51, 52, 53, 52, 51, 52, 53, 52, 53 }, new[] { 55, 56, 57, 55 });
        Slice("corgi", shared, new[] { 0, 0, 0 }, new[] { 51, 52, 51, 52, 51, 52, 51, 52 }, new[] { 53, 54, 55, 56, 57 });
        Slice("husky", shared, new[] { 0, 2, 0 }, new[] { 51, 52, 51, 52, 51, 52, 51, 52 }, new[] { 53, 54, 55, 56, 57 });
        Slice("frenchbulldog", shared, new[] { 0, 0, 0 }, new[] { 51, 52, 51, 52, 51, 52, 51, 52 }, new[] { 53, 54, 55, 56, 57 });
        Slice("dachshund", shared, new[] { 0, 2, 0 }, new[] { 51, 52, 51, 52, 51, 52, 51, 52 }, new[] { 54, 55, 56, 57 });

        // this sheet has one pose per column (0-1 stride, 2-3 lying, 4 hop, 6-7 standing) and no sitting or wink
        var yorkshire = new Dictionary<string, int[]>
        {
            { "idle", new[] { 6, 6, 16, 16 } },
            { "walk", new[] { 0, 10, 20, 30, 40, 50 } },
            { "run", new[] { 1, 4, 11, 14, 31, 41 } },
            { "sit", new[] { 7 } },
            { "sleep", new[] { 2, 12, 22, 32, 3, 13 } },
            { "jump", new[] { 4, 44, 54, 44, 6 } },
            { "fall", new[] { 44, 54 } },
            { "land", new[] { 2, 6 } },
            { "drag", new[] { 44, 54 } },
        };
        Slice("yorkshire", yorkshire, new[] { 6, 6, 6 }, new[] { 44, 6, 54, 6, 44, 6, 54, 6 }, new[] { 2, 3, 13, 6 }, 1.2f); // bigger frame = smaller dog on screen
    }

    static void Slice(string breed, Dictionary<string, int[]> shared, int[] blink, int[] love, int[] stretch, float room = 1)
    {
        foreach (var old in Directory.GetFiles("res", breed + "_*.png")) File.Delete(old);
        int w, h;
        var px = Read("tools/sheets/" + breed + ".png", out w, out h);
        var cells = Split(px, w, h);
        var anims = new Dictionary<string, int[]>(shared) { { "blink", blink }, { "love", love }, { "stretch", stretch } };

        // smallest frame (same ratio as the 132x104 on screen) that holds every drawing, so the dog shows as large as possible
        int frameW = 0;
        foreach (var codes in anims.Values)
            foreach (int c in codes)
            {
                var body = Largest(cells[c / 10, c % 10]);
                foreach (var p in cells[c / 10, c % 10])
                {
                    int center = (body.X0 + body.X1) / 2;
                    int half = Math.Max(center - p.X0, p.X1 - center);
                    int height = body.Y1 - p.Y0 + 4;
                    frameW = Math.Max(frameW, Math.Max(2 * half + 4, (height * 132 + 103) / 104));
                }
            }
        frameW = (int)(frameW * room);
        int frameH = frameW * 104 / 132;

        foreach (var a in anims)
        {
            int saved = 0;
            foreach (int c in a.Value)
            {
                var cell = cells[c / 10, c % 10];
                // the sheet cuts off a drawing that reaches its right edge: skip that frame
                if (cell.Exists(p => p.X1 == w - 1)) continue;
                // sleeping: only the dog, without the drawn "zzz" (the app draws its own)
                var size = new Size(frameW, frameH);
                Save(px, w, cell, c / 10 == 4, size, "res/" + breed + "_" + a.Key + "_" + saved++ + ".png");
            }
        }
    }

    static int[] Read(string path, out int w, out int h)
    {
        using (var b = new Bitmap(path))
        {
            w = b.Width;
            h = b.Height;
            var data = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[w * h];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            b.UnlockBits(data);
            // removes the nearly transparent halo around the drawings
            for (int i = 0; i < px.Length; i++)
                if ((uint)px[i] >> 24 < 128) px[i] = 0;
            return px;
        }
    }

    // groups touching pixels and gives each group to the cell that holds its center
    static List<Part>[,] Split(int[] px, int w, int h)
    {
        var cells = new List<Part>[Rows, Cols];
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++) cells[r, c] = new List<Part>();
        var seen = new bool[px.Length];
        var stack = new Stack<int>();
        for (int start = 0; start < px.Length; start++)
        {
            if (px[start] == 0 || seen[start]) continue;
            var part = new Part();
            seen[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop(), x = i % w, y = i / w;
                part.Pixels.Add(i);
                part.X0 = Math.Min(part.X0, x);
                part.X1 = Math.Max(part.X1, x);
                part.Y0 = Math.Min(part.Y0, y);
                part.Y1 = Math.Max(part.Y1, y);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy, n = ny * w + nx;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[n] || px[n] == 0) continue;
                        seen[n] = true;
                        stack.Push(n);
                    }
            }
            if (part.Pixels.Count < 12) continue; // specks
            int col = (part.X0 + part.X1) / 2 * Cols / w, row = (part.Y0 + part.Y1) / 2 * Rows / h;
            cells[row, col].Add(part);
        }
        return cells;
    }

    static Part Largest(List<Part> parts)
    {
        var body = parts[0];
        foreach (var p in parts)
            if (p.Pixels.Count > body.Pixels.Count) body = p;
        return body;
    }

    static void Save(int[] px, int w, List<Part> parts, bool largestOnly, Size frame, string path)
    {
        var body = Largest(parts);
        var used = largestOnly ? new List<Part> { body } : parts;

        // centers on the body and puts the paws on the floor
        int ox = frame.Width / 2 - (body.X0 + body.X1) / 2, oy = frame.Height - 3 - body.Y1;
        var output = new int[frame.Width * frame.Height];
        foreach (var p in used)
            foreach (var i in p.Pixels)
            {
                int x = i % w + ox, y = i / w + oy;
                if (x >= 0 && y >= 0 && x < frame.Width && y < frame.Height) output[y * frame.Width + x] = px[i];
            }
        using (var b = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppArgb))
        {
            var data = b.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(output, 0, data.Scan0, output.Length);
            b.UnlockBits(data);
            b.Save(path, ImageFormat.Png);
        }
    }
}
