using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// window to choose language, animal, breed, color and name
class PickerForm : Form
{
    readonly ComboBox language = Combo(), animal = Combo(), breedBox = Combo(), coatBox = Combo();
    readonly TextBox nameBox = new TextBox { Width = 180, MaxLength = 12 };
    readonly PictureBox preview = new PictureBox { Size = new Size(222, 175), SizeMode = PictureBoxSizeMode.Zoom };
    readonly ListBox petList = new ListBox { Width = 290, Height = 90 };
    readonly Label languageLabel = FieldLabel(), animalLabel = FieldLabel(), breedLabel = FieldLabel(), coatLabel = FieldLabel(), nameLabel = FieldLabel(), listLabel = FieldLabel();
    readonly Button addButton = new Button { AutoSize = true }, renameButton = new Button { AutoSize = true }, removeButton = new Button { AutoSize = true };
    readonly List<string> breeds = Sprites.Breeds();
    bool filling; // ignores selection events while the lists are being rebuilt

    static ComboBox Combo()
    {
        return new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    }

    static Label FieldLabel()
    {
        return new Label { AutoSize = true, Anchor = AnchorStyles.Left };
    }

    Breed SelectedBreed { get { return Breed.Get(breeds[breedBox.SelectedIndex]); } }

    string SelectedCoat { get { return SelectedBreed.Coats[coatBox.SelectedIndex].Id; } }

    public PickerForm()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(12) };
        AddRow(table, languageLabel, language);
        AddRow(table, animalLabel, animal);
        AddRow(table, breedLabel, breedBox);
        AddRow(table, coatLabel, coatBox);
        AddRow(table, nameLabel, nameBox);
        AddWide(table, preview);
        AddWide(table, addButton);
        AddWide(table, listLabel);
        AddWide(table, petList);
        AddWide(table, renameButton);
        AddWide(table, removeButton);
        Controls.Add(table);

        language.Items.AddRange(new object[] { "Português (BR)", "English" });
        language.SelectedIndex = Lang.English ? 1 : 0;
        Translate();
        breedBox.SelectedIndex = breeds.IndexOf("shihtzu");

        language.SelectedIndexChanged += (s, e) =>
        {
            Lang.Choose(language.SelectedIndex == 1);
            Translate();
        };
        breedBox.SelectedIndexChanged += (s, e) =>
        {
            if (filling) return;
            petList.ClearSelected(); // choosing a breed means a new pet
            AcceptButton = addButton;
            FillCoats(0);
        };
        coatBox.SelectedIndexChanged += (s, e) =>
        {
            if (!filling) UpdatePreview();
        };
        petList.SelectedIndexChanged += (s, e) =>
        {
            if (petList.SelectedIndex < 0) return;
            nameBox.Text = Dog.All[petList.SelectedIndex].PetName;
            AcceptButton = renameButton; // Enter renames the selected pet instead of adding another
        };
        addButton.Click += (s, e) => AddPet();
        renameButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            var name = TypedName();
            if (i < 0 || name.Length == 0) return;
            Dog.All[i].Rename(name);
            PetStore.Save();
            RefreshList();
            petList.SelectedIndex = i;
        };
        removeButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            if (i < 0) return;
            Dog.All[i].Remove();
            PetStore.Save();
            RefreshList();
        };
        AcceptButton = addButton;
        FillCoats(0);
    }

    // (re)writes every text in the current language, keeping the selection
    void Translate()
    {
        filling = true;
        int breed = breedBox.SelectedIndex, coat = coatBox.SelectedIndex;
        Text = Lang.T("Escolher pet", "Choose a pet");
        languageLabel.Text = Lang.T("Idioma:", "Language:");
        animalLabel.Text = "Animal:";
        breedLabel.Text = Lang.T("Raça:", "Breed:");
        coatLabel.Text = Lang.T("Cor:", "Color:");
        nameLabel.Text = Lang.T("Nome:", "Name:");
        listLabel.Text = Lang.T("No desktop agora:", "On the desktop now:");
        addButton.Text = Lang.T("Colocar no desktop", "Put on desktop");
        renameButton.Text = Lang.T("Renomear selecionado", "Rename selected");
        removeButton.Text = Lang.T("Remover selecionado", "Remove selected");

        animal.Items.Clear();
        animal.Items.Add(Lang.T("Cachorro", "Dog"));
        animal.SelectedIndex = 0;
        breedBox.Items.Clear();
        foreach (var id in breeds) breedBox.Items.Add(Breed.Get(id).Name);
        if (breed >= 0)
        {
            breedBox.SelectedIndex = breed;
            coatBox.Items.Clear();
            foreach (var c in SelectedBreed.Coats) coatBox.Items.Add(c.Name);
            coatBox.SelectedIndex = coat;
        }
        RefreshList();
        filling = false;
    }

    void FillCoats(int selected)
    {
        filling = true;
        coatBox.Items.Clear();
        foreach (var c in SelectedBreed.Coats) coatBox.Items.Add(c.Name);
        coatBox.SelectedIndex = selected;
        filling = false;
        UpdatePreview();
    }

    static void AddRow(TableLayoutPanel table, Label label, Control control)
    {
        table.Controls.Add(label);
        table.Controls.Add(control);
    }

    static void AddWide(TableLayoutPanel table, Control control)
    {
        control.Anchor = AnchorStyles.None;
        table.Controls.Add(control);
        table.SetColumnSpan(control, 2);
    }

    void UpdatePreview()
    {
        var idle = Sprites.Load(breeds[breedBox.SelectedIndex], "idle", SelectedCoat);
        var old = preview.Image;
        preview.Image = idle[0];
        if (old != null) old.Dispose();
        for (int i = 1; i < idle.Length; i++) idle[i].Dispose();
    }

    string TypedName()
    {
        return PetFile.CleanName(nameBox.Text);
    }

    void AddPet()
    {
        var name = TypedName();
        if (name.Length == 0) name = SelectedBreed.Name;
        PetStore.Add(name, breeds[breedBox.SelectedIndex], SelectedCoat);
        PetStore.Save();
        nameBox.Clear();
        RefreshList();
    }

    void RefreshList()
    {
        petList.Items.Clear();
        AcceptButton = addButton;
        foreach (var d in Dog.All)
        {
            var b = Breed.Get(d.Breed);
            petList.Items.Add(d.PetName + " (" + b.Name + ", " + b.Find(d.CoatId).Name + ")");
        }
    }
}
