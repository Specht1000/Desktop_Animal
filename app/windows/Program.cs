using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    static PickerForm picker;

    static void OpenPicker()
    {
        if (picker == null || picker.IsDisposed) picker = new PickerForm();
        picker.Show();
        picker.Activate();
    }

    [STAThread]
    static void Main()
    {
        // two copies would fight over pets.txt: removing a pet in one would leave it alive in the other
        bool first;
        var onlyOne = new Mutex(true, "DesktopAnimal", out first);
        Application.EnableVisualStyles();
        if (!first)
        {
            MessageBox.Show(Lang.T("O Desktop Animal já está aberto (ícone perto do relógio).", "Desktop Animal is already running (icon next to the clock)."), "Desktop Animal");
            return;
        }
        bool hasSavedPets = PetStore.Load();

        var tray = new NotifyIcon { Text = "Desktop Animal", Visible = true };
        tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // the icon of the exe
        var menu = new ContextMenu();
        var choose = menu.MenuItems.Add("", (o, e) => OpenPicker());
        var treat = menu.MenuItems.Add("", (o, e) => ToyForm.Drop(ToyKind.Treat));
        var ball = menu.MenuItems.Add("", (o, e) => ToyForm.Drop(ToyKind.Ball));
        var food = menu.MenuItems.Add("", (o, e) => ToyForm.Drop(ToyKind.FoodBowl));
        var water = menu.MenuItems.Add("", (o, e) => ToyForm.Drop(ToyKind.WaterBowl));
        var away = menu.MenuItems.Add("", (o, e) => Toy.PutBowlsAway());
        var quit = menu.MenuItems.Add("", (o, e) =>
        {
            tray.Visible = false;
            Application.Exit();
        });
        menu.Popup += (o, e) =>
        {
            choose.Text = Lang.T("Escolher pet...", "Choose pet...");
            treat.Text = Lang.T("Dar um petisco", "Give a treat");
            ball.Text = Lang.T("Jogar uma bolinha", "Throw a ball");
            food.Text = Lang.T("Encher a tigela de comida", "Fill the food bowl");
            water.Text = Lang.T("Encher a tigela de água", "Fill the water bowl");
            away.Text = Lang.T("Guardar as tigelas", "Put the bowls away");
            quit.Text = Lang.T("Sair", "Quit");
        };
        tray.ContextMenu = menu;
        tray.DoubleClick += (o, e) => OpenPicker();

        var timer = new System.Windows.Forms.Timer { Interval = 40 };
        timer.Tick += (o, e) =>
        {
            foreach (var t in ToyForm.All.ToArray()) t.Tick();
            foreach (var d in Dog.All) d.Tick();
        };
        timer.Start();

        if (!hasSavedPets) OpenPicker();
        Application.Run();
        GC.KeepAlive(onlyOne);
    }
}
