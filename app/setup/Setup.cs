using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// One file, two programs (build.bat compiles it twice):
//  - with the embedded resources "app.exe" and "uninstall.exe": the installer (DesktopAnimalSetup.exe);
//  - without them: the uninstaller, which the installer copies next to the app.
// Per user, no administrator needed: %LocalAppData%\Programs\DesktopAnimal.
static class Setup
{
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopAnimal";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // DESKTOPANIMAL_INSTALL lets the tests install somewhere else
    static string Folder
    {
        get
        {
            var over = Environment.GetEnvironmentVariable("DESKTOPANIMAL_INSTALL");
            if (!string.IsNullOrEmpty(over)) return over;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\DesktopAnimal");
        }
    }
    static string AppExe { get { return Path.Combine(Folder, "DesktopAnimal.exe"); } }
    static string UninstallExe { get { return Path.Combine(Folder, "Uninstall.exe"); } }
    static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Desktop Animal.lnk"); } }
    static string MenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Desktop Animal.lnk"); } }

    static bool Installer { get { return Assembly.GetExecutingAssembly().GetManifestResourceInfo("app.exe") != null; } }

    // /silent: installs (or removes) with the default choices and no window
    [STAThread]
    static int Main(string[] args)
    {
        bool silent = Array.IndexOf(args, "/silent") >= 0;
        Application.EnableVisualStyles();
        try
        {
            if (Installer)
            {
                if (silent) { Install(true, true, false); return 0; }
                Application.Run(new InstallForm());
            }
            else
            {
                if (silent || MessageBox.Show(Lang.T("Remover o Desktop Animal?", "Remove Desktop Animal?"), "Desktop Animal", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    Uninstall();
                    if (!silent) MessageBox.Show(Lang.T("Desktop Animal foi removido. Seus bichos foram mantidos.", "Desktop Animal was removed. Your pets were kept."), "Desktop Animal");
                }
            }
            return 0;
        }
        catch (Exception e)
        {
            if (silent) { Console.Error.WriteLine(e.Message); return 1; }
            MessageBox.Show(e.Message, "Desktop Animal", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    // true when the app is open (its single-instance mutex exists)
    public static bool AppRunning()
    {
        if (Environment.GetEnvironmentVariable("DESKTOPANIMAL_INSTALL") != null) return false;
        Mutex m;
        if (!Mutex.TryOpenExisting("DesktopAnimal", out m)) return false;
        m.Close();
        return true;
    }

    static void Extract(string resource, string path)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        using (var f = File.Create(path))
            s.CopyTo(f);
    }

    public static void Install(bool desktop, bool menu, bool autostart)
    {
        if (AppRunning())
            throw new InvalidOperationException(Lang.T("O Desktop Animal está aberto. Feche-o (ícone perto do relógio, Sair) e tente de novo.",
                "Desktop Animal is running. Close it (icon next to the clock, Quit) and try again."));
        Directory.CreateDirectory(Folder);
        Extract("app.exe", AppExe);
        Extract("uninstall.exe", UninstallExe);
        if (desktop) Shortcut(DesktopLink); else Delete(DesktopLink);
        if (menu) Shortcut(MenuLink); else Delete(MenuLink);
        using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (autostart) run.SetValue("DesktopAnimal", "\"" + AppExe + "\"");
            else run.DeleteValue("DesktopAnimal", false);
        }
        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "Desktop Animal");
            k.SetValue("DisplayIcon", AppExe);
            k.SetValue("InstallLocation", Folder);
            k.SetValue("UninstallString", "\"" + UninstallExe + "\"");
            k.SetValue("Publisher", "Desktop Animal");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Uninstall()
    {
        if (AppRunning())
            throw new InvalidOperationException(Lang.T("O Desktop Animal está aberto. Feche-o (ícone perto do relógio, Sair) e tente de novo.",
                "Desktop Animal is running. Close it (icon next to the clock, Quit) and try again."));
        Delete(DesktopLink);
        Delete(MenuLink);
        using (var run = Registry.CurrentUser.CreateSubKey(RunKey)) run.DeleteValue("DesktopAnimal", false);
        Registry.CurrentUser.DeleteSubKey(UninstallKey, false);
        Delete(AppExe);
        // this program is running from the folder: a helper deletes it a moment later
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + UninstallExe + "\" & rmdir \"" + Folder + "\"")
            { CreateNoWindow = true, UseShellExecute = false });
    }

    static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    // a .lnk through the Windows Script Host (no reference needed: late binding)
    static void Shortcut(string path)
    {
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        var link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
        Type t = link.GetType();
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { AppExe });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Folder });
        t.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Desktop Animal" });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }

    public static void Launch() { Process.Start(AppExe); }
    public static string Where { get { return Folder; } }
}

class InstallForm : Form
{
    readonly CheckBox desktop = new CheckBox(), menu = new CheckBox(), autostart = new CheckBox(), open = new CheckBox();
    readonly Button install = new Button(), cancel = new Button();
    readonly Label title = new Label(), info = new Label(), where = new Label();

    public InstallForm()
    {
        Text = Lang.T("Instalar o Desktop Animal", "Install Desktop Animal");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        ClientSize = new Size(420, 330);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        title.Text = "Desktop Animal";
        title.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
        title.ForeColor = Color.FromArgb(11, 58, 143);
        title.SetBounds(20, 16, 380, 36);
        info.Text = Lang.T("Cachorrinhos que vivem na sua área de trabalho.", "Little dogs that live on your desktop.");
        info.SetBounds(22, 56, 380, 20);
        where.Text = Lang.T("Instalar em: ", "Install to: ") + Setup.Where;
        where.ForeColor = Color.FromArgb(90, 100, 120);
        where.SetBounds(22, 82, 380, 34);

        Place(desktop, Lang.T("Atalho na área de trabalho", "Desktop shortcut"), 126, true);
        Place(menu, Lang.T("Atalho no menu Iniciar", "Start menu shortcut"), 154, true);
        Place(autostart, Lang.T("Abrir junto com o Windows", "Start with Windows"), 182, false);
        Place(open, Lang.T("Abrir o Desktop Animal ao terminar", "Open Desktop Animal when finished"), 210, true);

        install.Text = Lang.T("Instalar", "Install");
        install.SetBounds(212, 280, 90, 30);
        install.Click += delegate { Run(); };
        cancel.Text = Lang.T("Cancelar", "Cancel");
        cancel.SetBounds(310, 280, 90, 30);
        cancel.Click += delegate { Close(); };
        AcceptButton = install;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { title, info, where, desktop, menu, autostart, open, install, cancel });
    }

    void Place(CheckBox box, string text, int y, bool on)
    {
        box.Text = text;
        box.Checked = on;
        box.SetBounds(24, y, 370, 24);
    }

    void Run()
    {
        try
        {
            Setup.Install(desktop.Checked, menu.Checked, autostart.Checked);
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Desktop Animal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (open.Checked) Setup.Launch();
        else MessageBox.Show(Lang.T("Pronto! Procure o Desktop Animal no menu Iniciar.", "Done! Find Desktop Animal in the Start menu."), "Desktop Animal");
        Close();
    }
}
