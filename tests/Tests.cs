using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

// never write to the user's real data folder: nothing here calls Lang.Choose or App.Save
public class SpriteTests
{
    [Fact]
    public void NineteenBreeds() => Assert.Equal(19, Sprites.Breeds().Count);

    [Fact]
    public void EveryBreedHasEveryAnimation()
    {
        foreach (var breed in Sprites.Breeds())
            foreach (var anim in Brain.Animations)
            {
                var frames = Sprites.Load(breed, anim, "");
                Assert.True(frames.Length >= (anim == "sleep" ? 2 : 1), breed + " " + anim);
                Assert.All(frames, f => Assert.Equal((frames[0].Width, frames[0].Height), (f.Width, f.Height)));
            }
    }

    [Fact]
    public void EveryBreedHasItsOwnDefinition() =>
        Assert.All(Sprites.Breeds(), id => Assert.NotEqual("default", Breed.Get(id).Coats[0].Id));

    [Fact]
    public void SizesFollowRealLife()
    {
        Assert.True(Breed.Get("chihuahua").Height < Breed.Get("pug").Height);
        Assert.True(Breed.Get("pug").Height < Breed.Get("golden").Height);
        Assert.True(Breed.Get("golden").Height < Breed.Get("germanshepherd").Height);
    }

    static (int r, int g, int b) Average(Frame f)
    {
        long r = 0, g = 0, b = 0, n = 0;
        for (int y = 0; y < f.Height; y += 3)
            for (int x = 0; x < f.Width; x += 3)
            {
                int p = f.Pixels[y * f.Width + x];
                if ((p >> 24 & 255) <= 200) continue;
                r += p >> 16 & 255;
                g += p >> 8 & 255;
                b += p & 255;
                n++;
            }
        return ((int)(r / n), (int)(g / n), (int)(b / n));
    }

    // colors.txt was taken from the Windows app: both must paint the same coats
    [Fact]
    public void CoatsLookLikeTheReference()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "colors.txt"));
        Assert.Equal(Sprites.Breeds().Sum(id => Breed.Get(id).Coats.Length), lines.Length);
        foreach (var line in lines)
        {
            var p = line.Split('|');
            var (r, g, b) = Average(Sprites.Load(p[0], "idle", p[1])[0]);
            Assert.True(Math.Abs(r - int.Parse(p[2])) <= 2 && Math.Abs(g - int.Parse(p[3])) <= 2 && Math.Abs(b - int.Parse(p[4])) <= 2,
                line + " got " + r + "," + g + "," + b);
        }
    }

    [Theory]
    [InlineData(0x00C88040)] // transparent
    [InlineData(unchecked((int)0xFF2060E0))] // blue bow
    [InlineData(unchecked((int)0xFF101010))] // outline
    public void RecolorLeavesOtherPixelsAlone(int pixel)
    {
        var breed = Breed.Get("shihtzu");
        Assert.All(breed.Coats.Skip(1), coat => Assert.Equal(pixel, Recolor.Tint(pixel, breed, coat)));
    }
}

public class PetFileTests
{
    static readonly string[] Known = { "shihtzu", "pug" };

    [Fact]
    public void FirstRunHasOnlySimbaAndLuke()
    {
        var pets = PetFile.Parse(PetFile.Defaults, Sprites.Breeds());
        Assert.Equal(new[] { "Simba|shihtzu|gold_white", "Luke|pug|fawn" }, pets.Select(p => PetFile.Line(p[0], p[1], p[2])));
    }

    [Fact]
    public void SkipsUnknownAndBrokenLines()
    {
        var pets = PetFile.Parse(new[] { "A|dragon|red", "broken", "", "B|pug|black" }, Known);
        Assert.Equal("B", Assert.Single(pets)[0]);
    }

    [Theory]
    [InlineData("black", "black")]
    [InlineData("Preto", "black")] // older saves stored the Portuguese name
    [InlineData("nothing", "fawn")]
    public void FindsCoats(string saved, string id) =>
        Assert.Equal(id, PetFile.Parse(new[] { "B|pug|" + saved }, Known)[0][2]);

    [Fact]
    public void NamesCannotBreakTheFile() => Assert.Equal("ab", PetFile.CleanName(" a|b "));

