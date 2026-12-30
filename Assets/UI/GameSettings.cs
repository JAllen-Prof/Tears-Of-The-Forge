using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// One choice in the settings menu, saved between sessions.
public class GameSetting
{
    public readonly string Label;
    public readonly string[] Choices;
    readonly string key;

    public int Value { get; private set; }
    public int Default { get; }

    public GameSetting(string key, string label, int defaultValue, params string[] choices)
    {
        this.key = "settings." + key;
        Label = label;
        Choices = choices;
        Default = defaultValue;
        Value = Mathf.Clamp(PlayerPrefs.GetInt(this.key, defaultValue), 0, choices.Length - 1);
    }

    public void Set(int value)
    {
        Value = Mathf.Clamp(value, 0, Choices.Length - 1);
        PlayerPrefs.SetInt(key, Value);
    }
}

/// Loads, saves and applies the game, performance and audio settings. Starts itself in every scene.
public static class GameSettings
{
    public const int CustomPreset = 3;

    static readonly float[] RenderScales = { 0.5f, 0.75f, 1f };
    static readonly int[] FrameLimits = { 30, 60, 120, 144, -1 };
    static readonly int[] OreTextSizes = { 50, 75, 100, 125, 150, 200 };
    static readonly int[] IndexTextSizes = { 80, 100, 125, 150 };
    static readonly int[] MouseSensitivities = { 10, 25, 50, 75, 100, 125, 150, 200, 250, 300 };
    static readonly float[] DayLengths = { 5f, 10f, 20f, 40f, 60f };

    // Rows are Low, Medium, High. Columns are render scale, shadows, anti-aliasing, bloom, world effects.
    static readonly int[][] Presets =
    {
        new[] { 1, 0, 0, 0, 0 },
        new[] { 2, 1, 1, 1, 1 },
        new[] { 2, 2, 2, 1, 1 },
    };

    static GameSetting[] presetTargets;
    static RenderPipelineAsset originalPipeline;
    static UniversalRenderPipelineAsset pipeline;
    static int originalVSync;

    public static event Action Changed;

