using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

// window to choose language, animal, breed, color and name
class PickerWindow : Window
{
    readonly ComboBox language = Combo(), animal = Combo(), breedBox = Combo(), coatBox = Combo();
    readonly TextBox nameBox = new TextBox { Width = 200, MaxLength = 12 };
    readonly Image preview = new Image { Width = 222, Height = 175, Stretch = Stretch.Uniform };
    readonly ListBox petList = new ListBox { Width = 300, Height = 110 };
    readonly TextBlock languageLabel = FieldLabel(), animalLabel = FieldLabel(), breedLabel = FieldLabel(), coatLabel = FieldLabel(), nameLabel = FieldLabel(), listLabel = FieldLabel();
    readonly Button addButton = Button_(), renameButton = Button_(), removeButton = Button_();
    readonly System.Collections.Generic.List<string> breeds = Sprites.Breeds();
    bool filling; // ignores selection events while the lists are being rebuilt

    static ComboBox Combo() { return new ComboBox { Width = 200 }; }
    static TextBlock FieldLabel() { return new TextBlock { VerticalAlignment = VerticalAlignment.Center, Width = 90 }; }
    static Button Button_() { return new Button { HorizontalAlignment = HorizontalAlignment.Center }; }

    Breed SelectedBreed { get { return Breed.Get(breeds[breedBox.SelectedIndex]); } }
    string SelectedCoat { get { return SelectedBreed.Coats[coatBox.SelectedIndex].Id; } }

    public PickerWindow()
    {
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(14), Spacing = 6 };
        panel.Children.Add(Row(languageLabel, language));
        panel.Children.Add(Row(animalLabel, animal));
        panel.Children.Add(Row(breedLabel, breedBox));
        panel.Children.Add(Row(coatLabel, coatBox));
        panel.Children.Add(Row(nameLabel, nameBox));
        panel.Children.Add(preview);
        panel.Children.Add(addButton);
        listLabel.Width = double.NaN;
        listLabel.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(listLabel);
        panel.Children.Add(petList);
        panel.Children.Add(renameButton);
        panel.Children.Add(removeButton);
        Content = panel;

        language.ItemsSource = new[] { "Português (BR)", "English" };
        language.SelectedIndex = Lang.English ? 1 : 0;
        Translate();
        breedBox.SelectedIndex = breeds.IndexOf("shihtzu");
        FillCoats();

        language.SelectionChanged += (s, e) =>
        {
            Lang.Choose(language.SelectedIndex == 1);
            Translate();
        };
        breedBox.SelectionChanged += (s, e) =>
        {
            if (filling) return;
            petList.SelectedIndex = -1; // choosing a breed means a new pet
            FillCoats();
        };
        coatBox.SelectionChanged += (s, e) => { if (!filling) UpdatePreview(); };
        petList.SelectionChanged += (s, e) =>
        {
            // Enter renames the selected pet instead of adding another
            bool selected = petList.SelectedIndex >= 0;
            addButton.IsDefault = !selected;
            renameButton.IsDefault = selected;
            if (selected) nameBox.Text = DogWindow.All[petList.SelectedIndex].PetName;
        };
        addButton.IsDefault = true;
        addButton.Click += (s, e) =>
        {
            var name = PetFile.CleanName(nameBox.Text);
            if (name.Length == 0) name = SelectedBreed.Name;
            App.Add(name, breeds[breedBox.SelectedIndex], SelectedCoat);
            App.Save();
            nameBox.Text = "";
            RefreshList();
        };
        renameButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            var name = PetFile.CleanName(nameBox.Text);
            if (i < 0 || name.Length == 0) return;
            DogWindow.All[i].Rename(name);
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
        int breed = breedBox.SelectedIndex, coat = coatBox.SelectedIndex;
        Title = Lang.T("Escolher pet", "Choose a pet");
        languageLabel.Text = Lang.T("Idioma:", "Language:");
        animalLabel.Text = "Animal:";
        breedLabel.Text = Lang.T("Raça:", "Breed:");
        coatLabel.Text = Lang.T("Cor:", "Color:");
        nameLabel.Text = Lang.T("Nome:", "Name:");
        listLabel.Text = Lang.T("No desktop agora:", "On the desktop now:");
        addButton.Content = Lang.T("Colocar no desktop", "Put on desktop");
        renameButton.Content = Lang.T("Renomear selecionado", "Rename selected");
        removeButton.Content = Lang.T("Remover selecionado", "Remove selected");

        animal.ItemsSource = new[] { Lang.T("Cachorro", "Dog") };
        animal.SelectedIndex = 0;
        breedBox.ItemsSource = breeds.Select(id => Breed.Get(id).Name).ToList();
        if (breed >= 0)
        {
            breedBox.SelectedIndex = breed;
            coatBox.ItemsSource = SelectedBreed.Coats.Select(c => c.Name).ToList();
            coatBox.SelectedIndex = coat;
        }
        RefreshList();
        filling = false;
    }

    void FillCoats()
    {
        filling = true;
        coatBox.ItemsSource = SelectedBreed.Coats.Select(c => c.Name).ToList();
        coatBox.SelectedIndex = 0;
        filling = false;
        UpdatePreview();
    }

    void UpdatePreview()
    {
        preview.Source = Sprites.Load(breeds[breedBox.SelectedIndex], "idle", SelectedCoat)[0].ToBitmap();
    }

    public void RefreshList()
    {
        petList.ItemsSource = DogWindow.All.Select(d =>
        {
            var b = Breed.Get(d.Breed);
            return d.PetName + " (" + b.Name + ", " + b.Find(d.CoatId).Name + ")";
        }).ToList();
    }
}
