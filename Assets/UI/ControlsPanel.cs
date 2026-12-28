using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

/// The Controls tab in the settings: one row per control, with a button for each device.
public class ControlsPanel
{
    readonly List<Action> refreshers = new();
    readonly VisualElement rows;
    readonly VisualElement prompt;
    readonly Label promptTitle;
    readonly Label promptHint;

    public ControlsPanel(VisualElement root)
    {
        var view = root.Q<ScrollView>("controls");
        rows = root.Q("controlRows");
        prompt = root.Q("rebindPrompt");
        promptTitle = root.Q<Label>("rebindTitle");
        promptHint = root.Q<Label>("rebindHint");
        // The prompt holds the focus, so keys pressed for a new binding don't also work the menu.
        prompt.RegisterCallback<NavigationMoveEvent>(Swallow);
        prompt.RegisterCallback<NavigationSubmitEvent>(Swallow);

        foreach (GameControl control in GameControls.All) AddRow(control, view);
        root.Q<Button>("resetControls").clicked += () =>
        {
            GameControls.ResetAll();
            Refresh();
        };
        root.RegisterCallback<DetachFromPanelEvent>(_ => GameControls.StopListening());
        Refresh();
    }

    void AddRow(GameControl control, ScrollView view)
    {
        var row = new VisualElement { name = control.Label };
        row.AddToClassList("row");
        row.Add(new Label(control.Label));
        var buttons = new VisualElement();
        buttons.AddToClassList("row__control");
        buttons.Add(CreateButton(control, false, view));
        buttons.Add(CreateButton(control, true, view));
        row.Add(buttons);
        rows.Add(row);
    }

    Button CreateButton(GameControl control, bool gamepad, ScrollView view)
    {
        var button = new Button { name = gamepad ? "gamepad" : "keyboard" };
        button.AddToClassList("binding");
        button.SetEnabled(control.Index(gamepad) >= 0);
        button.clicked += () => Rebind(control, gamepad, button);
        UIMotion.ScrollToOnNavigate(view, button);
        refreshers.Add(() => button.text = GameControls.Name(control, gamepad));
        return button;
    }

    void Rebind(GameControl control, bool gamepad, Button button)
    {
        if (GameControls.IsListening) return;
        promptTitle.text = control.Label.ToUpperInvariant();
        promptHint.text = gamepad
            ? "Press a new gamepad button."
            : "Press a new key or mouse button.";
        UIMotion.SetShown(prompt, true);
        prompt.Focus();
        GameControls.Listen(control, gamepad, () =>
        {
            UIMotion.SetShown(prompt, false);
            Refresh();
            // A moment later, or the key that was just chosen would also press this button.
            button.schedule.Execute(button.Focus).StartingIn(50);
        });
    }

    void Refresh()
    {
        foreach (Action refresh in refreshers) refresh();
    }

    void Swallow(EventBase evt)
    {
        prompt.focusController.IgnoreEvent(evt);
        evt.StopPropagation();
    }
}