    public static GameSetting Preset { get; private set; }
    public static GameSetting RenderScale { get; private set; }
    public static GameSetting Shadows { get; private set; }
    public static GameSetting AntiAliasing { get; private set; }
    public static GameSetting Bloom { get; private set; }
    /// Shafts of sunlight, dust and most embers in the hall: 0 is low and 1 high. ForgeLife reads it.
    public static GameSetting WorldEffects { get; private set; }
    public static GameSetting VSync { get; private set; }
    public static GameSetting FrameLimit { get; private set; }
    public static GameSetting Display { get; private set; }
    public static GameSetting ShowFps { get; private set; }
    public static GameSetting MusicVolume { get; private set; }
    public static GameSetting EffectsVolume { get; private set; }
    /// How far the camera turns with the mouse. PlayerCamera reads MouseSensitivityScale all the time.
    public static GameSetting MouseSensitivity { get; private set; }
    public static float MouseSensitivityScale => MouseSensitivities[MouseSensitivity.Value] / 100f;
    /// Whether the cursor stays where it is while the mouse turns the camera.
    public static GameSetting HoldCursor { get; private set; }
    /// What the movement keys do while the Inventory, Shop or menu of a placed item is open: 0 moves the cursor, 1 walks.
    public static GameSetting MenuKeys { get; private set; }
    /// Whether holding Select and dragging selects many placed items, and places a row of new ones.
    public static GameSetting DragSelect { get; private set; }
    public static GameSetting DragPlace { get; private set; }
    /// Whether every ore shows its value.
    public static GameSetting OreValueText { get; private set; }
    /// How large it is. OreValues reads OreTextScale all the time.
    public static GameSetting OreTextSize { get; private set; }
    public static float OreTextScale => OreTextSizes[OreTextSize.Value] / 100f;
    /// The text of the Index, in percent. Its sizes are in Items.uss.
    public static GameSetting IndexTextSize { get; private set; }
    public static int IndexTextPercent => IndexTextSizes[IndexTextSize.Value];
    /// Whether money is written as $1.25e15 instead of $1.25Qd. ItemText.Money reads it.
    public static GameSetting NumberFormat { get; private set; }
    public static bool IsScientific => NumberFormat != null && NumberFormat.Value == 1;
    /// Whether a double-click on a placed item starts moving it.
    public static GameSetting DoubleClickMove { get; private set; }
    /// The card with keys while an item is being placed or moved.
    public static GameSetting PlacingTips { get; private set; }
    /// How long a day and a night take together. DayNightCycle reads DayMinutes all the time.
    public static GameSetting DayLength { get; private set; }
    public static float DayMinutes => DayLengths[DayLength.Value];
    /// Above the keys in the Controls tab. Reset Controls resets them too.
    public static IReadOnlyList<GameSetting> Controls { get; private set; }
    public static IReadOnlyList<GameSetting> Game { get; private set; }
    public static IReadOnlyList<GameSetting> Performance { get; private set; }
    /// GameAudio reads these all the time, so they need no applying.
    public static IReadOnlyList<GameSetting> Audio { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        Changed = null;
        Preset = new GameSetting("preset", "Quality Preset", 2, "Low", "Medium", "High", "Custom");
        RenderScale = new GameSetting("renderScale", "Render Scale", 2, "50%", "75%", "100%");
        Shadows = new GameSetting("shadows", "Shadows", 2, "Off", "Low", "High");
        AntiAliasing = new GameSetting("antiAliasing", "Anti-Aliasing", 2, "Off", "FXAA", "SMAA");
        Bloom = new GameSetting("bloom", "Glow Bloom", 1, "Off", "On");
        WorldEffects = new GameSetting("worldEffects", "World Effects", 1, "Low", "High");
        VSync = new GameSetting("vsync", "VSync", 1, "Off", "On");
        FrameLimit = new GameSetting("frameLimit", "FPS Limit", 4, "30", "60", "120", "144", "Unlimited");
        Display = new GameSetting("display", "Display Mode", 0, "Fullscreen", "Windowed");
        ShowFps = new GameSetting("showFps", "Show FPS", 0, "Off", "On");
        Performance = new[] { Preset, RenderScale, Shadows, AntiAliasing, Bloom, WorldEffects, VSync, FrameLimit, Display, ShowFps };
        MusicVolume = CreateVolume("musicVolume", "Music Volume", 7);
        EffectsVolume = CreateVolume("effectsVolume", "Sound Effects Volume", 8);
        Audio = new[] { MusicVolume, EffectsVolume };
        MenuKeys = new GameSetting("menuKeys", "Movement Keys in Menus", 1, "Move Cursor", "Walk");
        MouseSensitivity = CreateSize("mouseSensitivity", "Mouse Sensitivity", 4, MouseSensitivities);
        HoldCursor = new GameSetting("holdCursor", "Keep Cursor in Place While Looking", 0, "Off", "On");
        Controls = new[] { MouseSensitivity, HoldCursor, MenuKeys };
        DragSelect = new GameSetting("dragSelect", "Drag to Select Many Items", 1, "Off", "On");
        DoubleClickMove = new GameSetting("doubleClickMove", "Double-Click to Move an Item", 1, "Off", "On");
        DragPlace = new GameSetting("dragPlace", "Drag to Place a Row", 1, "Off", "On");
        OreValueText = new GameSetting("oreValueText", "Show Value Above Ore", 1, "Off", "On");
        OreTextSize = CreateSize("oreTextSize", "Ore Value Text Size", 2, OreTextSizes);
        IndexTextSize = CreateSize("indexTextSize", "Index Text Size", 1, IndexTextSizes);
        NumberFormat = new GameSetting("numberFormat", "Large Numbers", 0, "Suffix", "Scientific");
        PlacingTips = new GameSetting("placingTips", "Key Tips While Placing", 1, "Off", "On");
        DayLength = new GameSetting("dayLength", "Day and Night Length", 2, "5 min", "10 min", "20 min", "40 min", "60 min");
        Game = new[] { DoubleClickMove, DragSelect, DragPlace, PlacingTips, NumberFormat, OreValueText, OreTextSize, IndexTextSize, DayLength };
        presetTargets = new[] { RenderScale, Shadows, AntiAliasing, Bloom, WorldEffects };

        // Change a copy, so playing in the Editor never edits the project's own asset.
        originalPipeline = QualitySettings.renderPipeline;
        originalVSync = QualitySettings.vSyncCount;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
        {
            pipeline = UnityEngine.Object.Instantiate(source);
            QualitySettings.renderPipeline = pipeline;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.quitting -= Restore;
        Application.quitting += Restore;
        ApplyGlobal();
    }

    public static void Change(GameSetting setting, int value)
    {
        setting.Set(value);
        if (setting == Preset && setting.Value != CustomPreset)
        {
            for (int i = 0; i < presetTargets.Length; i++)
            {
                presetTargets[i].Set(Presets[setting.Value][i]);
            }
        }
        else if (Array.IndexOf(presetTargets, setting) >= 0)
        {
            Preset.Set(FindMatchingPreset());
        }

        PlayerPrefs.Save();
        ApplyGlobal();
        ApplyToScene();
        if (setting == Display) ApplyDisplay();
        Changed?.Invoke();
    }

    static GameSetting CreateVolume(string key, string label, int defaultValue)
    {
        var choices = new string[11];
        for (int i = 0; i < choices.Length; i++) choices[i] = $"{i * 10}%";
        return new GameSetting(key, label, defaultValue, choices);
    }

    static GameSetting CreateSize(string key, string label, int defaultValue, int[] percents) =>
        new(key, label, defaultValue, Array.ConvertAll(percents, p => p + "%"));

    static int FindMatchingPreset()
    {
        for (int p = 0; p < Presets.Length; p++)
        {
            bool matches = true;
            for (int i = 0; i < presetTargets.Length; i++)
            {
                matches &= presetTargets[i].Value == Presets[p][i];
            }
            if (matches) return p;
        }
        return CustomPreset;
    }

    static void ApplyGlobal()
    {
        QualitySettings.vSyncCount = VSync.Value;
        Application.targetFrameRate = FrameLimits[FrameLimit.Value];

        if (pipeline == null) return;
        pipeline.renderScale = RenderScales[RenderScale.Value];
        // Shadows reach across the whole hall. Beyond them, sunlight would shine through its walls.
        pipeline.shadowDistance = Shadows.Value == 0 ? 0f : 400f;
        pipeline.shadowCascadeCount = Shadows.Value == 2 ? 4 : 2;
        pipeline.cascade2Split = 0.09f;
        pipeline.cascade4Split = new Vector3(0.035f, 0.1f, 0.3f);
        pipeline.mainLightShadowmapResolution = Shadows.Value == 2 ? 4096 : 2048;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene();

    static void ApplyToScene()
    {
        foreach (Camera camera in Camera.allCameras)
        {
            camera.GetUniversalAdditionalCameraData().antialiasing = AntiAliasing.Value switch
            {
                0 => AntialiasingMode.None,
                1 => AntialiasingMode.FastApproximateAntialiasing,
                _ => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            };
        }

        foreach (Volume volume in UnityEngine.Object.FindObjectsByType<Volume>())
        {
            // .profile is a per-scene copy; the shared asset stays untouched.
            if (volume.profile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)) bloom.active = Bloom.Value == 1;
        }
    }

    static void ApplyDisplay()
    {
        if (Display.Value == 0)
        {
            Resolution native = Screen.currentResolution;
            Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }

    static void Restore()
    {
        QualitySettings.renderPipeline = originalPipeline;
        QualitySettings.vSyncCount = originalVSync;
    }
}
