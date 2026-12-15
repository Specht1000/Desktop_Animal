using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

// pets.txt: one pet per line, name|breed|coat (shared by the Windows and the Mac/Linux apps)
static class PetFile
{
    public static readonly Color[] NameColors = { Color.Orange, Color.DeepSkyBlue, Color.HotPink, Color.LimeGreen, Color.Gold, Color.Violet };

    // the pets of the first run
    public static readonly string[] Defaults = { "Simba|shihtzu|gold_white", "Luke|pug|fawn" };

    // DESKTOPANIMAL_DATA lets the tests run without touching the real pets
    public static string Folder
    {
        get
        {
            var custom = Environment.GetEnvironmentVariable("DESKTOPANIMAL_DATA");
            if (!string.IsNullOrEmpty(custom)) return custom;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "DesktopAnimal");
        }
    }

    public static string FilePath { get { return Path.Combine(Folder, "pets.txt"); } }

    // { name, breed, coat id }; lines of unknown breeds or in another format are skipped
    public static List<string[]> Parse(IEnumerable<string> lines, ICollection<string> breeds)
    {
        var pets = new List<string[]>();
        foreach (var line in lines)
        {
            var p = line.Split('|');
            if (p.Length == 3 && breeds.Contains(p[1])) pets.Add(new[] { p[0], p[1], Breed.Get(p[1]).Find(p[2]).Id });
        }
        return pets;
    }

    public static string Line(string name, string breed, string coat)
    {
        return name + "|" + breed + "|" + coat;
    }

    public static string CleanName(string typed)
    {
        return (typed ?? "").Replace("|", "").Trim();
    }

    // where the n-th dog appears, as a fraction of the screen width
    public static float StartX(int n)
    {
        return 0.1f + (n * 0.25f + 0.25f) % 0.8f;
    }
}
