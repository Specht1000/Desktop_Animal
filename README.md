# Desktop Animal 🐶

Little dogs that live on your desktop (Windows, Mac and Linux): they walk, chase the mouse, sleep and stretch. The app is available in English, Brazilian Portuguese, Spanish, French, German and Italian.

![CI](https://github.com/Specht1000/Desktop_Animal/actions/workflows/ci.yml/badge.svg)

User guide: [docs/USER_GUIDE.pdf](docs/USER_GUIDE.pdf). Full documentation: [docs/documentation.pdf](docs/documentation.pdf).

## Running it

### Windows

All you need is Windows with .NET Framework 4 (already included in Windows 10/11).

1. Download or clone the repository.
2. Run `build.bat`. It creates `DesktopAnimal.exe` (runs by itself, nothing to install) and `DesktopAnimalSetup.exe` (the installer).
3. To install, open `DesktopAnimalSetup.exe`, choose whether you want a desktop shortcut, a Start menu shortcut and to start with Windows, and click **Install**. No administrator needed (it installs to `%LocalAppData%\Programs\DesktopAnimal`). To remove it, use Windows Settings → Apps.

On the first run, Simba (Shih Tzu) and Luke (Pug) show up along with the picker window.

### Mac and Linux

These use a second front-end (Avalonia) with the same dogs and behavior. With the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0):

```sh
dotnet run --project app/cross -c Release
```

To build a single file that runs without the SDK, pick `linux-x64`, `osx-arm64` (Apple chips) or `osx-x64`:

```sh
dotnet publish app/cross -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out
```

The CI workflow also builds these files (see the artifacts of a run in the Actions tab). On a downloaded file run `chmod +x DesktopAnimal`; on a Mac, which blocks unsigned programs, also run `xattr -d com.apple.quarantine DesktopAnimal`.

Differences from Windows:

- Right-click a dog to open the picker (some Linux desktops have no tray icon).
- On Linux the empty area around a dog also catches clicks, and transparency needs a compositor (present in common desktops).
- Under Wayland the app runs through XWayland and may not see the mouse outside its own windows, so the dogs may not chase it.

## Choosing a pet

Double-click the tray icon (next to the clock), or right-click it and select **Choose pet...**.

| Breed | Colors |
|---|---|
| Shih Tzu | Gold & white, Black & white, Liver & white, Grey & white, Black, White |
| Pug | Fawn, Black, Silver |
| Golden Retriever | Golden, Cream, Red golden |
| Corgi | Red & white, Fawn & white, Sable, Black & white |
| Siberian Husky | Black & white, Grey & white, Red & white, Brown & white, White |
| French Bulldog | Fawn, Cream, Black, Blue (grey), Chocolate |
| Yorkshire Terrier | Blue & tan, Black & tan, Blue & gold, Black & gold |
| English Bulldog | Tan & white, Red & white, Fawn & white, White |
| German Shepherd | Black & tan, Black & red, Sable, Black |
| Shiba Inu | Red, Black & tan, Sesame, Cream |
| Pit Bull | Blue (grey), Black, Tan, Chocolate, White |
| Beagle | Tricolor, Red tricolor, Light tricolor |
| Miniature Pinscher | Black & tan, Black & gold, Black & red |
| Chihuahua | Golden, Cream, Chocolate, Black |
| Chow Chow | Red, Cream, Cinnamon, Black, Blue (grey) |
| Labrador Retriever | Yellow, Chocolate, Black, Fox red |
| Rottweiler | Black & tan, Black & mahogany |
| Caramel Mutt | Caramel, Light caramel, Dark caramel, Black |
| Dachshund | Chocolate & tan, Black & tan, Red, Cream |

The last entry of the color list is **Custom color**: type a hex code (`#RRGGBB`) or click one of the 60 colors of the grid. Any color works with every breed.

Pick a hat (party hat, top hat, crown, Santa hat or straw hat), type the pet's name (up to 12 characters) and click **Put on desktop**. You can add several (up to 12). Select a pet in the list to change its name or hat with **Update selected** (or remove it).

Your pets are saved in `pets.txt` (`%AppData%\DesktopAnimal` on Windows, `~/.config/DesktopAnimal` on Linux, `~/Library/Application Support/DesktopAnimal` on Mac) and come back next time.

## Playing

| Action | Reaction |
|---|---|
| Click | Shows the name with a heart |
| Drag and drop | Falls to the floor |
| Move the mouse nearby | Chases it |
| Walk to the edge of a screen | With two or more screens side by side, it walks over to the next one |
| Move the mouse over a sleeping dog | Wakes up and stretches |
| Tray icon → **Give a treat** | A treat falls; the nearest dog runs to it, eats it and shows its name with a heart |
| Tray icon → **Fill the food bowl** / **Fill the water bowl** | A bowl drops and stays on the floor with 5 servings (click again to refill it). Now and then a hungry or thirsty dog walks over, sits there and takes one serving; the bowl empties as it goes. **Put the bowls away** removes them |
| Tray icon → **Throw a ball** | A ball bounces and rolls; the dogs chase it and jump to catch it |

To quit: right-click the tray icon → **Quit**.

Pets are saved as `name|breed|coat` lines, with a fourth `|hat` field when the pet wears a hat. The coat is a color name or a hex code such as `#3366CC`.

## How the breeds behave

Left alone, each breed picks what to do with slightly different odds, based on two findings from studies of pet dogs:

