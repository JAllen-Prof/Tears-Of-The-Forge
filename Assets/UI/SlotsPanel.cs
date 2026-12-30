using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.UIElements;

/// The save slots in the main menu: a list on the left, the selected slot on the right.
public class SlotsPanel
{
    readonly Button[] rows = new Button[SaveSlots.Count];
    readonly List<(Button button, Difficulty difficulty)> modes = new();
    readonly Action<int> onPlay;
    readonly VisualElement info;
    readonly VisualElement edit;
    readonly VisualElement delete;
    readonly Label title;
    readonly Label stats;
    readonly Label editTitle;
    readonly Label deleteText;
    readonly Label modeDescription;
    readonly VisualElement modeChoice;
    readonly TextField nameField;
    readonly Button newGame;
    readonly Button load;
    readonly Button rename;
    readonly Button deleteButton;
    readonly Button confirmEdit;
    readonly Button keep;
    Difficulty chosenMode;
    int selected;

    public SlotsPanel(VisualElement root, Action onBack, Action<int> onPlay)
    {
        this.onPlay = onPlay;
        info = root.Q("slotInfo");
        edit = root.Q("slotEdit");
        delete = root.Q("slotDelete");
        title = root.Q<Label>("slotName");
        stats = root.Q<Label>("slotStats");
        editTitle = root.Q<Label>("editTitle");
        deleteText = root.Q<Label>("deleteText");
        modeDescription = root.Q<Label>("modeDescription");
        modeChoice = root.Q("modeChoice");
        nameField = root.Q<TextField>("nameField");
        newGame = root.Q<Button>("newGame");
        load = root.Q<Button>("load");
        rename = root.Q<Button>("rename");
        deleteButton = root.Q<Button>("delete");
        confirmEdit = root.Q<Button>("confirmEdit");
        keep = root.Q<Button>("keep");

        newGame.clicked += OpenNew;
        load.clicked += () => onPlay(selected);
        rename.clicked += StartRename;
        deleteButton.clicked += StartDelete;
        confirmEdit.clicked += ConfirmEdit;
        root.Q<Button>("cancelEdit").clicked += () => Cancel();
        keep.clicked += () => Cancel();
        root.Q<Button>("confirmDelete").clicked += ConfirmDelete;
        root.Q<Button>("slotsBack").clicked += onBack;

        nameField.maxLength = SaveSlots.MaxNameLength;
        UIMotion.PrepareTyping(nameField, ConfirmEdit);

        foreach (Difficulty difficulty in Difficulty.All)
        {
            var button = new Button(() => ChooseMode(difficulty)) { name = difficulty.Id, text = difficulty.Name.ToUpperInvariant() };
            button.AddToClassList("tab");
            root.Q("modes").Add(button);
            modes.Add((button, difficulty));
        }

        var list = root.Q<ScrollView>("slotList");
        for (int i = 0; i < rows.Length; i++)
        {
            int slot = i;
            var row = new Button { name = $"slot{slot + 1}" };
            row.AddToClassList("slot");
            AddLabel(row, "slot__number").text = (slot + 1).ToString();
            AddLabel(row, "slot__name");
            AddLabel(row, "slot__mode");
            AddLabel(row, "slot__time");
            row.clicked += () => Select(slot);
            row.RegisterCallback<FocusInEvent>(_ => Select(slot));
            // Confirming with the keyboard or a gamepad moves on to what can be done with the slot.
            row.RegisterCallback<NavigationSubmitEvent>(_ => FocusDetails());
            UIMotion.ScrollToOnNavigate(list, row);
            rows[i] = row;
            list.Add(row);
        }
    }

    public void Open()
    {
        int recent = SaveSlots.MostRecent;
        int slot = recent >= 0 ? recent : Math.Max(0, SaveSlots.FirstEmpty);
        Select(slot);
        rows[slot].Focus();
    }

    /// Shows the form for a new game in the first empty slot, or just the list when all slots are used.
    public void OpenNew()
    {
        if (SaveSlots.FirstEmpty < 0)
        {
            Open();
            return;
        }
        Select(SaveSlots.FirstEmpty);
        nameField.Focus();
    }

