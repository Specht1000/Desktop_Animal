using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

// window to choose language, animal, breed, color, hat and name
class PickerWindow : Window
{
    readonly ComboBox language = Combo(), animal = Combo(), breedBox = Combo(), coatBox = Combo(), hatBox = Combo();
    readonly TextBox nameBox = new TextBox { Width = 200, MaxLength = 12 };
    readonly TextBox hexBox = new TextBox { Width = 200, MaxLength = 7, Text = "#C98A4B" };
    readonly WrapPanel swatches = new WrapPanel { Width = 300 };
    readonly Image preview = new Image { Width = 222, Height = 175, Stretch = Stretch.Uniform };
    readonly ListBox petList = new ListBox { Width = 300, Height = 110 };
    readonly TextBlock languageLabel = FieldLabel(), animalLabel = FieldLabel(), breedLabel = FieldLabel(), coatLabel = FieldLabel(), hexLabel = FieldLabel(), hatLabel = FieldLabel(), nameLabel = FieldLabel(), listLabel = FieldLabel();
    readonly Button addButton = Button_(), renameButton = Button_(), removeButton = Button_();
    readonly System.Collections.Generic.List<string> breeds = Sprites.Breeds();
    StackPanel hexRow;
    bool filling; // ignores selection events while the lists are being rebuilt

    static ComboBox Combo() { return new ComboBox { Width = 200 }; }
    static TextBlock FieldLabel() { return new TextBlock { VerticalAlignment = VerticalAlignment.Center, Width = 90 }; }
    static Button Button_() { return new Button { HorizontalAlignment = HorizontalAlignment.Center }; }

    Breed SelectedBreed { get { return Breed.Get(breeds[breedBox.SelectedIndex]); } }

    bool CustomSelected { get { return coatBox.SelectedIndex == SelectedBreed.Coats.Length; } }

    // the last entry of the color list is "custom color": the hex code typed (or clicked in the grid)
    string SelectedCoat
    {
        get
        {
            var coats = SelectedBreed.Coats;
            if (!CustomSelected) return coats[Math.Max(0, coatBox.SelectedIndex)].Id;
            var custom = Coat.FromHex((hexBox.Text ?? "").Trim());
            return custom == null ? coats[0].Id : custom.Id;
        }
    }

    string SelectedHat { get { return hatBox.SelectedIndex <= 0 ? "" : Accessories.Hats[hatBox.SelectedIndex - 1].Id; } }

