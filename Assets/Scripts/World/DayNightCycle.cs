using UnityEngine;

/// Moves the sun across the sky and changes the light, sky and haze with it. At night the same light is the moon.
/// Lights inside the hall don't depend on it, apart from Hearth, which grows stronger as it gets dark.
public class DayNightCycle : MonoBehaviour
{
    // How high the sun gets, in degrees. Low enough to shine through the windows onto the baseplate.
    const float NoonHeight = 38f;

    [SerializeField] Light sun;
    [Tooltip("A soft light from the hearth that keeps the whole hall readable, without shadows.")]
    [SerializeField] Light hearth;
    [Tooltip("Minutes for a whole day and night. 0 uses the Day Length from the settings menu.")]
    [SerializeField, Min(0f)] float minutesPerDay;
    [Tooltip("The time when a slot is opened: 0 is midnight, 0.25 sunrise, 0.5 noon and 0.75 sunset.")]
    [SerializeField, Range(0f, 1f)] float startTime = 0.36f;

    [Header("From midnight to midnight")]
    [SerializeField] Gradient sunColor;
    [SerializeField] Gradient skyTop;
    [SerializeField] Gradient skyHorizon;
    [SerializeField] Gradient ambientSky;
    [SerializeField] Gradient ambientSides;
    [SerializeField] Gradient ambientGround;
    [SerializeField] Gradient haze;
    [SerializeField] float sunIntensity = 2.6f;
    [SerializeField] float moonIntensity = 0.7f;
    [SerializeField] Color moonColor = new(0.55f, 0.68f, 1f);
    [SerializeField] float hearthByDay = 0.45f;
    [SerializeField] float hearthAtNight = 0.75f;

    static readonly int SunDirection = Shader.PropertyToID("_ForgeSunDirection");
    static readonly int ShaftColor = Shader.PropertyToID("_ForgeSunColor");

    Material sky;
    float time;

    /// 0 is midnight, 0.25 sunrise, 0.5 noon and 0.75 sunset.
    public float TimeOfDay
    {
        get => time;
        set
        {
            time = Mathf.Repeat(value, 1f);
            Apply();
        }
    }

    public float MinutesPerDay
    {
        get => minutesPerDay > 0f ? minutesPerDay : GameSettings.DayMinutes;
        set => minutesPerDay = value;
    }

    void Awake()
    {
        // A copy, so playing in the Editor never edits the shared material.
        sky = new Material(RenderSettings.skybox);
        RenderSettings.skybox = sky;
        TimeOfDay = startTime;
    }

    void OnDestroy() => Destroy(sky);

    void Update() => TimeOfDay = time + Time.deltaTime / (MinutesPerDay * 60f);

    void Apply()
    {
        // Rises in the east, stands in the south at noon and sets in the west. North is +Z, where the hearth is.
        float angle = (time - 0.25f) * 2f * Mathf.PI;
        float tilt = NoonHeight * Mathf.Deg2Rad;
        var toSun = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * Mathf.Sin(tilt), -Mathf.Sin(angle) * Mathf.Cos(tilt));
        bool isDay = toSun.y >= 0f;
        // Both lights fade out at the horizon, where they change places.
        float height = Mathf.Clamp01(Mathf.Abs(toSun.y) / 0.2f);
        sun.transform.rotation = Quaternion.LookRotation(isDay ? -toSun : toSun);
        sun.color = isDay ? sunColor.Evaluate(time) : moonColor;
        // Without shadows the walls would not stop the light.
        float blocked = GameSettings.Shadows.Value == 0 ? 0.3f : 1f;
        sun.intensity = Mathf.Max(0.01f, height * (isDay ? sunIntensity : moonIntensity) * blocked);

        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.3f, toSun.y));
        hearth.intensity = Mathf.Lerp(hearthAtNight, hearthByDay, daylight) * ForgeLife.HearthHeat;
        // For the shafts of light in the windows. Moonlight makes faint ones.
        Shader.SetGlobalVector(SunDirection, sun.transform.forward);
        Shader.SetGlobalColor(ShaftColor, sun.color.linear * (height * (isDay ? 1f : 0.35f)));
        RenderSettings.ambientSkyColor = ambientSky.Evaluate(time);
        RenderSettings.ambientEquatorColor = ambientSides.Evaluate(time);
        RenderSettings.ambientGroundColor = ambientGround.Evaluate(time);
        RenderSettings.fogColor = haze.Evaluate(time);
        // Metal reflects the sky, which was captured by day.
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.25f, 0.8f, daylight);

        sky.SetColor("_Top", skyTop.Evaluate(time));
        sky.SetColor("_Horizon", skyHorizon.Evaluate(time));
        sky.SetVector("_SunDirection", toSun);
        sky.SetColor("_SunColor", sunColor.Evaluate(time) * 2f);
        sky.SetColor("_MoonColor", moonColor * (1f - daylight));
        sky.SetFloat("_Stars", 1f - daylight);
    }
}
