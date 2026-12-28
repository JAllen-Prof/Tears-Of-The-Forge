using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// Every sound effect. Each one plays the clip with the same name in Assets/Resources/Audio/Sfx.
public enum Sound
{
    Click,
    Open,
    Close,
    Buy,
    Error,
    Place,
    PickUp,
    Sell,
    Rotate,
    OreDrop,
    OreSold,
    Footstep,
    Jump,
    Land,
    PlateUpgrade,
}

/// Plays the music and all sound effects. Like GameSettings, it starts itself and lives in every scene.
/// The sounds are made by Tools/Audio/make_audio.py, which also sets how loud each one is.
public class GameAudio : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    const string GameScene = "Forge";
    const int VoiceCount = 20;
    const float FadeTime = 1.5f;
    const float HearingDistance = 40f;
    // However many machines there are, the same sound repeats no faster than this.
    const float WorldGap = 0.09f;

    static GameAudio instance;

    readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
    readonly AudioSource[] voices = new AudioSource[VoiceCount];
    readonly Dictionary<Sound, (Vector3 position, float distance)> waiting = new();
    readonly float[] lastPlayed = new float[Enum.GetValues(typeof(Sound)).Length];
    readonly List<Sound> played = new();
    AudioSource menuMusic;
    AudioSource gameMusic;
    AudioSource ambient;
    Transform listener;
    int nextVoice;
    bool clicked;
    bool playedInterfaceSound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartUp()
    {
        var root = new GameObject("Game Audio");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameAudio>();
    }

    /// For the interface and the player: the same volume everywhere.
    public static void Play(Sound sound)
    {
        if (instance == null) return;
        instance.playedInterfaceSound = true;
        instance.StartVoice(sound, Vector3.zero, false);
    }

    /// For machines: quieter further away. Safe to call as often as needed.
    public static void PlayAt(Sound sound, Vector3 position)
    {
        if (instance == null || instance.listener == null) return;
        float distance = (position - instance.listener.position).sqrMagnitude;
        if (distance > HearingDistance * HearingDistance) return;
        // Only the nearest one is heard when many machines make the same sound together.
        if (instance.waiting.TryGetValue(sound, out var other) && other.distance <= distance) return;
        instance.waiting[sound] = (position, distance);
    }

    void Awake()
    {
        foreach (Sound sound in Enum.GetValues(typeof(Sound)))
        {
            clips[(int)sound] = Resources.Load<AudioClip>($"Audio/Sfx/{sound}");
            if (clips[(int)sound] == null) Debug.LogError($"There is no sound Assets/Resources/Audio/Sfx/{sound}.");
        }
        for (int i = 0; i < voices.Length; i++) voices[i] = AddSource();
        menuMusic = AddLoop("MenuTheme");
        gameMusic = AddLoop("GameplayTheme");
        ambient = AddLoop("Ambient");
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        waiting.Clear();
        AudioListener found = FindAnyObjectByType<AudioListener>();
        listener = found != null ? found.transform : null;
        foreach (UIDocument document in FindObjectsByType<UIDocument>())
        {
            VisualElement root = document.rootVisualElement;
            root.RegisterCallback<ClickEvent>(OnPressed, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(OnPressed, TrickleDown.TrickleDown);
        }
    }

    void OnPressed(EventBase evt)
    {
        var element = evt.target as VisualElement;
        Button button = element as Button ?? element?.GetFirstAncestorOfType<Button>();
        if (button != null && button.enabledInHierarchy) clicked = true;
    }

    // After everything else, so a button that buys something plays only the buying sound.
    void LateUpdate()
    {
        if (clicked && !playedInterfaceSound) StartVoice(Sound.Click, Vector3.zero, false);
        clicked = false;
        playedInterfaceSound = false;

        played.Clear();
        foreach (var (sound, source) in waiting)
        {
            if (Time.unscaledTime - lastPlayed[(int)sound] < WorldGap) continue;
            lastPlayed[(int)sound] = Time.unscaledTime;
            StartVoice(sound, source.position, true);
            played.Add(sound);
        }
        foreach (Sound sound in played) waiting.Remove(sound);

        string scene = SceneManager.GetActiveScene().name;
        Fade(menuMusic, scene == MenuScene, GameSettings.MusicVolume);
        Fade(gameMusic, scene == GameScene, GameSettings.MusicVolume);
        Fade(ambient, scene == GameScene, GameSettings.EffectsVolume);
    }

    void StartVoice(Sound sound, Vector3 position, bool inWorld)
    {
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.transform.position = position;
        voice.spatialBlend = inWorld ? 1f : 0f;
        voice.volume = Gain(GameSettings.EffectsVolume);
        // Sounds that repeat all the time vary a little, so they don't become tiring.
        bool repeats = inWorld || sound == Sound.Footstep;
        voice.pitch = repeats ? UnityEngine.Random.Range(0.94f, 1.06f) : 1f;
        voice.clip = clips[(int)sound];
        voice.Play();
    }

    static void Fade(AudioSource source, bool wanted, GameSetting volume)
    {
        float target = wanted ? Gain(volume) : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime / FadeTime);
        if (wanted && !source.isPlaying) source.Play();
        else if (!wanted && source.isPlaying && source.volume <= 0f) source.Stop();
    }

    /// Hearing is not linear: squaring makes each step of the setting feel the same size.
    static float Gain(GameSetting volume)
    {
        float level = volume.Value / (float)(volume.Choices.Length - 1);
        return level * level;
    }

    AudioSource AddLoop(string clip)
    {
        AudioSource source = AddSource();
        source.clip = Resources.Load<AudioClip>($"Audio/Music/{clip}");
        source.loop = true;
        source.volume = 0f;
        source.priority = 0;
        return source;
    }

    AudioSource AddSource()
    {
        var holder = new GameObject("Voice");
        holder.transform.SetParent(transform, false);
        var source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 6f;
        source.maxDistance = HearingDistance;
        return source;
    }
}
