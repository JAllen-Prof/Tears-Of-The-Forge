using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Forge";

    VisualElement home;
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

        root.Q<Button>("play").clicked += () => Show(slotsPage);
        root.Q<Button>("settings").clicked += () => Show(settingsPage);
        root.Q<Button>("quit").clicked += Quit;
        Show(home);
    }

    void Update()
    {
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
        if (page == home) home.Q<Button>("play").Focus();
        else if (page == slotsPage) slots.Open();
        else settings.Focus();
    }

    void Play(int slot)
    {
        PlayerData.Open(slot);
        SceneManager.LoadScene(gameScene);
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
