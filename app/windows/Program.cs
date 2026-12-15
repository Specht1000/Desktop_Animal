using System;
using System.Drawing;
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
        Application.EnableVisualStyles();
        bool hasSavedPets = PetStore.Load();

        var tray = new NotifyIcon { Text = "Desktop Animal", Visible = true };
        using (var f = Sprites.Load("shihtzu", "idle", "gold_white")[0]) tray.Icon = Icon.FromHandle(f.GetHicon());
        var menu = new ContextMenu();
        var choose = menu.MenuItems.Add("", (o, e) => OpenPicker());
        var quit = menu.MenuItems.Add("", (o, e) =>
        {
            tray.Visible = false;
            Application.Exit();
        });
        menu.Popup += (o, e) =>
        {
            choose.Text = Lang.T("Escolher pet...", "Choose pet...");
            quit.Text = Lang.T("Sair", "Quit");
        };
        tray.ContextMenu = menu;
        tray.DoubleClick += (o, e) => OpenPicker();

        var timer = new Timer { Interval = 40 };
        timer.Tick += (o, e) =>
        {
            foreach (var d in Dog.All) d.Tick();
        };
        timer.Start();

        if (!hasSavedPets) OpenPicker();
        Application.Run();
    }
}
