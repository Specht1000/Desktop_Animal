using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// window to choose language, animal, breed, color, hat and name
class PickerForm : Form
{
    readonly ComboBox language = Combo(), animal = Combo(), breedBox = Combo(), coatBox = Combo(), hatBox = Combo();
    readonly TextBox nameBox = new TextBox { Width = 180, MaxLength = 12 };
    readonly TextBox hexBox = new TextBox { Width = 180, MaxLength = 7, Text = "#C98A4B" };
    readonly FlowLayoutPanel swatches = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(276, 0), WrapContents = true };
    readonly FlowLayoutPanel hexRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
    readonly FlowLayoutPanel custom = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false }; // shown for "custom color": hex code and grid
    readonly PictureBox preview = new PictureBox { Size = new Size(222, 175), SizeMode = PictureBoxSizeMode.Zoom };
    readonly ListBox petList = new ListBox { Width = 290, Height = 90 };
    readonly Label languageLabel = FieldLabel(), animalLabel = FieldLabel(), breedLabel = FieldLabel(), coatLabel = FieldLabel(), hexLabel = FieldLabel(), hatLabel = FieldLabel(), nameLabel = FieldLabel(), listLabel = FieldLabel();
    readonly Button addButton = new Button { AutoSize = true }, renameButton = new Button { AutoSize = true }, removeButton = new Button { AutoSize = true };
    readonly List<string> breeds = Sprites.Breeds();
    readonly TableLayoutPanel table = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(12) };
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

    bool CustomSelected { get { return coatBox.SelectedIndex == SelectedBreed.Coats.Length; } }

    // the last entry of the color list is "custom color": the hex code typed (or clicked in the grid)
    string SelectedCoat
    {
        get
        {
            var coats = SelectedBreed.Coats;
            if (!CustomSelected) return coats[coatBox.SelectedIndex].Id;
            var custom = Coat.FromHex(hexBox.Text.Trim());
            return custom == null ? coats[0].Id : custom.Id;
        }
    }

    string SelectedHat { get { return hatBox.SelectedIndex <= 0 ? "" : Accessories.Hats[hatBox.SelectedIndex - 1].Id; } }

    public PickerForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);
        AutoScaleMode = AutoScaleMode.Font;
        AutoScroll = true; // small screens: the window is cut to the screen and scrolls (see FitToContent)

        foreach (var hex in Coat.Swatches())
        {
            var swatch = new Button { Size = new Size(22, 22), Margin = new Padding(1), FlatStyle = FlatStyle.Flat, BackColor = ColorTranslator.FromHtml(hex), Tag = hex };
            swatch.Click += (s, e) => hexBox.Text = (string)((Button)s).Tag;
            swatches.Controls.Add(swatch);
        }

        AddRow(table, languageLabel, language);
        AddRow(table, animalLabel, animal);
        AddRow(table, breedLabel, breedBox);
        AddRow(table, coatLabel, coatBox);
        hexLabel.Margin = new Padding(0, 6, 28, 0);
        hexRow.Controls.Add(hexLabel);
        hexRow.Controls.Add(hexBox);
        custom.Controls.Add(hexRow);
        custom.Controls.Add(swatches);
        AddWide(table, custom);        AddRow(table, hatLabel, hatBox);
        AddRow(table, nameLabel, nameBox);
        AddWide(table, preview);
        AddWide(table, addButton);
        AddWide(table, listLabel);
        AddWide(table, petList);
        AddWide(table, renameButton);
        AddWide(table, removeButton);
        Controls.Add(table);

        language.Items.AddRange(Lang.Names);
        language.SelectedIndex = Array.IndexOf(Lang.Codes, Lang.Code);
        Translate();
        breedBox.SelectedIndex = breeds.IndexOf("shihtzu");

        language.SelectedIndexChanged += (s, e) =>
        {
            Lang.Choose(Lang.Codes[language.SelectedIndex]);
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
            if (filling) return;
            ShowCustom();
            UpdatePreview();
        };
        hexBox.TextChanged += (s, e) =>
        {
            if (!filling && CustomSelected) UpdatePreview();
        };
        petList.SelectedIndexChanged += (s, e) =>
        {
            if (petList.SelectedIndex < 0) return;
            var dog = Dog.All[petList.SelectedIndex];
            nameBox.Text = dog.PetName;
            hatBox.SelectedIndex = Array.FindIndex(Accessories.Hats, h => h.Id == dog.HatId) + 1;
            AcceptButton = renameButton; // Enter updates the selected pet instead of adding another
        };
        addButton.Click += (s, e) => AddPet();
        renameButton.Click += (s, e) =>
        {
            int i = petList.SelectedIndex;
            var name = TypedName();
            if (i < 0 || name.Length == 0) return;
            PetStore.Replace(i, name, SelectedHat);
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
        FitToContent();
    }

    // as big as its content, but never taller than the screen; then a scroll bar appears
    void FitToContent()
    {
        FitToContent(Screen.PrimaryScreen.WorkingArea.Height - 60);
    }

    void FitToContent(int maxHeight)
    {
        var want = table.PreferredSize;
        int height = Math.Min(want.Height, maxHeight);
        ClientSize = new Size(want.Width + (height < want.Height ? SystemInformation.VerticalScrollBarWidth : 0), height);
    }

    // (re)writes every text in the current language, keeping the selection
    void Translate()
    {
        filling = true;
        int breed = breedBox.SelectedIndex, coat = coatBox.SelectedIndex, hatIndex = Math.Max(0, hatBox.SelectedIndex);
        Text = Lang.T("Escolher pet", "Choose a pet");
        languageLabel.Text = Lang.T("Idioma:", "Language:");
        animalLabel.Text = Lang.T("Animal:", "Animal:");
        breedLabel.Text = Lang.T("Raça:", "Breed:");
        coatLabel.Text = Lang.T("Cor:", "Color:");
        hexLabel.Text = Lang.T("Código hex:", "Hex code:");
        hatLabel.Text = Lang.T("Chapéu:", "Hat:");
        nameLabel.Text = Lang.T("Nome:", "Name:");
        listLabel.Text = Lang.T("No desktop agora:", "On the desktop now:");
        addButton.Text = Lang.T("Colocar no desktop", "Put on desktop");
        renameButton.Text = Lang.T("Atualizar selecionado", "Update selected");
        removeButton.Text = Lang.T("Remover selecionado", "Remove selected");

        animal.Items.Clear();
        animal.Items.Add(Lang.T("Cachorro", "Dog"));
        animal.SelectedIndex = 0;
        hatBox.Items.Clear();
        hatBox.Items.Add(Lang.T("Sem chapéu", "No hat"));
        foreach (var h in Accessories.Hats) hatBox.Items.Add(h.Name);
        hatBox.SelectedIndex = hatIndex;
        breedBox.Items.Clear();
        foreach (var id in breeds) breedBox.Items.Add(Breed.Get(id).Name);
        if (breed >= 0)
        {
            breedBox.SelectedIndex = breed;
            FillCoatItems();
            coatBox.SelectedIndex = coat;
        }
        RefreshList();
        filling = false;
        if (IsHandleCreated) FitToContent(); // texts of another language have another width
    }

    void FillCoatItems()
    {
        coatBox.Items.Clear();
        foreach (var c in SelectedBreed.Coats) coatBox.Items.Add(c.Name);
        coatBox.Items.Add(Lang.T("Cor personalizada", "Custom color"));
    }

    void FillCoats(int selected)
    {
        filling = true;
        FillCoatItems();
        coatBox.SelectedIndex = selected;
        filling = false;
        ShowCustom();
        UpdatePreview();
    }

    void ShowCustom()
    {
        custom.Visible = CustomSelected;
        if (IsHandleCreated) FitToContent();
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
        if (Dog.All.Count >= PetFile.MaxPets) return;
        var name = TypedName();
        if (name.Length == 0) name = SelectedBreed.Name;
        PetStore.Add(name, breeds[breedBox.SelectedIndex], SelectedCoat, SelectedHat);
        PetStore.Save();
        nameBox.Clear();
        RefreshList();
    }

    void RefreshList()
    {
        petList.Items.Clear();
        AcceptButton = addButton;
        bool full = Dog.All.Count >= PetFile.MaxPets;
        addButton.Enabled = !full;
        addButton.Text = full ? string.Format(Lang.T("Limite de pets atingido ({0})", "Pet limit reached ({0})"), PetFile.MaxPets) : Lang.T("Colocar no desktop", "Put on desktop");
        foreach (var d in Dog.All)
        {
            var b = Breed.Get(d.Breed);
            petList.Items.Add(d.PetName + " (" + b.Name + ", " + b.Find(d.CoatId).Name + ")");
        }
    }
}