    /// Leaves renaming or deleting. Returns false if there was nothing to leave.
    public bool Cancel()
    {
        bool leaving = !SaveSlots.IsEmpty(selected) && info.ClassListContains("hidden");
        Select(selected);
        if (leaving || edit.focusController?.focusedElement == nameField) rows[selected].Focus();
        return leaving;
    }

    void Select(int slot)
    {
        selected = slot;
        RefreshRows();
        if (SaveSlots.IsEmpty(slot))
        {
            editTitle.text = "NEW GAME";
            confirmEdit.text = "START";
            nameField.value = SaveSlots.DefaultName(slot);
            ChooseMode(Difficulty.Easy);
            UIMotion.SetShown(modeChoice, true);
            ShowDetails(edit);
            return;
        }

        SaveData data = SaveSlots.Get(slot);
        title.text = data?.name ?? "DAMAGED SAVE";
        stats.text = data == null
            ? "This save file can't be read. You can delete it to free the slot."
            : $"{Difficulty.Get(data.mode).Name}\n{ItemText.Playtime(data.playSeconds)} played\nLast played: {LastPlayed(data)}";
        load.SetEnabled(data != null);
        rename.SetEnabled(data != null);
        ShowDetails(info);
    }

    void RefreshRows()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            SaveData data = SaveSlots.Get(i);
            bool empty = SaveSlots.IsEmpty(i);
            rows[i].Q<Label>(className: "slot__name").text = data?.name ?? (empty ? "Empty" : "Damaged save");
            rows[i].Q<Label>(className: "slot__mode").text = data == null ? "" : Difficulty.Get(data.mode).Name;
            rows[i].Q<Label>(className: "slot__time").text = data == null ? "" : ItemText.Playtime(data.playSeconds);
            rows[i].EnableInClassList("slot--empty", data == null);
            rows[i].EnableInClassList("slot--selected", i == selected);
        }
        bool full = SaveSlots.FirstEmpty < 0;
        newGame.SetEnabled(!full);
        newGame.text = full ? "ALL SLOTS FULL" : "NEW GAME";
    }

    void ShowDetails(VisualElement shown)
    {
        UIMotion.SetShown(info, shown == info);
        UIMotion.SetShown(edit, shown == edit);
        UIMotion.SetShown(delete, shown == delete);
    }

    void FocusDetails()
    {
        if (SaveSlots.IsEmpty(selected)) confirmEdit.Focus();
        else if (SaveSlots.IsDamaged(selected)) deleteButton.Focus();
        else load.Focus();
    }

    void StartRename()
    {
        editTitle.text = "RENAME";
        confirmEdit.text = "SAVE NAME";
        nameField.value = SaveSlots.Get(selected).name;
        UIMotion.SetShown(modeChoice, false);
        ShowDetails(edit);
        nameField.Focus();
    }

    void ConfirmEdit()
    {
        if (SaveSlots.IsEmpty(selected))
        {
            SaveSlots.Create(selected, nameField.value, chosenMode);
            onPlay(selected);
            return;
        }
        SaveSlots.Rename(selected, nameField.value);
        Select(selected);
        rows[selected].Focus();
    }

    void StartDelete()
    {
        SaveData data = SaveSlots.Get(selected);
        deleteText.text = data == null
            ? "The damaged file will be gone for good."
            : $"\"{data.name}\" and its {ItemText.Playtime(data.playSeconds)} of progress will be gone for good.";
        ShowDetails(delete);
        // The safe choice has the focus.
        keep.Focus();
    }

    void ConfirmDelete()
    {
        SaveSlots.Delete(selected);
        Select(selected);
        rows[selected].Focus();
    }

    void ChooseMode(Difficulty difficulty)
    {
        chosenMode = difficulty;
        modeDescription.text = difficulty.Description;
        foreach (var (button, mode) in modes) button.EnableInClassList("tab--open", mode == difficulty);
    }

    static string LastPlayed(SaveData data) => data.lastPlayed == 0
        ? "never"
        : new DateTime(data.lastPlayed, DateTimeKind.Utc).ToLocalTime().ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    static Label AddLabel(VisualElement parent, string className)
    {
        var label = new Label { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        parent.Add(label);
        return label;
    }
}
