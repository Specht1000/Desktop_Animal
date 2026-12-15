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

    public static void Add(string name, string breed, string coat)
    {
        new DogWindow(name, breed, coat, PetFile.NameColors[added % PetFile.NameColors.Length], PetFile.StartX(added)).Show();
        added++;
    }

    // false = first run or no pets (the picker should open)
    public static bool Load()
    {
        bool firstRun = !File.Exists(PetFile.FilePath);
        var lines = firstRun ? PetFile.Defaults : File.ReadAllLines(PetFile.FilePath);
        foreach (var p in PetFile.Parse(lines, Sprites.Breeds())) Add(p[0], p[1], p[2]);
        if (firstRun) Save();
        return !firstRun && DogWindow.All.Count > 0;
    }

    public static void Save()
    {
        Directory.CreateDirectory(PetFile.Folder);
        File.WriteAllLines(PetFile.FilePath, DogWindow.All.Select(d => PetFile.Line(d.PetName, d.Breed, d.CoatId)));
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
        timer.Tick += (s, e) => { foreach (var d in DogWindow.All) d.Tick(); };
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
        var quit = new NativeMenuItem(Lang.T("Sair", "Quit"));
        choose.Click += (s, e) => OpenPicker();
        quit.Click += (s, e) => desktop.Shutdown();
        var menu = new NativeMenu();
        menu.Items.Add(choose);
        menu.Items.Add(quit);
        menu.NeedsUpdate += (s, e) =>
        {
            choose.Header = Lang.T("Escolher pet...", "Choose pet...");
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
            foreach (var breed in Sprites.Breeds()) Add("Rex", breed, "");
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
            var window = new PickerWindow();
            window.Show();
            await System.Threading.Tasks.Task.Delay(1500);
            Picture(window, Path.Combine(SmokeFolder, "picker.png"));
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
