using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

// pets saved in %AppData%\DesktopAnimal\pets.txt, one per line: name|breed|coat
static class PetStore
{
    static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopAnimal", "pets.txt");
    static readonly Color[] NameColors = { Color.Orange, Color.DeepSkyBlue, Color.HotPink, Color.LimeGreen, Color.Gold, Color.Violet };
    static int added;

    public static void Add(string name, string breed, string coat)
    {
        float startX = 0.1f + (added * 0.25f + 0.25f) % 0.8f;
        new Dog(name, breed, coat, NameColors[added % NameColors.Length], startX).Show();
        added++;
    }

    // false = first run or no pets (the picker should open)
    public static bool Load()
    {
        if (!File.Exists(FilePath))
        {
            Add("Simba", "shihtzu", "gold_white");
            Add("Luke", "pug", "fawn");
            Save();
            return false;
        }
        var breeds = Sprites.Breeds();
        foreach (var line in File.ReadAllLines(FilePath))
        {
            var p = line.Split('|');
            if (p.Length == 3 && breeds.Contains(p[1])) Add(p[0], p[1], Breed.Get(p[1]).Find(p[2]).Id);
        }
        return Dog.All.Count > 0;
    }

    public static void Save()
    {
        var lines = new List<string>();
        foreach (var d in Dog.All) lines.Add(d.PetName + "|" + d.Breed + "|" + d.CoatId);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllLines(FilePath, lines.ToArray());
    }
}