- **Bigger dogs are more active.** In 28,562 dogs wearing activity monitors, activity went up with breed size ([Frontiers in Veterinary Science, 2025](https://www.frontiersin.org/journals/veterinary-science/articles/10.3389/fvets.2025.1572794/pdf)). So a German Shepherd walks and runs more than a Chihuahua. Size is read from the breed height in `app/shared/Coats.cs`, and it moves the odds between 0.7× (smallest) and 1.2× (largest).
- **Flat-faced dogs spend more time asleep.** In an EEG study of 92 dogs, short-skulled breeds slept more ([Brain Structure and Function, 2023](https://link.springer.com/article/10.1007/s00429-023-02706-y)); the authors link it to breathing problems that make the sleep poor. Shih Tzu, Pug, French Bulldog and English Bulldog get 1.4× more sleep (and sitting) on top of the size effect.

Result, for each pick of a new activity: a Shih Tzu sleeps about 16% of the time and a German Shepherd about 8%; a Shih Tzu walks or runs 31% and a German Shepherd 45%.

This is only a gentle tilt. Breed explains about 9% of the behavior of a single dog ([Morrill et al., Science, 2022](https://pubmed.ncbi.nlm.nih.gov/35482869/)), so every dog still does everything; it just does some things more often. Both studies measure averages of many dogs, not each breed on its own, so the per-breed numbers are an estimate from size and skull shape, not a measurement of that breed.

## Adding a breed

Put transparent PNGs in `res/dog/<breed>/`, facing right, named `<animation>_<number>.png` (numbering starts at 0), then build again. The breed shows up in the list on its own.

Required animations: `idle`, `blink`, `sit`, `walk`, `run`, `sleep` (at least 2 frames), `stretch`, `love`, `jump`, `fall`, `land`, `drag`.

To give the breed a proper name and more colors, add it to `app/shared/Coats.cs` (set `Brachy = true` if it is a flat-faced breed, and `Height` also sets how lively it is). Recoloring only changes the warm tones (orange, beige, brown) of the drawing, or the grey tones for breeds marked `GrayFur`.

To cut a sprite sheet (8 columns × 6 rows, transparent background), put it in `tools/sheets/`, register the breed in `tools/Slicer.cs` and run from the project root:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /out:tools\Slicer.exe tools\Slicer.cs
tools\Slicer.exe
```

## Tests

```sh
dotnet test tests
```

They cover the sprites of every breed, the colors (compared with a reference taken from the Windows app), the saved pets and the behavior of a dog. `tests/linux.sh <folder>` also starts the app on a virtual screen and saves screenshots. GitHub Actions runs the tests on Windows, Linux and macOS.

## Project layout

| Path | Contents |
|---|---|
| `app/shared/` | Logic used by every system: behavior (`Brain.cs`), breeds and colors (`Coats.cs`), recoloring, hats (`Accessories.cs`), treats and ball (`Toy.cs`), saved pets, language |
| `app/windows/` | Native Windows app (Windows Forms), built by `build.bat` |
| `app/setup/` | Windows installer and uninstaller (`Setup.cs`) |
| `app/cross/` | Mac and Linux app (Avalonia) |
| `res/dog/<breed>/` | Sprites of each breed |
| `tests/` | Automated tests |
| `tools/` | Sprite sheet slicer, icon generator (`MakeIcon.ps1`) |

Breed and color names are translated into all six languages. Ideas and next steps are in [ROADMAP.md](ROADMAP.md) (Portuguese).

## Class diagram

Windows app. In the Mac and Linux app, `DogWindow`, `PickerWindow` and `App` take the places of `Dog`, `PickerForm` and `Program` over the same `Brain`, `Breed` and `Lang`.

```mermaid
classDiagram
    direction LR

    class Program {
        <<static>>
        -PickerForm picker
        +Main()
        -OpenPicker()
    }
    class PickerForm {
        -AddPet()
        -UpdatePreview()
        -RefreshList()
        -Translate()
    }
    class Dog {
        +List~Dog~ All$
        +string PetName
        +string Breed
        +string CoatId
        -Brain brain
        +Tick()
        +Remove()
        -Render()
    }
    class Brain {
        +State State
        +float X
        +float Y
        +Tick(cursor, area)
        +Press()
        +Move()
        +Release()
        -PickNext()
        -Animate()
    }
    class State {
        <<enumeration>>
        Idle
        Blink
        Sit
        Walk
        Run
        Sleep
        Stretch
        Love
        Jump
        Fall
        Land
        Drag
    }
    class PetStore {
        <<static>>
        +Add(name, breed, coat)
        +Load() bool
        +Save()
    }
    class Sprites {
        <<static>>
        +Breeds() List~string~
        +Load(breed, anim, coat) Bitmap[]
    }
    class Breed {
        +Coat[] Coats
        +Get(id)$ Breed
        +Find(coatId) Coat
    }
    class Coat {
        +string Id
        +string Name
    }
    class Toy {
        +ToyKind Kind
        +Tick(area)
        +Nearest(x)$ Toy
    }
    class Accessories {
        <<static>>
        +Hat[] Hats$
        +Anchor(pixels) head
    }
    class Lang {
        <<static>>
        +bool English
        +T(pt, en) string
        +Choose(english)
    }

    Form <|-- Dog
    Form <|-- PickerForm
    Program --> PetStore : loads pets
    Program --> PickerForm : opens
    Program --> Dog : ticks every 40 ms
    PickerForm --> PetStore : adds, saves
    PickerForm --> Dog : renames, removes
    PickerForm --> Sprites : preview
    PetStore --> Dog : creates
    Dog *-- Brain
    Brain --> Toy : runs to
    Dog --> Accessories : hat
    Brain --> State
    Dog --> Sprites : loads frames
    Sprites --> Breed : recolors with
    Breed *-- Coat
    PickerForm --> Lang
    Program --> Lang
    Breed --> Lang
```
