using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

// pets.txt: one pet per line, name|breed|coat or name|breed|coat|hat (shared by the Windows and the Mac/Linux apps)
static class PetFile
{
    public static readonly Color[] NameColors = { Color.Orange, Color.DeepSkyBlue, Color.HotPink, Color.LimeGreen, Color.Gold, Color.Violet };

    public const int MaxPets = 12; // each pet keeps about 9 MB of frames and is redrawn 25 times a second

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

    // { name, breed, coat id, hat id }; lines of unknown breeds or in another format are skipped, an unknown hat becomes ""
    public static List<string[]> Parse(IEnumerable<string> lines, ICollection<string> breeds)
    {
        var pets = new List<string[]>();
        foreach (var line in lines)
        {
            if (pets.Count >= MaxPets) break;
            var p = line.Split('|');
            if ((p.Length != 3 && p.Length != 4) || !breeds.Contains(p[1])) continue;
            var hat = p.Length == 4 ? Accessories.Find(p[3]) : null;
            pets.Add(new[] { p[0], p[1], Breed.Get(p[1]).Find(p[2]).Id, hat == null ? "" : hat.Id });
        }
        return pets;
    }

    // written to a temporary file first: a crash in the middle cannot leave pets.txt cut
    public static void Save(IEnumerable<string> lines) { Save(FilePath, lines); }

    public static void Save(string path, IEnumerable<string> lines)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var temp = path + ".tmp";
        File.WriteAllLines(temp, lines);
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    public static string Line(string name, string breed, string coat, string hat = "")
    {
        return name + "|" + breed + "|" + coat + (string.IsNullOrEmpty(hat) ? "" : "|" + hat);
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
