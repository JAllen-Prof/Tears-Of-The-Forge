using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// The choices of one placed item in its menu: the colour of a teleporter as swatches, or when and where a gate pushes ore
/// as fields to type in. What is typed counts after Enter or when the field is left; Escape drops it.
public class PlacedItemOptions
{
    const int MaxPasses = 50;
    // The values a sorting gate can test for are these, times 1, 10, 100 and so on.
    static readonly double[] ValueSteps = { 1, 1.5, 2, 3, 4, 5, 6, 8 };
    const int MaxValuePower = 20;
    // Stands for $0 in the save, where 0 itself means the default.
    const double Nothing = 1e-9;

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
                AddField("optionEvery", "Push every", "passes", () => target.Record.Every.ToString(), ReadEvery,
                    (r, step) => r.every = Mathf.Clamp(r.Every + step, 1, MaxPasses));
                AddSide();
                break;
            case ConveyorKind.SortingGate:
                AddField("optionValue", "Push from", "", () => target.Record.MinValue is double value ? ItemText.Money(value) : "Off", ReadValue, StepValue);
                AddField("optionTag", "Or with tag", "", () => string.IsNullOrEmpty(target.Record.tag) ? "None" : target.Record.tag, ReadTag, StepTag)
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

    void Apply(PlacedItem item, Action<PlacedRecord> choice)
    {
        change(item, choice);
        if (item == target) Refresh();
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
            var swatch = new Button(() => Apply(target, r => r.channel = channel)) { name = "color" + Channels.All[i].name };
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

    void AddSide() => AddField("optionSide", "Push to", "", () => target.Record.pushLeft ? "Left" : "Right", ReadSide, (r, _) => r.pushLeft = !r.pushLeft);

    /// read returns null when the text makes no sense, and then the old choice stays. A gamepad can't type, so left and
    /// right on it step through the choices instead.
    VisualElement AddField(string name, string label, string unit, Func<string> getText, Func<string, Action<PlacedRecord>> read,
        Action<PlacedRecord, int> step)
    {
        PlacedItem item = target;
        var row = new VisualElement { name = name };
        row.AddToClassList("option");
        var title = new Label(label);
        title.AddToClassList("option__label");
        row.Add(title);
        var field = new TextField { name = "value", maxLength = 14, selectAllOnFocus = true, selectAllOnMouseUp = true };
        field.AddToClassList("field");
        field.AddToClassList("option__field");
        row.Add(field);
        if (unit != "")
        {
            var after = new Label(unit);
            after.AddToClassList("option__unit");
            row.Add(after);
        }
        box.Add(row);
        refreshers.Add(() => field.SetValueWithoutNotify(getText()));

        string before = "";
        field.RegisterCallback<FocusInEvent>(_ => before = field.value);
        field.RegisterCallback<FocusOutEvent>(_ =>
        {
            bool dropped = Keyboard.current != null && Keyboard.current.escapeKey.isPressed;
            // Another item may be shown by now, or this one may be gone.
            if (dropped || item == null || field.value.Trim() == before.Trim())
            {
                field.SetValueWithoutNotify(before);
                return;
            }
            Action<PlacedRecord> choice = read(field.value.Trim());
            if (choice != null)
            {
                Apply(item, choice);
                return;
            }
            field.SetValueWithoutNotify(before);
            GameAudio.Play(Sound.Error);
        });
        UIMotion.PrepareTyping(field, field.Blur);
        field.RegisterCallback<NavigationMoveEvent>(evt =>
        {
            Gamepad pad = Gamepad.current;
            bool fromPad = pad != null && (pad.dpad.IsActuated(0.5f) || pad.leftStick.IsActuated(0.5f));
            if (!fromPad || evt.direction is not (NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right)) return;
            field.focusController.IgnoreEvent(evt);
            evt.StopPropagation();
            Apply(item, r => step(r, evt.direction == NavigationMoveEvent.Direction.Left ? -1 : 1));
            before = field.value;
        }, TrickleDown.TrickleDown);
        return row;
    }

    static Action<PlacedRecord> ReadEvery(string text)
    {
        // Also takes "3rd" and "3 passes".
        int digits = 0;
        while (digits < text.Length && char.IsDigit(text[digits])) digits++;
        if (!int.TryParse(text.Substring(0, digits), out int every)) return null;
        return r => r.every = Mathf.Clamp(every, 1, MaxPasses);
    }

    static Action<PlacedRecord> ReadValue(string text)
    {
        if (text == "" || text.Equals("off", StringComparison.OrdinalIgnoreCase)) return r => r.minValue = -1;
        if (!ItemText.TryParseMoney(text, out double value)) return null;
        return r => r.minValue = Math.Max(value, Nothing);
    }

    static Action<PlacedRecord> ReadTag(string text)
    {
        if (text == "" || text.Equals("none", StringComparison.OrdinalIgnoreCase)) return r => r.tag = "";
        foreach (string tag in ItemCatalog.OreTags)
        {
            if (tag.Equals(text, StringComparison.OrdinalIgnoreCase)) return r => r.tag = tag;
        }
        return null;
    }

    /// The first letter is enough.
    static Action<PlacedRecord> ReadSide(string text)
    {
        if (text == "") return null;
        if ("left".StartsWith(text, StringComparison.OrdinalIgnoreCase)) return r => r.pushLeft = true;
        if ("right".StartsWith(text, StringComparison.OrdinalIgnoreCase)) return r => r.pushLeft = false;
        return null;
    }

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
