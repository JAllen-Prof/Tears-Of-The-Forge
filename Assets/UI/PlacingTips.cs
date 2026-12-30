using System.Collections.Generic;
using UnityEngine.UIElements;

/// The card at the right edge with what each key does while an item is being placed or moved. The settings can turn it off.
public class PlacingTips
{
    static readonly string[] Colors = { "blue", "green", "purple", "red", "brown" };

    readonly VisualElement root;
    readonly VisualElement card;
    readonly List<(VisualElement row, Label text, Label key)> rows = new();
    int count;

    public PlacingTips(VisualElement root)
    {
        this.root = root;
        card = root.Q("card");
    }

    /// Call every frame. It follows the controls, the device and what can be done right now.
    public void Refresh(ItemPlacer placer, FactoryHistory history, bool gamepad)
    {
        bool shown = placer.IsActive && GameSettings.PlacingTips.Value == 1;
        UIMotion.SetShown(root, shown);
        if (!shown) return;

        count = 0;
        string select = GameControls.Name(GameControls.Select, gamepad);
        if (placer.IsRow)
        {
            Add("Place the row", "green", $"RELEASE {select}");
            Add("Drop the row", "red", GameControls.Name(GameControls.Cancel, gamepad));
        }
        else
        {
            bool isNew = placer.Item != null;
            Add(isNew ? "Place" : "Put down", "green", select);
            if (isNew && GameSettings.DragPlace.Value == 1 && PlayerData.GetCount(placer.Item) > 1) Add("Place a row", "green", $"DRAG {select}");
            Add("Rotate", "blue", GameControls.Name(GameControls.Rotate, gamepad));
            Add(isNew ? "Stop placing" : "Put back", "red", GameControls.Name(GameControls.Cancel, gamepad));
            if (!gamepad) Add("Look around", "purple", $"HOLD {GameControls.Name(GameControls.Look)}");
            if (isNew && history.NextUndo != null) Add("Undo", "brown", GameControls.Name(GameControls.Undo, gamepad));
            if (isNew && history.NextRedo != null) Add("Redo", "brown", GameControls.Name(GameControls.Redo, gamepad));
        }
        for (int i = 0; i < rows.Count; i++) rows[i].row.EnableInClassList("hidden", i >= count);
    }

    /// color is one of the key-color-- classes in Items.uss.
    void Add(string text, string color, string key)
    {
        if (count == rows.Count) rows.Add(CreateRow());
        rows[count].text.text = text;
        Label label = rows[count].key;
        label.text = key;
        foreach (string other in Colors) label.EnableInClassList("key-color--" + other, other == color);
        count++;
    }

    (VisualElement, Label, Label) CreateRow()
    {
        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.AddToClassList("key-tip");
        var text = new Label { pickingMode = PickingMode.Ignore };
        text.AddToClassList("key-tip__text");
        var key = new Label { pickingMode = PickingMode.Ignore };
        key.AddToClassList("key-tip__key");
        row.Add(text);
        row.Add(key);
        card.Add(row);
        return (row, text, key);
    }
}
