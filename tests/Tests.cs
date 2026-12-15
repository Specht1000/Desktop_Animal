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

    internal static (int r, int g, int b) Average(Frame f)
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
    public void NoMoreThanTheLimitIsLoaded()
    {
        var lines = Enumerable.Repeat("Rex|pug|fawn", PetFile.MaxPets + 5);
        Assert.Equal(PetFile.MaxPets, PetFile.Parse(lines, Known).Count);
    }

    [Fact]
    public void SaveReplacesTheFileAndLeavesNoTemporaryOne()
    {
        var folder = Path.Combine(Path.GetTempPath(), "da-save-" + Guid.NewGuid());
        var file = Path.Combine(folder, "pets.txt");
        try
        {
            PetFile.Save(file, new[] { "A|pug|fawn" });
            PetFile.Save(file, new[] { "B|pug|fawn", "C|pug|fawn" });
            Assert.Equal(new[] { "B|pug|fawn", "C|pug|fawn" }, File.ReadAllLines(file));
            Assert.False(File.Exists(file + ".tmp"));
        }
        finally { Directory.Delete(folder, true); }
    }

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

[Collection("toys")]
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

public class ColorTests
{
    [Fact]
    public void HexBecomesACoat()
    {
        var coat = Coat.FromHex("#ff8800");
        Assert.Equal("#FF8800", coat.Id);
        Assert.InRange(coat.H, 31f, 33f);
        Assert.Equal(1f, coat.S, 2);
        Assert.Equal(0.5f, coat.L, 2);
    }

    [Theory]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    [InlineData("blue")]
    [InlineData("FF8800")]
    [InlineData("#1234567")]
    [InlineData("#-12345")]
    [InlineData("# 12345")]
    [InlineData("")]
    [InlineData(null)]
    public void BadHexIsRefused(string hex) => Assert.Null(Coat.FromHex(hex));

    [Fact]
    public void FindKeepsHexAndFallsBackOtherwise()
    {
        var pug = Breed.Get("pug");
        Assert.Equal("#336699", pug.Find("#336699").Id);
        Assert.Equal("#336699", pug.Find("#336699".ToLower()).Id);
        Assert.Equal("fawn", pug.Find("#xyz").Id);
    }

    [Fact]
    public void HslCoversTheWholeWheel()
    {
        for (int hue = 0; hue < 360; hue += 7)
        {
            var c = Recolor.FromHsl(hue, 0.8f, 0.5f);
            double d = Math.Abs(c.GetHue() - hue);
            Assert.True(Math.Min(d, 360 - d) < 1.5, hue + " came back as " + c.GetHue());
        }
    }

    [Fact]
    public void SwatchesAreSixtyValidColors()
    {
        var swatches = Coat.Swatches();
        Assert.Equal(60, swatches.Length);
        Assert.All(swatches, s => Assert.NotNull(Coat.FromHex(s)));
    }

    [Fact]
    public void BluePaintsFurBlueAndLeavesTheRest()
    {
        var pug = Breed.Get("pug");
        var blue = pug.Find("#3366CC");
        int fur = Recolor.Tint(unchecked((int)0xFFC8A070), pug, blue);
        Assert.True((fur & 255) > (fur >> 16 & 255) + 50, "fur is " + fur.ToString("X8"));
        foreach (int other in new[] { 0x00C88040, unchecked((int)0xFF101010), unchecked((int)0xFF2060E0) }) // transparent, outline, blue bow
            Assert.Equal(other, Recolor.Tint(other, pug, blue));
    }

    [Fact]
    public void EveryBreedAcceptsACustomColor()
    {
        foreach (var id in Sprites.Breeds())
        {
            var (r, g, b) = SpriteTests.Average(Sprites.Load(id, "idle", "#3366CC")[0]);
            var (r0, g0, b0) = SpriteTests.Average(Sprites.Load(id, "idle", "")[0]);
            Assert.NotEqual((r, g, b), (r0, g0, b0));
        }
    }
}

public class LanguageTests
{
    [Fact]
    public void EveryEntryHasAllLanguages() =>
        Assert.All(Lang.Table, e =>
        {
            Assert.Equal(Lang.Codes.Length - 2, e.Value.Length);
            Assert.All(e.Value, text => Assert.False(string.IsNullOrWhiteSpace(text), e.Key));
        });

