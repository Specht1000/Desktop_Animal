using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

// a coat color: how to repaint the colored fur (and, if needed, the white fur) of a drawing
class Coat
{
    public readonly string Id;
    public readonly string Pt;
    public readonly string En;
    public float H, S, L = -1;          // fur: target hue, saturation and lightness (L < 0 = as drawn)
    public float WhiteS, WhiteL = -1;   // white areas (WhiteL < 0 = untouched)
    public float DarkH, DarkS, DarkL = -1; // only for the dachshund's dark body
    public float Saddle = 1;            // multiplies the grey back of the yorkshire

    public Coat(string id, string pt, string en)
    {
        Id = id;
        Pt = pt;
        En = en;
    }

    public string Name { get { return Lang.T(Pt, En); } }

    // "#RRGGBB" (exactly) becomes a coat with that fur color; anything else is null
    public static Coat FromHex(string hex)
    {
        int rgb;
        if (hex == null || hex.Length != 7 || hex[0] != '#') return null;
        if (!int.TryParse(hex.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb)) return null;
        var color = Color.FromArgb(255, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
        var id = "#" + rgb.ToString("X6");
        return new Coat(id, id, id) { H = color.GetHue(), S = color.GetSaturation(), L = color.GetBrightness() };
    }

    static readonly string[] FurTones = { "#1A1A1A", "#3B2A20", "#5A3A22", "#7B4F2B", "#9C6B3A", "#B98B52", "#D2AE76", "#E8CFA0", "#F5E6C8", "#808080", "#B0B0B0", "#FFFFFF" };

    // 5 rows of 12 colors for a picker: fur tones, then 12 hues at 4 lightnesses
    public static string[] Swatches()
    {
        var l = new List<string>(FurTones);
        foreach (float light in new[] { 0.30f, 0.45f, 0.60f, 0.78f })
            for (int hue = 0; hue < 360; hue += 30)
            {
                var c = Recolor.FromHsl(hue, 0.65f, light);
                l.Add("#" + (c.R << 16 | c.G << 8 | c.B).ToString("X6"));
            }
        return l.ToArray();
    }
}

class Breed
{
    public string Pt, En;
    public int Height = 90;   // standing height on screen in pixels: real size, compressed so small dogs stay visible
    public float Fur;         // average fur lightness in the drawing
    public float White = 2;   // lightness from which fur counts as white (2 = no white areas)
    public float Dark;        // below this it is the second tone (0 = none)
    public bool GrayFur;      // the drawing has grey/black fur instead of warm tones
    public bool Brachy;       // flat-faced breed

    // How lively the breed is, 0.7 (smallest) to 1.2 (largest), from body size (Height is the real size, compressed):
    // pet dogs are more active the bigger the breed (Frontiers in Veterinary Science 2025, 28,562 dogs).
    // A gentle tilt only: breed explains about 9% of the behavior of a single dog (Morrill et al., Science 2022).
    public float Energy { get { return 0.7f + 0.5f * Math.Max(0, Math.Min(1, (Height - 62) / 64f)); } }

    // How often it rests: flat-faced dogs spend more time asleep (Brain Structure and Function 2023, 92 dogs, EEG),
    // and lively dogs rest less. See README, "How the breeds behave".
    public float Sleepiness { get { return (Brachy ? 1.4f : 1f) / Energy; } }
    public Coat[] Coats;      // the first one is the drawing as is

    public string Name { get { return Lang.T(Pt, En); } }

    public Coat Find(string id)
    {
        foreach (var c in Coats)
            if (c.Id == id || c.Pt == id) return c; // older saves stored the Portuguese name
        return Coat.FromHex(id) ?? Coats[0];
    }

