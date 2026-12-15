using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        // --smoke <folder>: put every breed on screen, run every state, save pictures and quit (used by CI)
        int i = Array.IndexOf(args, "--smoke");
        if (i >= 0) App.SmokeFolder = i + 1 < args.Length ? args[i + 1] : ".";
        // two copies would fight over pets.txt
        using var onlyOne = new System.Threading.Mutex(true, "DesktopAnimal", out bool first);
        if (!first && App.SmokeFolder == null)
        {
            Console.WriteLine("Desktop Animal is already running.");
            return 0;
        }
        return AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }
}

class App : Application
{
    public static string SmokeFolder;
    static PickerWindow picker;
    static int added;

    public override void Initialize()
    {
        Name = "Desktop Animal";
        Styles.Add(new FluentTheme());
    }

    public static void Add(string name, string breed, string coat, string hat = "")
    {
        new DogWindow(name, breed, coat, hat, PetFile.NameColors[added % PetFile.NameColors.Length], PetFile.StartX(added)).Show();
        added++;
    }

    // gives the pet at index i a new name and hat, keeping its place on the screen and in the list
    public static void Replace(int i, string name, string hat)
    {
        var old = DogWindow.All[i];
        var dog = new DogWindow(name, old.Breed, old.CoatId, hat, old.NameColor, 0);
        DogWindow.All.Remove(dog); // a new dog is added at the end
        DogWindow.All.Insert(i, dog);
        dog.MoveTo(old.X);
        dog.ShowName();
        old.Remove();
        dog.Show();
    }

    // false = first run or no pets (the picker should open)
    public static bool Load()
    {
        bool firstRun = !File.Exists(PetFile.FilePath);
        var lines = firstRun ? PetFile.Defaults : File.ReadAllLines(PetFile.FilePath);
        foreach (var p in PetFile.Parse(lines, Sprites.Breeds())) Add(p[0], p[1], p[2], p[3]);
        if (firstRun) Save();
        return !firstRun && DogWindow.All.Count > 0;
    }

    public static void Save()
    {
        PetFile.Save(DogWindow.All.Select(d => PetFile.Line(d.PetName, d.Breed, d.CoatId, d.HatId)));
    }

    public static void OpenPicker()
    {
        if (picker == null)
        {
            picker = new PickerWindow();
            picker.Closed += (s, e) => picker = null;
        }
        picker.RefreshList();
        picker.Show();
        picker.Activate();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime;
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        timer.Tick += (s, e) =>
        {
            foreach (var t in ToyWindow.All.ToArray()) t.Tick();
            foreach (var d in DogWindow.All) d.Tick();
        };
        timer.Start();

        if (SmokeFolder != null) Dispatcher.UIThread.Post(() => Smoke(desktop), DispatcherPriority.Background);
        else
        {
            AddTray(desktop);
            if (!Load()) OpenPicker();
        }
        base.OnFrameworkInitializationCompleted();
    }

    void AddTray(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var choose = new NativeMenuItem(Lang.T("Escolher pet...", "Choose pet..."));
        var treat = new NativeMenuItem(Lang.T("Dar um petisco", "Give a treat"));
        var ball = new NativeMenuItem(Lang.T("Jogar uma bolinha", "Throw a ball"));
        var food = new NativeMenuItem(Lang.T("Encher a tigela de comida", "Fill the food bowl"));
        var water = new NativeMenuItem(Lang.T("Encher a tigela de água", "Fill the water bowl"));
        var away = new NativeMenuItem(Lang.T("Guardar as tigelas", "Put the bowls away"));
        var quit = new NativeMenuItem(Lang.T("Sair", "Quit"));
        choose.Click += (s, e) => OpenPicker();
        treat.Click += (s, e) => ToyWindow.Drop(ToyKind.Treat);
        ball.Click += (s, e) => ToyWindow.Drop(ToyKind.Ball);
        food.Click += (s, e) => ToyWindow.Drop(ToyKind.FoodBowl);
        water.Click += (s, e) => ToyWindow.Drop(ToyKind.WaterBowl);
        away.Click += (s, e) => Toy.PutBowlsAway();
        quit.Click += (s, e) => desktop.Shutdown();
        var menu = new NativeMenu();
        menu.Items.Add(choose);
        menu.Items.Add(treat);
        menu.Items.Add(ball);
        menu.Items.Add(food);
        menu.Items.Add(water);
        menu.Items.Add(away);
        menu.Items.Add(quit);
        menu.NeedsUpdate += (s, e) =>
        {
            choose.Header = Lang.T("Escolher pet...", "Choose pet...");
            treat.Header = Lang.T("Dar um petisco", "Give a treat");
            ball.Header = Lang.T("Jogar uma bolinha", "Throw a ball");
            food.Header = Lang.T("Encher a tigela de comida", "Fill the food bowl");
            water.Header = Lang.T("Encher a tigela de água", "Fill the water bowl");
            away.Header = Lang.T("Guardar as tigelas", "Put the bowls away");
            quit.Header = Lang.T("Sair", "Quit");
        };
        using var png = new MemoryStream();
        Sprites.Load("shihtzu", "idle", "gold_white")[0].ToBitmap().Save(png);
        png.Position = 0;
        var tray = new TrayIcon { Icon = new WindowIcon(png), ToolTipText = "Desktop Animal", Menu = menu };
        tray.Clicked += (s, e) => OpenPicker();
        TrayIcon.SetIcons(this, new TrayIcons { tray });
    }

