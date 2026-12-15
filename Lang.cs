using System;
using System.Globalization;
using System.IO;

// Brazilian Portuguese or English; the choice is saved in %AppData%\DesktopAnimal\lang.txt
static class Lang
{
    static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopAnimal", "lang.txt");

    public static bool English = Read();

    public static string T(string pt, string en)
    {
        return English ? en : pt;
    }

    static bool Read()
    {
        if (File.Exists(FilePath)) return File.ReadAllText(FilePath).Trim() == "en";
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "pt";
    }

    public static void Choose(bool english)
    {
        English = english;
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, english ? "en" : "pt");
    }
}
