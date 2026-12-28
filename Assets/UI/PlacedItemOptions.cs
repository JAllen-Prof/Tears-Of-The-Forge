using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// The choices of one placed item in its menu: the colour of a teleporter, or when and where a gate pushes ore.
public class PlacedItemOptions
{
    const int MaxPasses = 50;
    // The values a sorting gate can test for are these, times 1, 10, 100 and so on.
    static readonly double[] ValueSteps = { 1, 1.5, 2, 3, 4, 5, 6, 8 };
    const int MaxValuePower = 15;
    // Holding an arrow down repeats it, in milliseconds.
    const long RepeatDelay = 400;
    const long RepeatInterval = 90;

    readonly VisualElement box;
    readonly Action<PlacedItem, Action<PlacedRecord>> change;
    readonly List<Action> refreshers = new();
    PlacedItem target;

    public PlacedItemOptions(VisualElement box, Action<PlacedItem, Action<PlacedRecord>> change)
    {
        this.box = box;
        this.change = change;
    }

    /// item is null when there is nothing to choose, for example for many items.
    public void Show(PlacedItem item)
    {
        target = item;
        box.Clear();
        refreshers.Clear();
        switch (item == null ? ConveyorKind.Plain : item.Item.ConveyorKind)
        {
            case ConveyorKind.Sender:
            case ConveyorKind.Receiver:
                AddColors();
                break;
            case ConveyorKind.CountGate:
                AddStepper("optionEvery", "Push every", () => Passes(target.Record.Every),
                    (r, step) => r.every = Mathf.Clamp(r.Every + step, 1, MaxPasses));
                AddSide();
                break;
            case ConveyorKind.SortingGate:
                AddStepper("optionValue", "Push from", () => target.Record.MinValue is double value ? ItemText.Money(value) : "Off", StepValue);
                AddStepper("optionTag", "Or with tag", () => string.IsNullOrEmpty(target.Record.tag) ? "None" : target.Record.tag, StepTag)
                    .SetEnabled(ItemCatalog.OreTags.Count > 0);
                AddSide();
                break;
        }
        box.EnableInClassList("hidden", box.childCount == 0);
        Refresh();
    }

    void Refresh()
    {
        foreach (Action refresh in refreshers) refresh();
    }

    void Apply(Action<PlacedRecord> choice)
    {
        change(target, choice);
        Refresh();
    }

    void AddColors()
    {
        var title = new Label { name = "optionColor" };
        title.AddToClassList("option__title");
        box.Add(title);
        var row = new VisualElement();
        row.AddToClassList("swatches");
        box.Add(row);
        for (int i = 0; i < Channels.All.Count; i++)
        {
            int channel = i;
            var swatch = new Button(() => Apply(r => r.channel = channel)) { name = "color" + Channels.All[i].name };
            swatch.AddToClassList("swatch");
            var color = new VisualElement { pickingMode = PickingMode.Ignore };
            color.AddToClassList("swatch__color");
            color.style.backgroundColor = Channels.All[i].color;
            swatch.Add(color);
            row.Add(swatch);
            refreshers.Add(() => swatch.EnableInClassList("swatch--on", target.Record.Channel == channel));
        }
        refreshers.Add(() => title.text = "Color: " + Channels.All[target.Record.Channel].name);
    }

    void AddSide() => AddStepper("optionSide", "Push to", () => target.Record.pushLeft ? "Left" : "Right", (r, _) => r.pushLeft = !r.pushLeft);

    VisualElement AddStepper(string name, string label, Func<string> getText, Action<PlacedRecord, int> step)
    {
        var row = new VisualElement { name = name };
        row.AddToClassList("option");
        var title = new Label(label);
        title.AddToClassList("option__label");
        row.Add(title);
        var value = new Label { name = "value" };
        value.AddToClassList("option__value");
        row.Add(CreateArrow("previous", "<", () => Apply(r => step(r, -1))));
        row.Add(value);
        row.Add(CreateArrow("next", ">", () => Apply(r => step(r, 1))));
        box.Add(row);
        refreshers.Add(() => value.text = getText());
        return row;
    }

    static Button CreateArrow(string name, string text, Action onClick)
    {
        var button = new Button { name = name, text = text, clickable = new Clickable(onClick, RepeatDelay, RepeatInterval) };
        button.AddToClassList("row__arrow");
        return button;
    }

    static string Passes(int every) => every switch
    {
        1 => "Pass",
        2 => "2nd pass",
        3 => "3rd pass",
        _ when every % 10 == 1 && every != 11 => $"{every}st pass",
        _ when every % 10 == 2 && every != 12 => $"{every}nd pass",
        _ when every % 10 == 3 && every != 13 => $"{every}rd pass",
        _ => $"{every}th pass",
    };

    /// One step down from the lowest value is off.
    static void StepValue(PlacedRecord record, int direction)
    {
        int index = -1;
        if (record.MinValue is double value)
        {
            // The highest step that is not above it.
            while (index + 1 < MaxValuePower * ValueSteps.Length && ValueAt(index + 1) <= value * 1.000001) index++;
        }
        index = Mathf.Clamp(index + direction, -1, MaxValuePower * ValueSteps.Length - 1);
        record.minValue = index < 0 ? -1 : ValueAt(index);
    }

    static double ValueAt(int index) => ValueSteps[index % ValueSteps.Length] * Math.Pow(10, index / ValueSteps.Length);

    static void StepTag(PlacedRecord record, int direction)
    {
        // None comes before the first tag.
        int count = ItemCatalog.OreTags.Count + 1, index = 0;
        for (int i = 1; i < count; i++)
        {
            if (ItemCatalog.OreTags[i - 1] == record.tag) index = i;
        }
        index = (index + direction + count) % count;
        record.tag = index == 0 ? "" : ItemCatalog.OreTags[index - 1];
    }
}