    [Fact]
    public void BreedAndCoatNamesAreTranslated() =>
        Assert.All(Sprites.Breeds().Select(Breed.Get), b =>
        {
            Assert.True(Lang.Table.ContainsKey(b.En), b.En);
            Assert.All(b.Coats, c => Assert.True(Lang.Table.ContainsKey(c.En), c.En));
        });

    [Fact]
    public void HatNamesAreTranslated() =>
        Assert.All(Accessories.Hats, h => Assert.True(Lang.Table.ContainsKey(h.En), h.En));

    [Fact]
    public void TextFollowsTheLanguage()
    {
        var before = Lang.Code;
        try
        {
            Lang.Set("pt");
            Assert.Equal("Colocar", Lang.T("Colocar", "Put on desktop"));
            Lang.Set("en");
            Assert.Equal("Put on desktop", Lang.T("Colocar", "Put on desktop"));
            Lang.Set("es");
            Assert.Equal("Poner en el escritorio", Lang.T("Colocar", "Put on desktop"));
            Lang.Set("de");
            Assert.Equal("Beenden", Lang.T("Sair", "Quit"));
            Assert.Equal("not translated", Lang.T("não traduzido", "not translated"));
            Lang.Set("klingon");
            Assert.Equal("de", Lang.Code);
        }
        finally { Lang.Set(before); }
    }
}

public class AccessoryTests
{
    [Fact]
    public void FiveHatsWithDifferentIds()
    {
        Assert.Equal(5, Accessories.Hats.Select(h => h.Id).Distinct().Count());
        Assert.Null(Accessories.Find(""));
        Assert.Null(Accessories.Find("fedora"));
        Assert.Equal("crown", Accessories.Find("crown").Id);
    }

    [Fact]
    public void HatsAreAboutAThirdOfTheDog()
    {
        foreach (var hat in Accessories.Hats)
            foreach (int height in new[] { 62, 90, 126 })
                Assert.InRange(hat.Art.Width * Accessories.Scale(height, hat), height * 0.2, height * 0.5);
    }

    [Fact]
    public void AnchorFindsTheHead()
    {
        // a body on the left, a head higher up on the right
        var px = new int[40 * 30];
        for (int y = 10; y < 30; y++) for (int x = 5; x < 36; x++) px[y * 40 + x] = unchecked((int)0xFF808080);
        for (int y = 4; y < 12; y++) for (int x = 28; x < 36; x++) px[y * 40 + x] = unchecked((int)0xFF808080);
        Accessories.Anchor(px, 40, 30, out int ax, out int top);
        Assert.Equal(4, top);
        Assert.InRange(ax, 30, 32);
    }

    [Fact]
    public void AnchorOfAnEmptyFrameIsHarmless()
    {
        Accessories.Anchor(new int[100], 10, 10, out int ax, out int top);
        Assert.Equal((5, 0), (ax, top));
    }

    // every frame of every breed gets a head position inside the drawing, in the upper part
    [Fact]
    public void EveryFrameHasAHead()
    {
        foreach (var breed in Sprites.Breeds())
            foreach (var anim in Brain.Animations)
                foreach (var frame in Sprites.Load(breed, anim, ""))
                {
                    Accessories.Anchor(frame.Pixels, frame.Width, frame.Height, out int x, out int top);
                    Assert.InRange(x, 0, frame.Width - 1);
                    Assert.InRange(top, 0, frame.Height * 3 / 4);
                }
    }

    [Fact]
    public void HatMakesTheWindowTaller()
    {
        var plain = new Brain(100, 100, 0, 99, 100, a => 4, new Random(1));
        var hatted = new Brain(100, 100, 0, 99, 100, a => 4, new Random(1), 20);
        Assert.Equal((Brain.NameBand, Brain.NameBand + 20), (plain.Top, hatted.Top));
        Assert.Equal(plain.WinH + 20, hatted.WinH);
    }

    [Fact]
    public void HatIsSavedAndRestored()
    {
        var pets = PetFile.Parse(new[] { "A|pug|#3366CC|party", "B|pug|black|fedora", "C|pug|black" }, new[] { "pug" });
        Assert.Equal(new[] { "party", "", "" }, pets.Select(p => p[3]));
        Assert.Equal("#3366CC", pets[0][2]);
        Assert.Equal("A|pug|#3366CC|party", PetFile.Line("A", "pug", "#3366CC", "party"));
        Assert.Equal("C|pug|black", PetFile.Line("C", "pug", "black", ""));
    }
}