    public PickerWindow()
    {
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        foreach (var hex in Coat.Swatches())
        {
            var swatch = new Button { Width = 24, Height = 24, Margin = new Thickness(1), Padding = new Thickness(0), Background = new SolidColorBrush(Color.Parse(hex)), Tag = hex };
            swatch.Click += (s, e) => hexBox.Text = (string)((Button)s).Tag;
            swatches.Children.Add(swatch);
        }

        var panel = new StackPanel { Margin = new Thickness(14), Spacing = 6 };
        panel.Children.Add(Row(languageLabel, language));
        panel.Children.Add(Row(animalLabel, animal));
        panel.Children.Add(Row(breedLabel, breedBox));
        panel.Children.Add(Row(coatLabel, coatBox));
        hexRow = Row(hexLabel, hexBox);
        panel.Children.Add(hexRow);
        panel.Children.Add(swatches);
        panel.Children.Add(Row(hatLabel, hatBox));
        panel.Children.Add(Row(nameLabel, nameBox));
        panel.Children.Add(preview);
        panel.Children.Add(addButton);
        listLabel.Width = double.NaN;
        listLabel.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(listLabel);
        panel.Children.Add(petList);
        panel.Children.Add(renameButton);
        panel.Children.Add(removeButton);
        Content = new ScrollViewer { Content = panel }; // small screens: scroll instead of cutting
        var screen = Screens.Primary;
        if (screen != null) MaxHeight = screen.WorkingArea.Height / DesktopScaling - 20;

        language.ItemsSource = Lang.Names;
        language.SelectedIndex = Array.IndexOf(Lang.Codes, Lang.Code);
        Translate();
        breedBox.SelectedIndex = breeds.IndexOf("shihtzu");
        FillCoats();

        language.SelectionChanged += (s, e) =>
        {
            if (filling || language.SelectedIndex < 0) return;
            Lang.Choose(Lang.Codes[language.SelectedIndex]);
            Translate();
        };
        breedBox.SelectionChanged += (s, e) =>
        {
            if (filling) return;
            petList.SelectedIndex = -1; // choosing a breed means a new pet
            FillCoats();
        };
        coatBox.SelectionChanged += (s, e) =>
        {
            if (filling || coatBox.SelectedIndex < 0) return;
            ShowCustom();
            UpdatePreview();
        };
        hexBox.TextChanged += (s, e) =>
        {
            if (!filling && coatBox.SelectedIndex >= 0 && CustomSelected) UpdatePreview();
        };
        petList.SelectionChanged += (s, e) =>
        {
            // Enter updates the selected pet instead of adding another
            bool selected = petList.SelectedIndex >= 0;
            addButton.IsDefault = !selected;
            renameButton.IsDefault = selected;
            if (!selected) return;
            var dog = DogWindow.All[petList.SelectedIndex];
            nameBox.Text = dog.PetName;
            hatBox.SelectedIndex = Array.FindIndex(Accessories.Hats, h => h.Id == dog.HatId) + 1;
        };
        addButton.IsDefault = true;
        addButton.Click += (s, e) =>
        {
            if (DogWindow.All.Count >= PetFile.MaxPets) return;
            var name = PetFile.CleanName(nameBox.Text);
            if (name.Length == 0) name = SelectedBreed.Name;
            App.Add(name, breeds[breedBox.SelectedIndex], SelectedCoat, SelectedHat);
            App.Save();
            nameBox.Text = "";
            RefreshList();
        };
        renameButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            var name = PetFile.CleanName(nameBox.Text);
            if (i < 0 || name.Length == 0) return;
            App.Replace(i, name, SelectedHat);
            App.Save();
            RefreshList();
            petList.SelectedIndex = i;
        };
        removeButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            if (i < 0) return;
            DogWindow.All[i].Remove();
            App.Save();
            RefreshList();
        };
    }

    static StackPanel Row(Control label, Control field)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(label);
        row.Children.Add(field);
        return row;
    }

    // (re)writes every text in the current language, keeping the selection
    void Translate()
    {
        filling = true;
        int breed = breedBox.SelectedIndex, coat = coatBox.SelectedIndex, hatIndex = Math.Max(0, hatBox.SelectedIndex);
        Title = Lang.T("Escolher pet", "Choose a pet");
        languageLabel.Text = Lang.T("Idioma:", "Language:");
        animalLabel.Text = Lang.T("Animal:", "Animal:");
        breedLabel.Text = Lang.T("Raça:", "Breed:");
        coatLabel.Text = Lang.T("Cor:", "Color:");
        hexLabel.Text = Lang.T("Código hex:", "Hex code:");
        hatLabel.Text = Lang.T("Chapéu:", "Hat:");
        nameLabel.Text = Lang.T("Nome:", "Name:");
        listLabel.Text = Lang.T("No desktop agora:", "On the desktop now:");
        addButton.Content = Lang.T("Colocar no desktop", "Put on desktop");
        renameButton.Content = Lang.T("Atualizar selecionado", "Update selected");
        removeButton.Content = Lang.T("Remover selecionado", "Remove selected");

        animal.ItemsSource = new[] { Lang.T("Cachorro", "Dog") };
        animal.SelectedIndex = 0;
        hatBox.ItemsSource = new[] { Lang.T("Sem chapéu", "No hat") }.Concat(Accessories.Hats.Select(h => h.Name)).ToList();
        hatBox.SelectedIndex = hatIndex;
        breedBox.ItemsSource = breeds.Select(id => Breed.Get(id).Name).ToList();
        if (breed >= 0)
        {
            breedBox.SelectedIndex = breed;
            coatBox.ItemsSource = CoatNames();
            coatBox.SelectedIndex = coat;
        }
        RefreshList();
        filling = false;
    }

    System.Collections.Generic.List<string> CoatNames()
    {
        return SelectedBreed.Coats.Select(c => c.Name).Concat(new[] { Lang.T("Cor personalizada", "Custom color") }).ToList();
    }

    void FillCoats()
    {
        filling = true;
        coatBox.ItemsSource = CoatNames();
        coatBox.SelectedIndex = 0;
        filling = false;
        ShowCustom();
        UpdatePreview();
    }

    void ShowCustom()
    {
        hexRow.IsVisible = swatches.IsVisible = CustomSelected;
    }

    void UpdatePreview()
    {
        preview.Source = Sprites.Load(breeds[breedBox.SelectedIndex], "idle", SelectedCoat)[0].ToBitmap();
    }

    public void RefreshList()
    {
        bool full = DogWindow.All.Count >= PetFile.MaxPets;
        addButton.IsEnabled = !full;
        addButton.Content = full ? string.Format(Lang.T("Limite de pets atingido ({0})", "Pet limit reached ({0})"), PetFile.MaxPets) : Lang.T("Colocar no desktop", "Put on desktop");
        petList.ItemsSource = DogWindow.All.Select(d =>
        {
            var b = Breed.Get(d.Breed);
            return d.PetName + " (" + b.Name + ", " + b.Find(d.CoatId).Name + ")";
        }).ToList();
    }
}
