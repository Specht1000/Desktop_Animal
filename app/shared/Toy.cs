using System;
using System.Collections.Generic;

enum ToyKind { Treat, Ball }

// a treat or a ball falling on the desktop; the dogs run to it. Positions are screen units, X/Y is the center.
class Toy
{
    public static readonly Pixmap BallArt = new Pixmap(new[] {
        "..kkkk..",
        ".krrrrk.",
        "krwwrrrk",
        "krwrrrrk",
        "krrrrrrk",
        "krrrrrRk",
        ".kRRRRk.",
        "..kkkk.." });

    public static readonly Pixmap TreatArt = new Pixmap(new[] {
        ".kk........kk.",
        "kEEkkkkkkkkEEk",
        "kEeeeeeeeeeeEk",
        "kEeeeeeeeeeeEk",
        "kEEkkkkkkkkEEk",
        ".kk........kk." });

    public const int Pixel = 3; // screen pixels per art pixel
    const int LifeTicks = 25 * 40; // a toy nobody takes goes away after a while

    public static readonly List<Toy> All = new List<Toy>();
    static readonly Random Rng = new Random();

    public readonly ToyKind Kind;
    public float X, Y, VX, VY;
    public bool Alive = true;
    int age;

    public Toy(ToyKind kind, float x, float y, float vx)
    {
        Kind = kind;
        X = x;
        Y = y;
        VX = vx;
    }

    public Pixmap Art { get { return Kind == ToyKind.Ball ? BallArt : TreatArt; } }

    // half of the height, in screen units
    public int Radius { get { return Art.Height * Pixel / 2; } }

    // a new toy falling from the top of the work area at a random place
    public static Toy Drop(ToyKind kind, int areaLeft, int areaRight, int areaTop)
    {
        float x = areaLeft + 80 + (float)Rng.NextDouble() * Math.Max(1, areaRight - areaLeft - 160);
        float vx = kind == ToyKind.Ball ? (float)(Rng.NextDouble() * 12 - 6) : 0;
        var toy = new Toy(kind, x, areaTop, vx);
        All.Add(toy);
        return toy;
    }

    // the nearest toy a dog standing on floorY can get to; a toy on a screen far above or below is out of reach
    // shortcut: "far" is a fixed band (500 above to 300 below the floor), enough for normal screen layouts.
    public static Toy Nearest(float x, float floorY)
    {
        Toy best = null;
        foreach (var t in All)
            if (t.Alive && t.Y > floorY - 500 && t.Y < floorY + 300 && (best == null || Math.Abs(t.X - x) < Math.Abs(best.X - x))) best = t;
        return best;
    }

    public void Tick(int areaLeft, int areaRight, int floorY)
    {
        if (++age > LifeTicks) Alive = false;
        VY += 1.2f;
        X += VX;
        Y += VY;
        if (Y >= floorY - Radius)
        {
            Y = floorY - Radius;
            if (Kind == ToyKind.Ball && Math.Abs(VY) > 3) VY = -VY * 0.55f;
            else VY = 0;
            VX = Kind == ToyKind.Ball ? VX * 0.97f : 0; // a treat does not roll
        }
        if (X < areaLeft + Radius) { X = areaLeft + Radius; VX = -VX; }
        if (X > areaRight - Radius) { X = areaRight - Radius; VX = -VX; }
    }

    public static void RemoveDead()
    {
        All.RemoveAll(t => !t.Alive);
    }
}
