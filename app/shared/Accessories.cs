using System;

// small pixel-art pictures drawn in code, so both front-ends only need to scale them
class Pixmap
{
    public readonly int Width, Height;
    public readonly int[] Pixels; // straight ARGB

    public Pixmap(string[] rows)
    {
        Height = rows.Length;
        Width = rows[0].Length;
        Pixels = new int[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            if (rows[y].Length != Width) throw new ArgumentException("row " + y + " has another width");
            for (int x = 0; x < Width; x++) Pixels[y * Width + x] = Color(rows[y][x]);
        }
    }

    static int Color(char c)
    {
        switch (c)
        {
            case '.': return 0;
            case 'k': return unchecked((int)0xFF1E1E1E); // outline
            case 'K': return unchecked((int)0xFF4A4A4A);
            case 'r': return unchecked((int)0xFFD32F2F);
            case 'R': return unchecked((int)0xFF9E1F1F);
            case 'y': return unchecked((int)0xFFFFD54F);
            case 'Y': return unchecked((int)0xFFC79A1E);
            case 'b': return unchecked((int)0xFF3F6FD6);
            case 'w': return unchecked((int)0xFFFFFFFF);
            case 's': return unchecked((int)0xFFE0B76A);
            case 'S': return unchecked((int)0xFFB8863B);
            case 'e': return unchecked((int)0xFFF5EBDD);
            case 'E': return unchecked((int)0xFFD8C7A8);
            case 'c': return unchecked((int)0xFF7EC8F2); // water
            case 'C': return unchecked((int)0xFF4A9AD6);
            case 'n': return unchecked((int)0xFF8B5A2B); // kibble
        }
        throw new ArgumentException("unknown color " + c);
    }
}

class Hat
{
    public readonly string Id, Pt, En;
    public readonly Pixmap Art;

    public Hat(string id, string pt, string en, string[] rows)
    {
        Id = id;
        Pt = pt;
        En = en;
        Art = new Pixmap(rows);
    }

    public string Name { get { return Lang.T(Pt, En); } }
}

static class Accessories
{
    public static readonly Hat[] Hats =
    {
        new Hat("party", "Chapéu de festa", "Party hat", new[] {
            ".....yy.....",
            "....kyyk....",
            "....krrk....",
            "...krrrrk...",
            "...kwwwwk...",
            "..krrrrrrk..",
            "..kwwwwwwk..",
            ".krrrrrrrrk.",
            ".kwwwwwwwwk.",
            "krrrrrrrrrrk",
            "kkkkkkkkkkkk" }),
        new Hat("tophat", "Cartola", "Top hat", new[] {
            "...kkkkkkkk...",
            "...kKKKKKKk...",
            "...kKKKKKKk...",
            "...kKKKKKKk...",
            "...krrrrrrk...",
            "...krrrrrrk...",
            "...kKKKKKKk...",
            ".kkkkkkkkkkkk.",
            "kKKKKKKKKKKKKk",
            ".kkkkkkkkkkkk." }),
        new Hat("crown", "Coroa", "Crown", new[] {
            "k....k..k....k",
            "kyk..kyyk..kyk",
            "kyyk.kyyk.kyyk",
            "kyyykkyykkyyyk",
            "kyyyyyyyyyyyyk",
            "kyyryyyyyyryyk",
            "kyyyyyyyyyyyyk",
            "kkkkkkkkkkkkkk" }),
        new Hat("santa", "Gorro de Papai Noel", "Santa hat", new[] {
            "..........kwwk",
            "........kkrrwk",
            ".......krrrrk.",
            "......krrrrrk.",
            ".....krrrrrrk.",
            "....krrrrrrrk.",
            "...krrrrrrrrk.",
            "..kkkkkkkkkkkk",
            ".kwwwwwwwwwwwk",
            ".kwwwwwwwwwwwk",
            "..kkkkkkkkkkkk" }),
        new Hat("straw", "Chapéu de palha", "Straw hat", new[] {
            ".....kkkkkk.....",
            "....kssssssk....",
            "....kssssssk....",
            "....krrrrrrk....",
            "...kSSSSSSSSk...",
            ".kkssssssssssskk",
            "kssssssssssssssk",
            ".kkkkkkkkkkkkkk." }),
    };

    // null for "" and for unknown ids
    public static Hat Find(string id)
    {
        foreach (var h in Hats)
            if (h.Id == id) return h;
        return null;
    }

    // every hat pixel is drawn k x k screen pixels, so a hat is a bit over a third of the dog's height wide
    public static int Scale(int dogHeight, Hat hat)
    {
        return Math.Max(1, (int)Math.Round(dogHeight * 0.36 / hat.Art.Width));
    }

    // the hat sinks a little into the head
    public static int Overlap(int scale)
    {
        return 2 * scale;
    }

    // Where a hat goes on a frame that faces right: the highest point of the front 45% of the drawing.
    // x: column of the middle of the head; top: row where the head starts.
    public static void Anchor(int[] pixels, int width, int height, out int x, out int top)
    {
        int minX = width, maxX = -1;
        for (int i = 0; i < pixels.Length; i++)
        {
            if ((pixels[i] >> 24 & 255) <= 128) continue;
            int col = i % width;
            if (col < minX) minX = col;
            if (col > maxX) maxX = col;
        }
        x = width / 2;
        top = 0;
        if (maxX < 0) return;
        int front = minX + (int)((maxX - minX) * 0.55);
        int first = -1;
        long sum = 0, count = 0;
        for (int row = 0; row < height; row++)
        {
            for (int col = front; col <= maxX; col++)
            {
                if ((pixels[row * width + col] >> 24 & 255) <= 128) continue;
                if (first < 0) first = row;
                if (row - first < 6)
                {
                    sum += col;
                    count++;
                }
            }
            if (first >= 0 && row - first >= 6) break;
        }
        if (first < 0) return;
        top = first;
        x = (int)(sum / count);
    }
}
