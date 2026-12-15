using System;
using System.Collections.Generic;

enum ToyKind { Treat, Ball, FoodBowl, WaterBowl }

// a treat, a ball or a bowl falling on the desktop; the dogs run to it. Positions are screen units, X/Y is the center.
// A bowl stays where it landed and holds a few servings: a dog that is hungry or thirsty takes one at a time.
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

    // a bowl seen from the side with its contents: [food, water][how full: empty, low, half, full]
    static readonly Pixmap[][] BowlArts =
    {
        new[] {
            new Pixmap(new[] { "............", "............", "kKKKKKKKKKKk", ".krrrrrrrrk.", "..kRRRRRRk..", "...kkkkkk..." }),
            new Pixmap(new[] { "............", "............", "kKKnsnsnsKKk", ".krrrrrrrrk.", "..kRRRRRRk..", "...kkkkkk..." }),
            new Pixmap(new[] { "............", "............", "knsnsnsnsnsk", ".krrrrrrrrk.", "..kRRRRRRk..", "...kkkkkk..." }),
            new Pixmap(new[] { "....knsnk...", "..knsnsnsk..", "knsnsnsnsnsk", ".krrrrrrrrk.", "..kRRRRRRk..", "...kkkkkk..." }) },
        new[] {
            new Pixmap(new[] { "............", "............", "kKKKKKKKKKKk", ".kbbbbbbbbk.", "..kKKKKKKk..", "...kkkkkk..." }),
            new Pixmap(new[] { "............", "............", "kKKcccccKKKk", ".kbbbbbbbbk.", "..kKKKKKKk..", "...kkkkkk..." }),
            new Pixmap(new[] { "............", "............", "kcccccccccck", ".kbbbbbbbbk.", "..kKKKKKKk..", "...kkkkkk..." }),
            new Pixmap(new[] { "............", "..kcccccck..", "kcccccccccck", ".kbbbbbbbbk.", "..kKKKKKKk..", "...kkkkkk..." }) }
    };
    public const int BowlServings = 5;
    public const int Pixel = 3; // screen pixels per art pixel
    const int LifeTicks = 25 * 40; // a toy nobody takes goes away after a while

    public static readonly List<Toy> All = new List<Toy>();
    static readonly Random Rng = new Random();

    public readonly ToyKind Kind;
    public float X, Y, VX, VY;
    public bool Alive = true;
    public int Level; // servings left in a bowl
    int age;

    public Toy(ToyKind kind, float x, float y, float vx)
    {
        Kind = kind;
        Level = IsBowl ? BowlServings : 0;
        X = x;
        Y = y;
        VX = vx;
    }

    public bool IsBowl { get { return Kind == ToyKind.FoodBowl || Kind == ToyKind.WaterBowl; } }

    public Pixmap Art
    {
        get
        {
            if (Kind == ToyKind.Ball) return BallArt;
            if (Kind == ToyKind.Treat) return TreatArt;
            return BowlArts[Kind == ToyKind.FoodBowl ? 0 : 1][Level == 0 ? 0 : Level <= 1 ? 1 : Level <= 3 ? 2 : 3];
        }
    }

    // half of the height, in screen units
    public int Radius { get { return Art.Height * Pixel / 2; } }

    // a new toy falling from the top of the work area at a random place
    public static Toy Drop(ToyKind kind, int areaLeft, int areaRight, int areaTop)
    {
        float x = areaLeft + 80 + (float)Rng.NextDouble() * Math.Max(1, areaRight - areaLeft - 160);
        float vx = kind == ToyKind.Ball ? (float)(Rng.NextDouble() * 12 - 6) : 0; // treats and bowls just fall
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
            if (t.Alive && !t.IsBowl && t.Y > floorY - 500 && t.Y < floorY + 300 && (best == null || Math.Abs(t.X - x) < Math.Abs(best.X - x))) best = t;
        return best;
    }

    // the nearest bowl of that kind with something left that a dog between the walls can walk to (same band as Nearest)
    public static Toy NearestBowl(float x, float floorY, ToyKind kind, int areaLeft, int areaRight)
    {
        Toy best = null;
        foreach (var t in All)
            if (t.Alive && t.Kind == kind && t.Level > 0 && t.X >= areaLeft && t.X <= areaRight && t.Y > floorY - 500 && t.Y < floorY + 300
                && (best == null || Math.Abs(t.X - x) < Math.Abs(best.X - x))) best = t;
        return best;
    }

    // true if there was a bowl of that kind and it is full again
    public static bool Refill(ToyKind kind)
    {
        bool found = false;
        foreach (var t in All)
            if (t.Alive && t.Kind == kind) { t.Level = BowlServings; found = true; }
        return found;
    }

    public static void PutBowlsAway()
    {
        foreach (var t in All)
            if (t.IsBowl) t.Alive = false;
    }

    public void Tick(int areaLeft, int areaRight, int floorY)
    {
        if (!IsBowl && ++age > LifeTicks) Alive = false; // a bowl stays until it is put away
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