    [Fact]
    public void DataFolderCanBeMoved()
    {
        Environment.SetEnvironmentVariable("DESKTOPANIMAL_DATA", "somewhere");
        try { Assert.Equal(Path.Combine("somewhere", "pets.txt"), PetFile.FilePath); }
        finally { Environment.SetEnvironmentVariable("DESKTOPANIMAL_DATA", null); }
    }
}

public class BrainTests
{
    const int Left = 0, Right = 1000, Bottom = 800;

    static Brain Make(int seed = 1)
    {
        var b = new Brain(100, 100, 0, 99, 100, anim => 4, new Random(seed));
        b.X = 400;
        b.Y = Bottom - b.WinH;
        b.SetState(State.Idle, Brain.Forever);
        return b;
    }

    static void Tick(Brain b, int cx = -5000, int cy = -5000) => b.Tick(cx, cy, Left, Right, Bottom);

    static int CenterX(Brain b) => (int)b.X + b.WinW / 2;
    static int CenterY(Brain b) => (int)b.Y + b.WinH - b.DogH / 2;

    [Fact]
    public void SizeComesFromTheBreedHeight()
    {
        var b = new Brain(200, 120, 20, 119, 50, anim => 1, new Random(1));
        Assert.Equal((100, 60, 10), (b.SpriteW, b.SpriteH, b.HeadY));
        Assert.Equal((172, 94), (b.WinW, b.WinH));
    }

    [Fact]
    public void ClickShowsNameAndLove()
    {
        var b = Make();
        b.Press(10, 10, 5, 5);
        b.Release();
        Assert.Equal(State.Love, b.State);
        Assert.True(b.NameTicks > 0);
    }

    [Fact]
    public void DragFallLandAndGetUp()
    {
        var b = Make();
        b.Press(450, 700, 50, 50);
        b.Move(460, 100);
        Assert.Equal(State.Drag, b.State);
        Tick(b, 460, 100);
        Assert.Equal((410f, 50f), (b.X, b.Y));
        b.Release();
        Assert.Equal(State.Fall, b.State);
        for (int i = 0; i < 100 && b.State == State.Fall; i++) Tick(b);
        Assert.Equal(State.Land, b.State);
        Assert.Equal(Bottom - b.WinH, b.Y);
        for (int i = 0; i < 20; i++) Tick(b);
        Assert.Equal(State.Idle, b.State);
    }

    [Fact]
    public void RunsAfterAMovingCursorAndStops()
    {
        var b = Make();
        Tick(b, CenterX(b) + 120, CenterY(b));
        Assert.Equal(State.Run, b.State);
        Assert.False(b.FacingLeft);
        int x = CenterX(b) + 100, y = CenterY(b);
        Tick(b, x, y);
        Tick(b, x, y); // still cursor
        Assert.Equal(State.Idle, b.State);
    }

    [Fact]
    public void MouseWakesASleepingDog()
    {
        var b = Make();
        b.SetState(State.Sleep, Brain.Forever);
        Tick(b, CenterX(b), CenterY(b));
        Assert.Equal(State.Stretch, b.State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TurnsAroundAtTheScreenEdge(bool left)
    {
        var b = Make();
        b.SetState(State.Walk, Brain.Forever);
        b.FacingLeft = left;
        b.X = left ? Left + 1 : Right - b.WinW - 1;
        Tick(b);
        Assert.Equal(!left, b.FacingLeft);
        Assert.InRange(b.X, Left, Right - b.WinW);
    }

    // a long random life: never a missing frame, never off the screen
    [Fact]
    public void LivesForHoursWithoutBreaking()
    {
        var seen = new HashSet<State>();
        var b = Make(7);
        var mouse = new Random(3);
        for (int i = 0; i < 200000; i++)
        {
            if (i % 997 == 0) { b.Press(1, 1, 1, 1); b.Move(mouse.Next(Right), mouse.Next(Bottom)); }
            if (i % 997 == 20) b.Release();
            Tick(b, mouse.Next(100) == 0 ? mouse.Next(Right) : -5000, -5000);
            seen.Add(b.State);
            Assert.InRange(b.FrameIndex, 0, 3);
            // a drop beyond the edge is only fixed on landing
            if (b.State != State.Drag && b.State != State.Fall && b.Ticks > 0) Assert.InRange(b.X, Left, Right - b.WinW);
        }
        Assert.Contains(State.Sleep, seen);
        Assert.Contains(State.Jump, seen);
        Assert.Contains(State.Land, seen);
    }
}