[Collection("toys")]
public class ToyTests
{
    const int Left = 0, Right = 1000, Floor = 800;

    [Fact]
    public void ATreatFallsAndStays()
    {
        var treat = new Toy(ToyKind.Treat, 500, 0, 3);
        for (int i = 0; i < 200; i++) treat.Tick(Left, Right, Floor);
        Assert.Equal(Floor - treat.Radius, treat.Y);
        Assert.Equal(0f, treat.VX);
        Assert.Equal(Floor - treat.Radius, treat.Y);
    }

    [Fact]
    public void ABallBouncesAndSettles()
    {
        var ball = new Toy(ToyKind.Ball, 500, 0, 6);
        bool bounced = false;
        float low = 0;
        for (int i = 0; i < 800; i++)
        {
            ball.Tick(Left, Right, Floor);
            if (ball.VY < -3) bounced = true;
            low = ball.Y;
        }
        Assert.True(bounced);
        Assert.InRange(low, Floor - ball.Radius - 1, Floor - ball.Radius);
        Assert.InRange(Math.Abs(ball.VX), 0, 1);
    }

    [Fact]
    public void ABallTurnsAtTheEdges()
    {
        var ball = new Toy(ToyKind.Ball, 990, Floor - 50, 12);
        for (int i = 0; i < 5; i++) ball.Tick(Left, Right, Floor);
        Assert.True(ball.VX < 0);
        Assert.InRange(ball.X, Left, Right);
    }

    [Fact]
    public void ANeglectedToyGoesAway()
    {
        var treat = new Toy(ToyKind.Treat, 500, Floor, 0);
        for (int i = 0; i < 1001; i++) treat.Tick(Left, Right, Floor);
        Assert.False(treat.Alive);
    }

    [Fact]
    public void NearestIgnoresTakenToys()
    {
        Toy.All.Clear();
        var far = new Toy(ToyKind.Treat, 900, 0, 0);
        var near = new Toy(ToyKind.Ball, 100, 0, 0);
        Toy.All.Add(far);
        Toy.All.Add(near);
        Assert.Same(near, Toy.Nearest(200, 0));
        near.Alive = false;
        Assert.Same(far, Toy.Nearest(200, 0));
        Toy.All.Clear();
        Assert.Null(Toy.Nearest(200, 0));
    }

    [Fact]
    public void NearestIgnoresToysOnAScreenAboveOrBelow()
    {
        Toy.All.Clear();
        var above = new Toy(ToyKind.Treat, 100, 100, 0);    // a screen stacked above the dog (floor 1080)
        var below = new Toy(ToyKind.Treat, 100, 1900, 0);   // a screen stacked below it
        var beside = new Toy(ToyKind.Treat, 900, 880, 0);   // a screen beside it with a higher floor
        Toy.All.AddRange(new[] { above, below, beside });
        Assert.Same(beside, Toy.Nearest(100, 1080));
        Toy.All.Clear();
    }
}

[Collection("toys")]
public class BowlTests
{
    const int Floor = 800;

    static Brain Dog() => new Brain(100, 100, 0, 99, 100, a => 4, new Random(3));

    [Fact]
    public void ABowlStaysFullOfServingsAndIsNotATreat()
    {
        Toy.All.Clear();
        var bowl = Toy.Drop(ToyKind.FoodBowl, 0, 1000, 0);
        Assert.Equal(Toy.BowlServings, bowl.Level);
        for (int i = 0; i < 3000; i++) bowl.Tick(0, 1000, Floor);
        Assert.True(bowl.Alive);
        Assert.Equal(Floor - bowl.Radius, bowl.Y);
        Assert.Null(Toy.Nearest(bowl.X, Floor)); // dogs do not chase a bowl
        Toy.All.Clear();
    }

    [Fact]
    public void FillingAgainRefillsInsteadOfAddingAnother()
    {
        Toy.All.Clear();
        var bowl = Toy.Drop(ToyKind.WaterBowl, 0, 1000, 0);
        bowl.Level = 1;
        Assert.True(Toy.Refill(ToyKind.WaterBowl));
        Assert.Equal(Toy.BowlServings, bowl.Level);
        Assert.False(Toy.Refill(ToyKind.FoodBowl));
        Toy.PutBowlsAway();
        Assert.False(bowl.Alive);
        Toy.All.Clear();
    }

