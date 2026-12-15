using System.Collections.Generic;
using System.IO;

// pets saved in %AppData%\DesktopAnimal\pets.txt, one per line: name|breed|coat
static class PetStore
{
    static int added;

    public static void Add(string name, string breed, string coat)
    {
        new Dog(name, breed, coat, PetFile.NameColors[added % PetFile.NameColors.Length], PetFile.StartX(added)).Show();
        added++;
    }

    // false = first run or no pets (the picker should open)
    public static bool Load()
    {
        bool firstRun = !File.Exists(PetFile.FilePath);
        var lines = firstRun ? PetFile.Defaults : File.ReadAllLines(PetFile.FilePath);
        foreach (var p in PetFile.Parse(lines, Sprites.Breeds())) Add(p[0], p[1], p[2]);
        if (firstRun) Save();
        return !firstRun && Dog.All.Count > 0;
    }

    public static void Save()
    {
        var lines = new List<string>();
        foreach (var d in Dog.All) lines.Add(PetFile.Line(d.PetName, d.Breed, d.CoatId));
        Directory.CreateDirectory(PetFile.Folder);
        File.WriteAllLines(PetFile.FilePath, lines.ToArray());
    }
}
