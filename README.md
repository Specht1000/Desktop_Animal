# Desktop Animal 🐶

Little dogs that live on your desktop (Windows, Mac and Linux): they walk, chase the mouse, sleep and stretch. The app is available in English and Brazilian Portuguese.

![CI](https://github.com/Specht1000/Desktop_Animal/actions/workflows/ci.yml/badge.svg)

Full documentation: [docs/documentation.pdf](docs/documentation.pdf).

## Running it

### Windows

All you need is Windows with .NET Framework 4 (already included in Windows 10/11). There is nothing to install.

1. Download or clone the repository.
2. Run `build.bat`.
3. Open `DesktopAnimal.exe`.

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

Type the pet's name (up to 12 characters) and click **Put on desktop**. You can add several. Each one can be renamed or removed from the list.

Your pets are saved in `pets.txt` (`%AppData%\DesktopAnimal` on Windows, `~/.config/DesktopAnimal` on Linux, `~/Library/Application Support/DesktopAnimal` on Mac) and come back next time.

## Playing

| Action | Reaction |
|---|---|
| Click | Shows the name with a heart |
| Drag and drop | Falls to the floor |
| Move the mouse nearby | Chases it |
| Move the mouse over a sleeping dog | Wakes up and stretches |

To quit: right-click the tray icon → **Quit**.

## Adding a breed

Put transparent PNGs in `res/dog/<breed>/`, facing right, named `<animation>_<number>.png` (numbering starts at 0), then build again. The breed shows up in the list on its own.

Required animations: `idle`, `blink`, `sit`, `walk`, `run`, `sleep` (at least 2 frames), `stretch`, `love`, `jump`, `fall`, `land`, `drag`.

To give the breed a proper name and more colors, add it to `app/shared/Coats.cs`. Recoloring only changes the warm tones (orange, beige, brown) of the drawing, or the grey tones for breeds marked `GrayFur`.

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
| `app/shared/` | Logic used by every system: behavior (`Brain.cs`), breeds and colors (`Coats.cs`), recoloring, saved pets, language |
| `app/windows/` | Native Windows app (Windows Forms), built by `build.bat` |
| `app/cross/` | Mac and Linux app (Avalonia) |
| `res/dog/<breed>/` | Sprites of each breed |
| `tests/` | Automated tests |
| `tools/` | Sprite sheet slicer |

Ideas and next steps are in [ROADMAP.md](ROADMAP.md) (Portuguese).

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
    Brain --> State
    Dog --> Sprites : loads frames
    Sprites --> Breed : recolors with
    Breed *-- Coat
    PickerForm --> Lang
    Program --> Lang
    Breed --> Lang
```
