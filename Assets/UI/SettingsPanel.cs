using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

/// The shared settings panel: Game, Performance and Audio tabs with one row per setting, and a Controls tab.
public class SettingsPanel
{
    readonly List<Action> refreshers = new();
    readonly List<(Button tab, VisualElement page)> tabs = new();
    readonly Button resetControls;
    Button openTab;

    public SettingsPanel(VisualElement root, Action onBack)
    {
        VisualElement game = root.Q("gamePage");
        VisualElement performance = root.Q("performancePage");
        VisualElement audio = root.Q("audioPage");
        resetControls = root.Q<Button>("resetControls");
        AddTab(root.Q<Button>("gameTab"), game);
        AddTab(root.Q<Button>("performanceTab"), performance);
        AddTab(root.Q<Button>("audioTab"), audio);
        AddTab(root.Q<Button>("controlsTab"), root.Q("controlsPage"));
        _ = new ControlsPanel(root);
        root.Q<Button>("back").clicked += onBack;
        foreach (GameSetting setting in GameSettings.Game) AddRow(game, setting);
        foreach (GameSetting setting in GameSettings.Performance) AddRow(performance, setting);
        foreach (GameSetting setting in GameSettings.Audio) AddRow(audio, setting);
        foreach (GameSetting setting in GameSettings.Controls) AddRow(root.Q("controlOptions"), setting);
        resetControls.clicked += () =>
        {
            foreach (GameSetting setting in GameSettings.Controls) GameSettings.Change(setting, setting.Default);
            Refresh();
        };
        game[0].AddToClassList("row--first");
        performance[0].AddToClassList("row--first");
        Show(tabs[0].tab);
        Refresh();
    }

    public void Focus() => openTab.Focus();

    void AddTab(Button tab, VisualElement page)
    {
        tabs.Add((tab, page));
        tab.clicked += () => Show(tab);
    }

    void Show(Button shown)
    {
        openTab = shown;
        foreach (var (tab, page) in tabs)
        {
            UIMotion.SetShown(page, tab == shown);
            tab.EnableInClassList("tab--open", tab == shown);
        }
        resetControls.EnableInClassList("hidden", shown.name != "controlsTab");
    }

    void AddRow(VisualElement page, GameSetting setting)
    {
        var row = new VisualElement { name = setting.Label };
        row.AddToClassList("row");
        row.Add(new Label(setting.Label));

        var control = new VisualElement();
        control.AddToClassList("row__control");
        var value = new Label();
        value.AddToClassList("row__value");
        control.Add(CreateArrow("<", () => Step(setting, -1)));
        control.Add(value);
        control.Add(CreateArrow(">", () => Step(setting, 1)));
        row.Add(control);
        page.Add(row);

        refreshers.Add(() =>
        {
            value.text = setting.Choices[setting.Value];
            // VSync controls the frame rate, so the limit has no effect while it is on.
            if (setting == GameSettings.OreTextSize) row.SetEnabled(GameSettings.OreValueText.Value == 1);
            if (setting == GameSettings.FrameLimit) row.SetEnabled(GameSettings.VSync.Value == 0);
        });
    }

    static Button CreateArrow(string text, Action onClick)
    {
        var button = new Button(onClick) { text = text };
        button.AddToClassList("row__arrow");
        return button;
    }

    void Step(GameSetting setting, int direction)
    {
        if (setting == GameSettings.MusicVolume || setting == GameSettings.EffectsVolume
            || setting == GameSettings.OreTextSize || setting == GameSettings.IndexTextSize
            || setting == GameSettings.MouseSensitivity)
        {
            // Sizes stop at both ends: stepping below 0% must not jump to full volume.
            GameSettings.Change(setting, setting.Value + direction);
            Refresh();
            return;
        }

        // "Custom" is only reached by changing individual settings.
        int count = setting == GameSettings.Preset ? GameSettings.CustomPreset : setting.Choices.Length;
        int current = setting.Value >= count ? (direction > 0 ? -1 : count) : setting.Value;
        GameSettings.Change(setting, (current + direction + count) % count);
        Refresh();
    }

    void Refresh()
    {
        foreach (Action refresh in refreshers) refresh();
    }
}