    [Fact]
    public void BowlsLookDifferentAsTheyEmpty()
    {
        var bowl = new Toy(ToyKind.FoodBowl, 0, 0, 0);
        var arts = new System.Collections.Generic.HashSet<Pixmap>();
        for (int level = 0; level <= Toy.BowlServings; level++) { bowl.Level = level; arts.Add(bowl.Art); }
        Assert.Equal(4, arts.Count);
    }

    [Fact]
    public void AHungryDogWalksToTheFoodBowlAndTakesOneServing()
    {
        Toy.All.Clear();
        var bowl = new Toy(ToyKind.FoodBowl, 700, Floor - 9, 0);
        Toy.All.Add(bowl);
        var dog = Dog();
        dog.FoodIn = 0;
        dog.WaterIn = 99999;
        for (int i = 0; i < 4000 && bowl.Level == Toy.BowlServings; i++) dog.Tick(0, 0, 0, 1000, Floor);
        Assert.Equal(Toy.BowlServings - 1, bowl.Level);
        Assert.True(dog.FoodIn > 2000); // full for a while
        for (int i = 0; i < 400; i++) dog.Tick(0, 0, 0, 1000, Floor);
        Assert.Equal(Toy.BowlServings - 1, bowl.Level); // not hungry again yet
        Toy.All.Clear();
    }

    [Fact]
    public void ADogIgnoresABowlItCannotReach()
    {
        Toy.All.Clear();
        var bowl = new Toy(ToyKind.WaterBowl, 700, Floor - 1500, 0); // on a screen far above
        Toy.All.Add(bowl);
        var dog = Dog();
        dog.WaterIn = 0;
        for (int i = 0; i < 2000; i++) dog.Tick(0, 0, 0, 1000, Floor);
        Assert.Equal(Toy.BowlServings, bowl.Level);
        Toy.All.Clear();
    }
}

[Collection("toys")]
public class BreedBehaviorTests
{
    static (int Sleep, int Move) Count(Breed breed)
    {
        var b = new Brain(100, 100, 0, 99, 100, a => 4, new Random(7)) { Energy = breed.Energy, Sleepiness = breed.Sleepiness };
        int sleep = 0, move = 0;
        for (int i = 0; i < 400000; i++)
        {
            b.Tick(0, 0, 0, 1000, 800);
            if (b.State == State.Sleep) sleep++;
            else if (b.State == State.Walk || b.State == State.Run) move++;
        }
        return (sleep, move);
    }

    [Fact]
    public void ABigLivelyBreedSleepsLessThanASmallFlatFacedOne()
    {
        var shihTzu = Count(Breed.Get("shihtzu"));
        var shepherd = Count(Breed.Get("germanshepherd"));
        Assert.True(shihTzu.Sleep > shepherd.Sleep * 1.5, $"{shihTzu.Sleep} vs {shepherd.Sleep}");
        Assert.True(shepherd.Move > shihTzu.Move * 1.2, $"{shepherd.Move} vs {shihTzu.Move}");
    }

    [Fact]
    public void OnlyFlatFacedBreedsAreMarkedAndAllValuesAreGentle()
    {
        var flat = Sprites.Breeds().Where(id => Breed.Get(id).Brachy).OrderBy(id => id);
        Assert.Equal(new[] { "englishbulldog", "frenchbulldog", "pug", "shihtzu" }, flat);
        Assert.All(Sprites.Breeds().Select(Breed.Get), b =>
        {
            Assert.InRange(b.Energy, 0.7f, 1.2f);
            Assert.InRange(b.Sleepiness, 0.8f, 2.1f);
        });
    }
}

public class ScreenSpanTests
{
    static System.Drawing.Rectangle R(int x, int y, int w, int h) => new System.Drawing.Rectangle(x, y, w, h);

    [Fact]
    public void ScreensSideBySideShareTheirWalls()
    {
        var screens = new[] { R(0, 0, 1920, 1040), R(1920, 0, 1280, 1000), R(3200, 0, 1920, 1040) };
        Brain.Span(screens, 0, out int left, out int right);
        Assert.Equal((0, 5120), (left, right));
        Brain.Span(screens, 2, out left, out right);
        Assert.Equal((0, 5120), (left, right));
    }

