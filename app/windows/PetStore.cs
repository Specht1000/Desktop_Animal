using System.Collections.Generic;
using System.IO;

// pets saved in %AppData%\DesktopAnimal\pets.txt, one per line: name|breed|coat
static class PetStore
{
    static int added;

    public static void Add(string name, string breed, string coat, string hat = "")
    {
        new Dog(name, breed, coat, hat, PetFile.NameColors[added % PetFile.NameColors.Length], PetFile.StartX(added)).Show();
        added++;
    }

    // gives the pet at index i a new name and hat, keeping its place on the screen and in the list
    public static void Replace(int i, string name, string hat)
    {
        var old = Dog.All[i];
        var dog = new Dog(name, old.Breed, old.CoatId, hat, old.NameColor, 0);
        Dog.All.Remove(dog); // a new dog is added at the end
        Dog.All.Insert(i, dog);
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
        return !firstRun && Dog.All.Count > 0;
    }

    public static void Save()
    {
        var lines = new List<string>();
        foreach (var d in Dog.All) lines.Add(PetFile.Line(d.PetName, d.Breed, d.CoatId, d.HatId));
        Directory.CreateDirectory(PetFile.Folder);
        File.WriteAllLines(PetFile.FilePath, lines.ToArray());
    }
}