    // writes nothing outside SmokeFolder
    static async void Smoke(IClassicDesktopStyleApplicationLifetime desktop)
    {
        try
        {
            Directory.CreateDirectory(SmokeFolder);
            var breeds = Sprites.Breeds();
            for (int i = 0; i < breeds.Count; i++) Add("Rex", breeds[i], "", i % 6 == 5 ? "" : Accessories.Hats[i % 6 % Accessories.Hats.Length].Id);
            foreach (var hex in new[] { "#3A7BD5", "#E84A9C" })
                foreach (var breed in new[] { "corgi", "beagle", "husky" }) Add(hex, breed, hex);
            foreach (State state in Enum.GetValues(typeof(State)))
            {
                foreach (var d in DogWindow.All) d.Brain.SetState(state, Brain.Forever);
                await System.Threading.Tasks.Task.Delay(400);
            }
            foreach (var d in DogWindow.All)
            {
                d.Brain.SetState(State.Idle, Brain.Forever);
                d.Brain.NameTicks = 1000;
            }
            await System.Threading.Tasks.Task.Delay(1000);
            var first = DogWindow.All[0];
            Picture(first, Path.Combine(SmokeFolder, "dog.png"));
            foreach (var code in Lang.Codes)
            {
                Lang.Set(code);
                var window = new PickerWindow();
                window.Show();
                await System.Threading.Tasks.Task.Delay(1200);
                Picture(window, Path.Combine(SmokeFolder, "picker_" + code + ".png"));
                window.Close();
            }
            Lang.Set("en");
            ToyWindow.Drop(ToyKind.Treat);
            ToyWindow.Drop(ToyKind.Ball);
            for (int i = 0; i < 100 && Toy.All.Count > 0; i++) await System.Threading.Tasks.Task.Delay(100);
            Console.WriteLine("toys left after 10 s: " + Toy.All.Count);
            if (Toy.All.Count > 0) throw new Exception("the dogs did not take the toys");
            foreach (var d in DogWindow.All) d.Brain.FoodIn = 0;
            ToyWindow.Drop(ToyKind.FoodBowl);
            for (int i = 0; i < 200 && Toy.All.Any(t => t.Level == Toy.BowlServings); i++) await System.Threading.Tasks.Task.Delay(100);
            Console.WriteLine("food bowl servings left after 20 s: " + Toy.All.First(t => t.IsBowl).Level);
            if (Toy.All.Any(t => t.Level == Toy.BowlServings)) throw new Exception("no dog went to the food bowl");
            Toy.PutBowlsAway();
            var p = first.Position;
            Console.WriteLine($"smoke ok: {DogWindow.All.Count} dogs, first at {p.X},{p.Y}, cursor {GlobalCursor.Position}, scaling {first.DesktopScaling}");
            // keep them on screen for an outside screenshot
            var wait = Environment.GetEnvironmentVariable("DESKTOPANIMAL_SMOKE_WAIT");
            if (wait != null) await System.Threading.Tasks.Task.Delay(int.Parse(wait) * 1000);
            desktop.Shutdown(0);
        }
        catch (Exception e)
        {
            Console.WriteLine("smoke failed: " + e);
            desktop.Shutdown(1);
        }
    }

    static void Picture(Window window, string path)
    {
        var size = new PixelSize((int)Math.Ceiling(window.Bounds.Width), (int)Math.Ceiling(window.Bounds.Height));
        using var bitmap = new RenderTargetBitmap(size);
        bitmap.Render(window);
        bitmap.Save(path);
    }
}