    [Fact]
    public void ScreenAboveOrFarAwayDoesNotCount()
    {
        var screens = new[] { R(0, 1080, 1920, 1040), R(1000, 0, 1920, 1000), R(5000, 1080, 800, 600) };
        Brain.Span(screens, 0, out int left, out int right);
        Assert.Equal((0, 1920), (left, right)); // the one above only overlaps in x; the other has a gap
    }

    [Fact]
    public void ScreensWithDifferentFloorsStillConnect()
    {
        var screens = new[] { R(-1920, 2, 1920, 1032), R(0, 0, 1536, 816) }; // a monitor beside a smaller laptop screen
        Brain.Span(screens, 0, out int left, out int right);
        Assert.Equal((-1920, 1536), (left, right));
    }

    [Fact]
    public void OneScreenKeepsItsOwnWalls()
    {
        Brain.Span(new[] { R(100, 0, 800, 600) }, 0, out int left, out int right);
        Assert.Equal((100, 900), (left, right));
    }
}

[Collection("toys")]
public class ChaseTests
{
    const int Left = 0, Right = 1000, Bottom = 800;

    static Brain Make()
    {
        var b = new Brain(100, 100, 0, 99, 100, a => 4, new Random(1));
        b.X = 100;
        b.Y = Bottom - b.WinH;
        b.SetState(State.Idle, Brain.Forever);
        return b;
    }

    static void Tick(Brain b) => b.Tick(-5000, -5000, Left, Right, Bottom);

    static int CenterX(Brain b) => (int)b.X + b.WinW / 2;

    [Fact]
    public void RunsToATreatAndGetsAHeart()
    {
        var b = Make();
        var treat = new Toy(ToyKind.Treat, 700, Bottom - 9, 0);
        b.Target = treat;
        Tick(b);
        Assert.Equal(State.Run, b.State);
        Assert.False(b.FacingLeft);
        for (int i = 0; i < 100 && treat.Alive; i++) Tick(b);
        Assert.False(treat.Alive);
        Assert.Null(b.Target);
        Assert.Equal(State.Love, b.State);
        Assert.True(b.NameTicks > 0);
        Assert.InRange(CenterX(b), 650, 750);
    }

    [Fact]
    public void RunsLeftAndJumpsForABall()
    {
        var b = Make();
        b.X = 800;
        var ball = new Toy(ToyKind.Ball, 200, Bottom - 12, 0);
        b.Target = ball;
        Tick(b);
        Assert.True(b.FacingLeft);
        for (int i = 0; i < 100 && ball.Alive; i++) Tick(b);
        Assert.False(ball.Alive);
        Assert.Equal(State.Jump, b.State);
    }

    [Fact]
    public void WakesUpForATreat()
    {
        var b = Make();
        b.SetState(State.Sleep, Brain.Forever);
        b.Target = new Toy(ToyKind.Treat, 600, Bottom - 9, 0);
        Tick(b);
        Assert.Equal(State.Run, b.State);
    }

    [Fact]
    public void WaitsUnderAToyThatIsStillInTheAir()
    {
        var b = Make();
        var treat = new Toy(ToyKind.Treat, 400, 100, 0);
        b.Target = treat;
        for (int i = 0; i < 100; i++) Tick(b);
        Assert.True(treat.Alive);
        Assert.Equal(State.Run, b.State);
        Assert.InRange(CenterX(b), 350, 450);
    }

    [Fact]
    public void ChasingIgnoresTheCursorSettling()
    {
        var b = Make();
        b.Target = new Toy(ToyKind.Treat, 900, Bottom - 9, 0);
        for (int i = 0; i < 20; i++) b.Tick(CenterX(b), Bottom - 30, Left, Right, Bottom); // a still cursor next to the dog
        Assert.Equal(State.Run, b.State);
    }

    [Fact]
    public void WithoutAToyNothingChanges()
    {
        var b = Make();
        b.Target = new Toy(ToyKind.Treat, 700, Bottom - 9, 0) { Alive = false };
        Tick(b);
        Assert.Equal(State.Idle, b.State);
    }
}