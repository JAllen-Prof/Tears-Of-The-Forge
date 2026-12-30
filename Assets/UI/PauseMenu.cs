using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// Owns Escape. It closes the placed-item menu, then cancels placement, then closes a screen,
/// and pauses only if there was none of those. Also counts playtime and draws the optional FPS counter.
[RequireComponent(typeof(UIDocument))]
public class PauseMenu : MonoBehaviour
{
    const float FpsInterval = 0.5f;

    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] GameScreens gameScreens;
    [SerializeField] FactoryControls factoryControls;
    [SerializeField] string menuScene = "MainMenu";

    VisualElement screen;
    VisualElement home;
    VisualElement settingsPage;
    VisualElement songCard;
    Label songTitle;
    SongPopup songPopup;
    Label fpsLabel;
    SettingsPanel settings;
    bool settingsOpen;
    int frames;
    float fpsTimer;

    public bool IsPaused { get; private set; }

    void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        screen = root.Q("screen");
        home = root.Q("home");
        settingsPage = root.Q("settingsPage");
        songCard = root.Q("song");
        songTitle = root.Q<Label>("songTitle");
        songPopup = new SongPopup(root.Q("songPopup"));
        fpsLabel = root.Q<Label>("fps");
        settings = new SettingsPanel(settingsPage, () => ShowSettings(false));

        root.Q<Button>("resume").clicked += () => SetPaused(false);
        root.Q<Button>("settings").clicked += () => ShowSettings(true);
        root.Q<Button>("mainMenu").clicked += () => SceneManager.LoadScene(menuScene);
    }

    void OnDisable() => Time.timeScale = 1f;

    void Update()
    {
        PlayerData.AddPlaytime(Time.deltaTime);
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (escape && !GameControls.IsListening)
        {
            if (settingsOpen) ShowSettings(false);
            else if (IsPaused || !CloseTopmost()) SetPaused(!IsPaused);
        }
        if (IsPaused) UpdateSong();
        // The pause menu has a card of its own, and an open screen may cover the corner.
        songPopup.Refresh(!IsPaused && !gameScreens.IsAnyOpen);
        UpdateFps();
    }

    /// Returns false if there was nothing to close.
    bool CloseTopmost() =>
        factoryControls.CloseMenu() || factoryControls.CancelPlacement() || gameScreens.Close();

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        GameAudio.Play(paused ? Sound.Open : Sound.Close);
        Time.timeScale = paused ? 0f : 1f;
        playerCamera.enabled = !paused;
        playerMovement.enabled = !paused;
        screen.Q<Label>("slotInfo").text = $"{PlayerData.SlotName}\n{PlayerData.Difficulty.Name}   {ItemText.Playtime(PlayerData.PlaySeconds)}";
        UpdateSong();
        UIMotion.SetShown(screen, paused);
        ShowSettings(false);
    }

    void ShowSettings(bool show)
    {
        settingsOpen = show;
        UIMotion.SetShown(home, !show);
        UIMotion.SetShown(settingsPage, show);
        if (show) settings.Focus();
        else if (IsPaused) home.Q<Button>("resume").Focus();
    }

    /// The song can change, or be muted in the settings, while the game is paused.
    void UpdateSong()
    {
        songTitle.text = GameAudio.SongTitle;
        songCard.EnableInClassList("hidden", GameSettings.MusicVolume.Value == 0);
    }

    void UpdateFps()
    {
        bool visible = GameSettings.ShowFps.Value == 1;
        fpsLabel.EnableInClassList("hidden", !visible);
        frames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer < FpsInterval) return;
        if (visible) fpsLabel.text = $"{Mathf.RoundToInt(frames / fpsTimer)} FPS";
        frames = 0;
        fpsTimer = 0f;
    }
}