    static readonly Dictionary<string, Breed> Known = new Dictionary<string, Breed>
    {
        { "shihtzu", new Breed { Brachy = true, Height = 80, Pt = "Shih Tzu", En = "Shih Tzu", Fur = 0.48f, White = 0.76f, Coats = new[] {
            new Coat("gold_white", "Dourado e branco", "Gold & white"),
            new Coat("black_white", "Preto e branco", "Black & white") { H = 25, S = 0.08f, L = 0.17f },
            new Coat("liver_white", "Chocolate e branco", "Liver & white") { H = 18, S = 0.45f, L = 0.27f },
            new Coat("grey_white", "Cinza e branco", "Grey & white") { H = 30, S = 0.06f, L = 0.45f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.08f, L = 0.20f, WhiteS = 0.05f, WhiteL = 0.34f },
            new Coat("white", "Branco", "White") { H = 36, S = 0.35f, L = 0.86f, WhiteS = 0.25f, WhiteL = 0.94f },
        } } },
        { "pug", new Breed { Brachy = true, Height = 84, Pt = "Pug", En = "Pug", Fur = 0.70f, Coats = new[] {
            new Coat("fawn", "Abricó", "Fawn"),
            new Coat("black", "Preto", "Black") { H = 25, S = 0.07f, L = 0.19f },
            new Coat("silver", "Prata", "Silver") { H = 35, S = 0.10f, L = 0.69f },
        } } },
        { "golden", new Breed { Height = 120, Pt = "Golden Retriever", En = "Golden Retriever", Fur = 0.66f, Coats = new[] {
            new Coat("golden", "Dourado", "Golden"),
            new Coat("cream", "Creme", "Cream") { H = 37, S = 0.62f, L = 0.81f },
            new Coat("red_golden", "Dourado avermelhado", "Red golden") { H = 22, S = 0.66f, L = 0.45f },
        } } },
        { "corgi", new Breed { Height = 82, Pt = "Corgi", En = "Corgi", Fur = 0.55f, White = 0.78f, Coats = new[] {
            new Coat("red_white", "Vermelho e branco", "Red & white"),
            new Coat("fawn_white", "Fulvo e branco", "Fawn & white") { H = 33, S = 0.60f, L = 0.67f },
            new Coat("sable", "Sable", "Sable") { H = 22, S = 0.52f, L = 0.34f },
            new Coat("black_white", "Preto e branco", "Black & white") { H = 25, S = 0.08f, L = 0.17f },
        } } },
        { "husky", new Breed { Height = 118, Pt = "Husky Siberiano", En = "Siberian Husky", Fur = 0.33f, White = 0.74f, GrayFur = true, Coats = new[] {
            new Coat("black_white", "Preto e branco", "Black & white"),
            new Coat("grey_white", "Cinza e branco", "Grey & white") { H = 30, S = 0.05f, L = 0.52f },
            new Coat("red_white", "Vermelho e branco", "Red & white") { H = 22, S = 0.60f, L = 0.45f },
            new Coat("brown_white", "Marrom e branco", "Brown & white") { H = 20, S = 0.38f, L = 0.28f },
            new Coat("white", "Branco", "White") { H = 36, S = 0.25f, L = 0.90f },
        } } },
        { "frenchbulldog", new Breed { Brachy = true, Height = 82, Pt = "Buldogue Francês", En = "French Bulldog", Fur = 0.76f, Coats = new[] {
            new Coat("fawn", "Fulvo", "Fawn"),
            new Coat("cream", "Creme", "Cream") { H = 37, S = 0.55f, L = 0.87f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.07f, L = 0.19f },
            new Coat("blue", "Azul (cinza)", "Blue (grey)") { H = 30, S = 0.04f, L = 0.45f },
            new Coat("chocolate", "Chocolate", "Chocolate") { H = 20, S = 0.42f, L = 0.33f },
        } } },
        { "yorkshire", new Breed { Height = 66, Pt = "Yorkshire", En = "Yorkshire Terrier", Fur = 0.58f, Coats = new[] {
            new Coat("blue_tan", "Azul e castanho", "Blue & tan"),
            new Coat("black_tan", "Preto e castanho", "Black & tan") { Saddle = 0.5f },
            new Coat("blue_gold", "Azul e dourado", "Blue & gold") { H = 40, S = 0.72f, L = 0.69f },
            new Coat("black_gold", "Preto e dourado", "Black & gold") { H = 40, S = 0.72f, L = 0.69f, Saddle = 0.5f },
        } } },
        { "englishbulldog", new Breed { Brachy = true, Height = 90, Pt = "Buldogue Inglês", En = "English Bulldog", Fur = 0.52f, White = 0.82f, Coats = new[] {
            new Coat("tan_white", "Castanho e branco", "Tan & white"),
            new Coat("red_white", "Vermelho e branco", "Red & white") { H = 17, S = 0.62f, L = 0.38f },
            new Coat("fawn_white", "Fulvo e branco", "Fawn & white") { H = 34, S = 0.55f, L = 0.68f },
            new Coat("white", "Branco", "White") { H = 36, S = 0.30f, L = 0.88f },
        } } },
        { "germanshepherd", new Breed { Height = 126, Pt = "Pastor Alemão", En = "German Shepherd", Fur = 0.55f, Coats = new[] {
            new Coat("black_tan", "Preto e castanho", "Black & tan"),
            new Coat("black_red", "Preto e vermelho", "Black & red") { H = 18, S = 0.68f, L = 0.40f },
            new Coat("sable", "Cinza-lobo", "Sable") { H = 30, S = 0.16f, L = 0.46f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.06f, L = 0.19f, Saddle = 0.85f },
        } } },
        { "shiba", new Breed { Height = 96, Pt = "Shiba Inu", En = "Shiba Inu", Fur = 0.60f, White = 0.80f, Coats = new[] {
            new Coat("red", "Vermelho", "Red"),
            new Coat("black_tan", "Preto e castanho", "Black & tan") { H = 25, S = 0.08f, L = 0.18f },
            new Coat("sesame", "Sésamo", "Sesame") { H = 20, S = 0.45f, L = 0.38f },
            new Coat("cream", "Creme", "Cream") { H = 37, S = 0.55f, L = 0.83f },
        } } },
        { "pitbull", new Breed { Height = 106, Pt = "Pitbull", En = "Pit Bull", Fur = 0.38f, White = 0.78f, GrayFur = true, Coats = new[] {
            new Coat("blue", "Azul (cinza)", "Blue (grey)"),
            new Coat("black", "Preto", "Black") { H = 25, S = 0.05f, L = 0.17f },
            new Coat("tan", "Caramelo", "Tan") { H = 28, S = 0.55f, L = 0.52f },
            new Coat("chocolate", "Chocolate", "Chocolate") { H = 18, S = 0.42f, L = 0.30f },
            new Coat("white", "Branco", "White") { H = 36, S = 0.25f, L = 0.86f },
        } } },
        { "beagle", new Breed { Height = 90, Pt = "Beagle", En = "Beagle", Fur = 0.55f, White = 0.80f, Coats = new[] {
            new Coat("tricolor", "Tricolor", "Tricolor"),
            new Coat("red_tricolor", "Tricolor avermelhado", "Red tricolor") { H = 18, S = 0.68f, L = 0.42f },
            new Coat("light_tricolor", "Tricolor claro", "Light tricolor") { H = 36, S = 0.62f, L = 0.66f },
        } } },
        { "pinscher", new Breed { Height = 70, Pt = "Pinscher", En = "Miniature Pinscher", Fur = 0.65f, Coats = new[] {
            new Coat("black_tan", "Preto e canela", "Black & tan"),
            new Coat("black_gold", "Preto e dourado", "Black & gold") { H = 40, S = 0.7f, L = 0.7f },
            new Coat("black_red", "Preto e vermelho", "Black & red") { H = 16, S = 0.7f, L = 0.44f },
        } } },
        { "chihuahua", new Breed { Height = 62, Pt = "Chihuahua", En = "Chihuahua", Fur = 0.58f, Coats = new[] {
            new Coat("golden", "Dourado", "Golden"),
            new Coat("cream", "Creme", "Cream") { H = 36, S = 0.6f, L = 0.8f },
            new Coat("chocolate", "Chocolate", "Chocolate") { H = 19, S = 0.48f, L = 0.32f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.06f, L = 0.19f },
        } } },
        { "chowchow", new Breed { Height = 100, Pt = "Chow Chow", En = "Chow Chow", Fur = 0.60f, Coats = new[] {
            new Coat("red", "Vermelho", "Red"),
            new Coat("cream", "Creme", "Cream") { H = 37, S = 0.58f, L = 0.82f },
            new Coat("cinnamon", "Canela", "Cinnamon") { H = 20, S = 0.5f, L = 0.44f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.05f, L = 0.2f },
            new Coat("blue", "Azul (cinza)", "Blue (grey)") { H = 30, S = 0.05f, L = 0.46f },
        } } },
        { "labrador", new Breed { Height = 116, Pt = "Labrador", En = "Labrador Retriever", Fur = 0.80f, Coats = new[] {
            new Coat("yellow", "Amarelo", "Yellow"),
            new Coat("chocolate", "Chocolate", "Chocolate") { H = 20, S = 0.46f, L = 0.29f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.05f, L = 0.17f },
            new Coat("fox_red", "Vermelho", "Fox red") { H = 23, S = 0.62f, L = 0.52f },
        } } },
        { "rottweiler", new Breed { Height = 122, Pt = "Rottweiler", En = "Rottweiler", Fur = 0.48f, Coats = new[] {
            new Coat("black_tan", "Preto e castanho", "Black & tan"),
            new Coat("black_mahogany", "Preto e mogno", "Black & mahogany") { H = 15, S = 0.68f, L = 0.34f },
        } } },
        { "caramelo", new Breed { Height = 98, Pt = "Vira-lata Caramelo", En = "Caramel Mutt", Fur = 0.58f, Coats = new[] {
            new Coat("caramel", "Caramelo", "Caramel"),
            new Coat("light_caramel", "Caramelo claro", "Light caramel") { H = 34, S = 0.66f, L = 0.71f },
            new Coat("dark_caramel", "Caramelo escuro", "Dark caramel") { H = 22, S = 0.55f, L = 0.4f },
            new Coat("black", "Preto", "Black") { H = 25, S = 0.06f, L = 0.2f },
        } } },
        { "dachshund", new Breed { Height = 70, Pt = "Salsicha", En = "Dachshund", Fur = 0.48f, Dark = 0.33f, Coats = new[] {
            new Coat("chocolate_tan", "Chocolate e canela", "Chocolate & tan"),
            new Coat("black_tan", "Preto e canela", "Black & tan") { DarkH = 20, DarkS = 0.08f, DarkL = 0.11f },
            new Coat("red", "Vermelho", "Red") { H = 22, S = 0.72f, L = 0.50f, DarkH = 17, DarkS = 0.68f, DarkL = 0.36f },
            new Coat("cream", "Creme", "Cream") { H = 36, S = 0.62f, L = 0.79f, DarkH = 34, DarkS = 0.55f, DarkL = 0.69f },
        } } },
    };

    // a new breed (just PNGs in res/) shows up with the drawn color
    public static Breed Get(string id)
    {
        Breed b;
        if (!Known.TryGetValue(id, out b))
            Known[id] = b = new Breed { Pt = id, En = id, Coats = new[] { new Coat("default", "Padrão", "Default") } };
        return b;
    }
}
