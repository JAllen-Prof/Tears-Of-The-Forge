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
    HammerStrike,
    Ignite,
    Spark,
    TitleHit,
    Steam,
    Bellows,
    Winch,
    Chain,
    Reject,
    Spring,
    Whoosh,
    Infuse,
    Blink,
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
    // The hall is huge, so its own sounds carry across all of it. They have voices of their own, so machines never cut them off.
    const float HallDistance = 190f;
    const int HallVoiceCount = 6;
    // However many machines there are, the same sound repeats no faster than this.
    const float WorldGap = 0.09f;
    // An upgrader that can do nothing meets ore all the time, so that is heard less often.
    const float RejectGap = 0.35f;

    // The songs of the factory, which play in a random order: the clip in Assets/Resources/Audio/Music and its name for the player.
    static readonly (string clip, string title)[] Songs =
    {
        ("MorningTheme", "Embers of the Morning"),
        ("GameplayTheme", "The Steady Hammer"),
        ("HornsOfGod", "Horns of God"),
        ("CinderWaltz", "Cinder Waltz"),
    };

    static GameAudio instance;

    readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
    readonly AudioSource[] voices = new AudioSource[VoiceCount];
    readonly AudioSource[] hallVoices = new AudioSource[HallVoiceCount];
    readonly Dictionary<Sound, (Vector3 position, float distance)> waiting = new();
    readonly float[] lastPlayed = new float[Enum.GetValues(typeof(Sound)).Length];
    readonly List<Sound> played = new();
    AudioSource menuMusic;
    readonly AudioSource[] gameMusic = new AudioSource[Songs.Length];
    // Songs that have not played since all of them did.
    readonly List<int> songsLeft = new();
    int song;
    bool isAnnounced;
    AudioSource ambient;
    AudioSource introMusic;
    bool isIntro;
    Transform listener;
    int nextVoice;
    int nextHallVoice;
    bool clicked;
    bool playedInterfaceSound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartUp()
    {
        SongsStarted = 0;
        var root = new GameObject("Game Audio");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameAudio>();
    }

    /// The name of the song that plays in the factory.
    public static string SongTitle => instance != null ? Songs[instance.song].title : "";

    /// Goes up when a song starts in the factory. SongPopup then shows its title.
    public static int SongsStarted { get; private set; }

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
        if (sound == Sound.Reject && Time.unscaledTime - instance.lastPlayed[(int)sound] < RejectGap) return;
        float distance = (position - instance.listener.position).sqrMagnitude;
        if (distance > HearingDistance * HearingDistance) return;
        // Only the nearest one is heard when many machines make the same sound together.
        if (instance.waiting.TryGetValue(sound, out var other) && other.distance <= distance) return;
        instance.waiting[sound] = (position, distance);
    }

    /// For things far away in the hall that are heard everywhere. Unlike Play, it never replaces the click of a button.
    public static void PlayDistant(Sound sound)
    {
        if (instance != null) instance.StartVoice(sound, Vector3.zero, false);
    }

    /// For the forge itself: comes from its place in the hall, and is still heard on the other side.
    public static void PlayInHall(Sound sound, Vector3 position)
    {
        if (instance == null) return;
        AudioSource voice = instance.hallVoices[instance.nextHallVoice];
        instance.nextHallVoice = (instance.nextHallVoice + 1) % HallVoiceCount;
        voice.transform.position = position;
        voice.volume = Gain(GameSettings.EffectsVolume);
        voice.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
        voice.clip = instance.clips[(int)sound];
        voice.Play();
    }

    /// Adds a sound that never stops, such as a fire, to a place in the hall. The clip is in Assets/Resources/Audio/Hall.
    /// It starts silent: call SetHallLoop every frame.
    public static AudioSource AddHallLoop(string clip, Vector3 position, Transform parent)
    {
        AudioSource source = AddSource(parent);
        source.transform.position = position;
        MakeHallSource(source);
        source.clip = Resources.Load<AudioClip>($"Audio/Hall/{clip}");
        if (source.clip == null) Debug.LogError($"There is no sound Assets/Resources/Audio/Hall/{clip}.");
        // Two fires never crackle at the same moment.
        else source.time = UnityEngine.Random.value * source.clip.length * 0.99f;
        source.loop = true;
        source.volume = 0f;
        source.Play();
        return source;
    }

    /// strength is 0 to 1, for example how brightly a fire burns.
    public static void SetHallLoop(AudioSource source, float strength)
    {
        float target = Gain(GameSettings.EffectsVolume) * strength;
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime / FadeTime);
    }

    /// Plays the music of the intro instead of the usual music, until StopIntroMusic.
    public static void PlayIntroMusic()
    {
        if (instance == null) return;
        instance.isIntro = true;
        instance.introMusic.time = 0f;
        instance.introMusic.Play();
    }

    public static void StopIntroMusic()
    {
        if (instance != null) instance.isIntro = false;
    }

    /// Lets the buttons of a menu click. Needed only for menus that are switched on after the scene has loaded.
    public static void AddClicks(UIDocument document)
    {
        if (instance == null) return;
        VisualElement root = document.rootVisualElement;
        root.RegisterCallback<ClickEvent>(instance.OnPressed, TrickleDown.TrickleDown);
        root.RegisterCallback<NavigationSubmitEvent>(instance.OnPressed, TrickleDown.TrickleDown);
    }

    void Awake()
    {
        foreach (Sound sound in Enum.GetValues(typeof(Sound)))
        {
            clips[(int)sound] = Resources.Load<AudioClip>($"Audio/Sfx/{sound}");
            if (clips[(int)sound] == null) Debug.LogError($"There is no sound Assets/Resources/Audio/Sfx/{sound}.");
        }
        for (int i = 0; i < voices.Length; i++) voices[i] = AddSource(transform);
        for (int i = 0; i < hallVoices.Length; i++)
        {
            hallVoices[i] = AddSource(transform);
            MakeHallSource(hallVoices[i]);
        }
        menuMusic = AddLoop("MenuTheme");
        for (int i = 0; i < Songs.Length; i++) gameMusic[i] = AddLoop(Songs[i].clip);
        ambient = AddLoop("Ambient");
        introMusic = AddLoop("IntroTheme");
        introMusic.loop = false;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        waiting.Clear();
        isIntro = false;
        if (scene.name == GameScene) NextSong();
        AudioListener found = FindAnyObjectByType<AudioListener>();
        listener = found != null ? found.transform : null;
        foreach (UIDocument document in FindObjectsByType<UIDocument>())
        {
            AddClicks(document);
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
        ChooseSong();
        for (int i = 0; i < gameMusic.Length; i++)
        {
            Fade(gameMusic[i], scene == GameScene && !isIntro && i == song, GameSettings.MusicVolume);
        }
        if (!isAnnounced && gameMusic[song].isPlaying && !isIntro)
        {
            isAnnounced = true;
            SongsStarted++;
        }
        Fade(ambient, scene == GameScene && ForgeLife.Cold < 0.5f, GameSettings.EffectsVolume);
        if (isIntro) introMusic.volume = Gain(GameSettings.MusicVolume);
        else Fade(introMusic, false, GameSettings.MusicVolume);
    }

    /// Moves on near the end of a song, so the two fade into each other.
    void ChooseSong()
    {
        AudioSource source = gameMusic[song];
        if (source.isPlaying && source.time >= source.clip.length - FadeTime) NextSong();
    }

    /// A random one, but all of them play before one comes back, and never the same twice in a row.
    void NextSong()
    {
        if (songsLeft.Count == 0)
        {
            for (int i = 0; i < Songs.Length; i++) songsLeft.Add(i);
        }
        int pick;
        do pick = UnityEngine.Random.Range(0, songsLeft.Count);
        while (songsLeft[pick] == song && SongsStarted > 0 && songsLeft.Count > 1);
        song = songsLeft[pick];
        songsLeft.RemoveAt(pick);
        // It may still be fading out from before.
        gameMusic[song].Stop();
        isAnnounced = false;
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
        AudioSource source = AddSource(transform);
        source.clip = Resources.Load<AudioClip>($"Audio/Music/{clip}");
        source.loop = true;
        source.volume = 0f;
        source.priority = 0;
        return source;
    }

    static void MakeHallSource(AudioSource source)
    {
        source.spatialBlend = 1f;
        // Something this large is never heard on one side only.
        source.spread = 70f;
        source.minDistance = 15f;
        source.maxDistance = HallDistance;
        source.priority = 32;
    }

    static AudioSource AddSource(Transform parent)
    {
        var holder = new GameObject("Voice");
        holder.transform.SetParent(parent, false);
        var source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 6f;
        source.maxDistance = HearingDistance;
        return source;
    }
}
