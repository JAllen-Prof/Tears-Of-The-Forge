using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Forge";

    // The menu appears this long after the picture, one line after the other.
    const int EnterDelay = 500, EnterStep = 70;
    const float FadeTime = 0.45f;

    // The full opening plays once. Coming back from the game is quicker.
    static bool hasOpened;

    VisualElement home;
    VisualElement fade;
    VisualElement title;
    Button first;
    float shade = 1f;
    int slotToPlay = -1;
    VisualElement settingsPage;
    VisualElement slotsPage;
    SettingsPanel settings;
    SlotsPanel slots;

    void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        home = root.Q("home");
        settingsPage = root.Q("settingsPage");
        slotsPage = root.Q("slotsPage");
        settings = new SettingsPanel(settingsPage, () => Show(home));
        slots = new SlotsPanel(slotsPage, () => Show(home), Play);

        fade = root.Q("fade");
        title = root.Q("name");
        root.Q<Label>("version").text = $"v{Application.version}";
        SetUpContinue(root);
        root.Q<Button>("play").clicked += () => Show(slotsPage);
        root.Q<Button>("newGameHome").clicked += () =>
        {
            Show(slotsPage);
            slots.OpenNew();
        };
        root.Q<Button>("settings").clicked += () => Show(settingsPage);
        root.Q<Button>("quit").clicked += Quit;
        Show(home);
        Enter();
    }

    /// Offers the slot that was played last. Without one, a new game comes first.
    void SetUpContinue(VisualElement root)
    {
        int recent = SaveSlots.MostRecent;
        var button = root.Q<Button>("continue");
        root.Q<Button>("play").EnableInClassList("hidden", recent < 0);
        button.EnableInClassList("hidden", recent < 0);
        first = recent < 0 ? root.Q<Button>("newGameHome") : button;
        if (recent < 0) return;
        SaveData data = SaveSlots.Get(recent);
        root.Q<Label>("continueInfo").text = $"{data.name}   {ItemText.Playtime(data.playSeconds)}";
        button.clicked += () => Play(recent);
    }

    /// The lines of the menu slide in one by one.
    void Enter()
    {
        int delay = hasOpened ? 0 : EnterDelay;
        hasOpened = true;
        foreach (VisualElement line in home.Query(className: "enter").ToList())
        {
            line.AddToClassList("enter--waiting");
            line.schedule.Execute(() => line.RemoveFromClassList("enter--waiting")).StartingIn(delay += EnterStep);
        }
        // The glow of the title breathes like the fire. USS does the fading.
        title.schedule.Execute(() => title.ToggleInClassList("title--bright")).Every(1500);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => hasOpened = false;

    void Update()
    {
        // Fades in from black, and out again before the game loads.
        float target = slotToPlay >= 0 ? 1f : 0f;
        shade = Mathf.MoveTowards(shade, target, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeTime);
        fade.style.opacity = shade;
        if (slotToPlay >= 0)
        {
            if (shade >= 1f) SceneManager.LoadScene(gameScene);
            return;
        }
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!escape || GameControls.IsListening || !home.ClassListContains("hidden")) return;
        bool inSlots = !slotsPage.ClassListContains("hidden");
        if (!inSlots || !slots.Cancel()) Show(home);
    }

    void Show(VisualElement page)
    {
        UIMotion.SetShown(home, page == home);
        UIMotion.SetShown(slotsPage, page == slotsPage);
        UIMotion.SetShown(settingsPage, page == settingsPage);
        if (page == home) {
            // It may have been deleted meanwhile.
            if (home.Q<Button>("continue") == first && SaveSlots.MostRecent < 0) SetUpContinue(home);
            first.Focus();
        }
        else if (page == slotsPage) slots.Open();
        else settings.Focus();
    }

    void Play(int slot)
    {
        if (slotToPlay >= 0) return;
        PlayerData.Open(slot);
        slotToPlay = slot;
        fade.pickingMode = PickingMode.Position;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
