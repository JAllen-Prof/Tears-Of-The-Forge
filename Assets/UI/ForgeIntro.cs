using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// The opening of a new game: the player's spark relights the dead forge. Plays when a slot has never been played, and
/// again if the player quits halfway. Can be skipped. Otherwise this only fades the scene in.
/// Runs first, because it holds back the menus and controls before they wake up.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(UIDocument))]
public class ForgeIntro : MonoBehaviour
{
    /// One camera move, from its start time until the next shot.
    [Serializable]
    struct Shot
    {
        public float start;
        public Vector3 from, fromLook, to, toLook;
        public float view;
        [Tooltip("Whether the picture dips to black before it.")]
        public bool fades;
    }

    // Seconds. They match the bars of intro_theme in Tools/Audio/make_audio.py: a bar is 3.33 s.
    const float WakeAt = 8.9f, SparkAt = 10f, LeaveAt = 11.4f, IgniteAt = 13.33f, LiftAt = 17f, TitleAt = 20f, TitleEnd = 23.2f;
    const float GlideAt = 23.4f, EndAt = 26.8f;
    const float FadeTime = 0.35f;
    const float NightTime = 0.2f, DawnTime = 0.243f, PlayTime = 0.36f;

    static readonly (float from, float to, string text)[] Lines =
    {
        (0.9f, 3.7f, "The giants left long ago."),
        (4.4f, 7.7f, "Their forge went cold."),
        (9.1f, 12.4f, "One small spark was left."),
    };

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] PlayerMovement playerMovement;
    [Tooltip("The menus and the money display, which stay off during the intro.")]
    [SerializeField] GameObject[] interfaces;
    [SerializeField] DayNightCycle day;
    [SerializeField] ForgeLife forge;
    [SerializeField] Baseplate baseplate;
    [Tooltip("The spark that flies from the player to the hearth. Off until then.")]
    [SerializeField] Transform spark;
    [SerializeField] Vector3 sparkStart = new(0f, 1.2f, 0.3f);
    [SerializeField] Vector3 sparkEnd = new(0f, 8f, 121f);
    [SerializeField] Shot[] shots;

    VisualElement screen, fade, title, topBar, bottomBar;
    Label line;
    Camera view;
    float viewAngle;
    float time;
    float skipping;
    float shake;
    bool playing;
    int shownLine = -1;
    int firstFrames = 2;
    MaterialPropertyBlock block;
    Renderer[] playerParts;

    /// Whether the intro is on screen now.
    public bool IsPlaying => playing;

    /// Seconds since it started.
    public float Seconds => time;

    void Awake()
    {
        playing = PlayerData.IsNewGame;
        if (!playing) return;
        playerCamera.enabled = false;
        playerMovement.enabled = false;
        foreach (GameObject part in interfaces) part.SetActive(false);
        view = playerCamera.GetComponent<Camera>();
        viewAngle = view.fieldOfView;
        block = new MaterialPropertyBlock();
        playerParts = playerMovement.GetComponentsInChildren<Renderer>();
        ForgeLife.SetCold(1f);
    }

    // Not in OnEnable: that runs before the document has made its page.
    void Start()
    {
        screen = GetComponent<UIDocument>().rootVisualElement.Q("screen");
        fade = screen.Q("fade");
        title = screen.Q("title");
        topBar = screen.Q("topBar");
        bottomBar = screen.Q("bottomBar");
        line = screen.Q<Label>("line");
        var skip = screen.Q<Button>("skip");
        skip.clicked += Skip;
        fade.style.opacity = 1f;
        foreach (VisualElement part in new VisualElement[] { title, line, topBar, bottomBar, skip }) part.EnableInClassList("hidden", !playing);
        if (playing) skip.Focus();
    }

    void OnDestroy() => ForgeLife.SetCold(0f);

    void Update()
    {
        // The first frames after loading are long.
        if (firstFrames > 0)
        {
            firstFrames--;
            if (firstFrames == 0 && playing)
            {
                SetGlow(0f, 0f);
                GameAudio.PlayIntroMusic();
            }
            if (playing) MoveCamera();
            return;
        }
        float before = time;
        time += Mathf.Min(Time.deltaTime, 0.1f);
        if (!playing)
        {
            fade.style.opacity = 1f - time / 0.6f;
            if (time >= 0.6f) enabled = false;
            if (time >= 0.6f) screen.AddToClassList("hidden");
            return;
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Skip();
        if (skipping > 0f)
        {
            skipping += Time.deltaTime;
            fade.style.opacity = skipping / FadeTime;
            if (skipping >= FadeTime) Finish(true);
            return;
        }

        bool Passed(float moment) => before < moment && time >= moment;
        if (Passed(WakeAt)) GameAudio.PlayDistant(Sound.Rotate);
        if (Passed(SparkAt))
        {
            spark.gameObject.SetActive(true);
            GameAudio.PlayDistant(Sound.Spark);
        }
        if (Passed(IgniteAt))
        {
            spark.gameObject.SetActive(false);
            GameAudio.PlayDistant(Sound.Ignite);
            shake = 1f;
        }
        if (Passed(LiftAt)) forge.StrikeIn(TitleAt - LiftAt);
        if (Passed(TitleAt))
        {
            GameAudio.PlayDistant(Sound.TitleHit);
            shake = 0.6f;
        }

        if (time >= IgniteAt) ForgeLife.SetCold(Mathf.Lerp(0.9f, 0f, Mathf.Pow(Mathf.InverseLerp(IgniteAt, TitleAt + 0.8f, time), 1.4f)));
        day.TimeOfDay = time < IgniteAt
            ? Mathf.Lerp(NightTime, DawnTime, time / IgniteAt)
            : Mathf.Lerp(DawnTime, PlayTime, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(IgniteAt, GlideAt, time)));
        // The eyes stutter before they stay on.
        float eyes = time < WakeAt ? 0f : time < WakeAt + 0.5f ? Mathf.Round(Mathf.PerlinNoise(time * 14f, 0f)) : 1f;
        SetGlow(eyes, Mathf.InverseLerp(IgniteAt + 1f, IgniteAt + 2.5f, time));
        MoveSpark();
        MoveCamera();
        ShowText();
        if (time >= EndAt) Finish(false);
    }

    void Skip()
    {
        if (playing && skipping <= 0f) skipping = 0.001f;
    }

    void Finish(bool skipped)
    {
        playing = false;
        ForgeLife.SetCold(0f);
        day.TimeOfDay = PlayTime;
        SetGlow(1f, 1f);
        spark.gameObject.SetActive(false);
        view.fieldOfView = viewAngle;
        foreach (VisualElement part in new[] { title, line, topBar, bottomBar, screen.Q("skip") }) part.AddToClassList("hidden");
        foreach (GameObject part in interfaces)
        {
            part.SetActive(true);
            GameAudio.AddClicks(part.GetComponent<UIDocument>());
        }
        playerCamera.enabled = true;
        playerMovement.enabled = true;
        GameAudio.StopIntroMusic();
        // Update now only fades in, which takes no time when the intro ran to its end.
        time = skipped ? 0f : 0.6f;
    }

    void MoveSpark()
    {
        if (time < SparkAt || time >= IgniteAt) return;
        Vector3 hover = sparkStart + new Vector3(0f, 0.75f, 0.55f);
        float leave = Mathf.InverseLerp(LeaveAt, IgniteAt, time);
        Vector3 place = Vector3.Lerp(sparkStart, hover, Mathf.SmoothStep(0f, 1f, (time - SparkAt) / 0.9f));
        place += Vector3.up * (Mathf.Sin(time * 5f) * 0.05f);
        if (leave > 0f)
        {
            float way = leave * leave;
            place = Vector3.Lerp(hover, sparkEnd, way) + Vector3.up * (Mathf.Sin(way * Mathf.PI) * 14f);
        }
        spark.position = place;
        // Grows on the way, or it would be too small to follow.
        spark.localScale = Vector3.one * Mathf.Lerp(1f, 14f, leave * leave);
        spark.Rotate(new Vector3(140f, 220f, 0f) * Time.deltaTime);
    }

    void MoveCamera()
    {
        int index = 0;
        while (index + 1 < shots.Length && time >= shots[index + 1].start) index++;
        Shot shot = shots[index];
        float end = index + 1 < shots.Length ? shots[index + 1].start : GlideAt;
        float way = Mathf.SmoothStep(0f, 1f, (time - shot.start) / (end - shot.start) * 0.5f + 0.25f);
        way = Mathf.InverseLerp(Mathf.SmoothStep(0f, 1f, 0.25f), Mathf.SmoothStep(0f, 1f, 0.75f), way);
        Vector3 position = Vector3.Lerp(shot.from, shot.to, way);
        Quaternion turn = Quaternion.LookRotation(Vector3.Lerp(shot.fromLook, shot.toLook, way) - position);
        float angle = shot.view;
        if (time > GlideAt)
        {
            Pose rest = playerCamera.GetPose();
            float glide = Mathf.InverseLerp(GlideAt, EndAt, time);
            glide = glide * glide * glide * (glide * (6f * glide - 15f) + 10f);
            position = Vector3.Lerp(position, rest.position, glide);
            turn = Quaternion.Slerp(turn, rest.rotation, glide);
            angle = Mathf.Lerp(angle, viewAngle, glide);
        }
        shake = Mathf.Max(0f, shake - Time.deltaTime * 1.1f);
        float strength = shake * shake * 1.6f;
        turn *= Quaternion.Euler((Mathf.PerlinNoise(time * 22f, 1f) - 0.5f) * strength, (Mathf.PerlinNoise(time * 22f, 5f) - 0.5f) * strength, 0f);
        view.transform.SetPositionAndRotation(position, turn);
        view.fieldOfView = angle;

        float dark = 1f - time / 1.2f;
        for (int i = 1; i < shots.Length; i++)
        {
            if (shots[i].fades) dark = Mathf.Max(dark, 1f - Mathf.Abs(time - shots[i].start) / FadeTime);
        }
        fade.style.opacity = dark;
    }

    void ShowText()
    {
        int now = Array.FindIndex(Lines, l => time >= l.from && time < l.to);
        if (now >= 0 && now != shownLine)
        {
            line.text = Lines[now].text;
            shownLine = now;
        }
        line.EnableInClassList("intro__text--shown", now >= 0);
        title.EnableInClassList("intro__title--shown", time >= TitleAt && time < TitleEnd);
        bool open = time >= GlideAt + 1f;
        topBar.EnableInClassList("intro__bar--open", open);
        bottomBar.EnableInClassList("intro__bar--open", open);
    }

    /// How brightly the lights of the player and of the baseplate glow: 0 to 1. At 1 they look as always.
    void SetGlow(float player, float plate)
    {
        foreach (Renderer part in playerParts) SetGlow(part, player);
        SetGlow(baseplate.GetComponent<Renderer>(), plate);
    }

    void SetGlow(Renderer part, float amount)
    {
        Material[] materials = part.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            if (!materials[i].IsKeywordEnabled("_EMISSION")) continue;
            if (amount >= 1f)
            {
                part.SetPropertyBlock(null, i);
                continue;
            }
            block.SetColor(Emission, materials[i].GetColor(Emission) * amount);
            part.SetPropertyBlock(block, i);
        }
    }
}
