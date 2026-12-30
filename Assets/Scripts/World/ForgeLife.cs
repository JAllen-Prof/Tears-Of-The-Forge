using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// Brings the hall to life: the hammer, gears, bellows and chains move, the lights flicker and steam escapes.
/// It also knows how much of the forge burns, so the intro can start it from cold. The moving parts are separate
/// objects in ForgeHall.fbx, found by name.
public class ForgeLife : MonoBehaviour
{
    // The hammer: seconds for each part of a stroke, and how far it is lifted.
    const float LiftTime = 7f, HoldTime = 1f, FallTime = 0.38f, RestTime = 6f;
    const float LiftHeight = 17f;
    const float BellowsTime = 7f;
    const float BellowsSqueeze = 0.42f;
    // Degrees per metre that the hammer goes up.
    const float GearTurn = 9f;
    const float FlashTime = 0.5f;

    static readonly int ColdId = Shader.PropertyToID("_ForgeCold");
    static readonly int BreathId = Shader.PropertyToID("_ForgeBreath");
    static readonly Vector3 HearthPosition = new(0f, 0f, 110f);
    static readonly Vector3 AnvilPosition = new(-114f, 0f, -17f);
    static readonly Vector3 HammerPosition = new(-114f, 60f, -17f);
    static readonly Vector3 BellowsPosition = new(66f, 10f, 115f);
    static readonly (string clip, Vector3 position)[] Loops =
    {
        ("Fire", new Vector3(0f, 12f, 118f)),
        ("Fire", new Vector3(-118f, 8f, 117f)),
        ("Molten", new Vector3(-52f, 4f, 121f)),
        ("Molten", new Vector3(121f, 4f, -102f)),
    };

    [SerializeField] Transform model;
    [Tooltip("All point lights of the hall are below this. They flicker, and stay dark where the forge is cold.")]
    [SerializeField] Transform lights;
    [SerializeField] Light strikeFlash;
    [SerializeField] ParticleSystem strikeSparks;
    [Tooltip("Fires a short jet from one of the valves now and then.")]
    [SerializeField] ParticleSystem steam;
    [Tooltip("Where steam escapes. The blue arrow points the way it goes.")]
    [SerializeField] Transform[] valves;
    [Tooltip("Burn only where the forge is hot: embers of the hearth, the channel and the falls.")]
    [SerializeField] ParticleSystem[] embers;
    [Tooltip("Switched off when World Effects is set to Low.")]
    [SerializeField] GameObject[] extras;
    [SerializeField] bool playSounds = true;

    readonly List<(Light light, float brightness, float seed)> fires = new();
    readonly List<(Transform part, Vector3 pivot, float seed)> chains = new();
    readonly List<AudioSource> loops = new();
    float[] emberRates;
    Transform ram, gearA, gearB, gearC, gearD, folds, lid;
    Vector3 pivotA, pivotB, pivotC, pivotD;
    float foldsBottom, foldsHeight, flashSize, breath;
    float stroke, blow, flash, lift;
    // How many times faster than usual this stroke goes.
    float hurry = 1f;
    float nextSteam = 2f, steamLeft, nextChain = 9f;
    Transform valve;

    /// 0 when the whole forge burns, 1 when it is dead. In between, the fire has come this far from the hearth.
    public static float Cold { get; private set; }

    /// How brightly the hearth burns: 0 to 1.
    public static float HearthHeat => GetHeat(HearthPosition);

    /// Raised at the moment the hammer hits.
    public event Action Struck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => SetCold(0f);

    public static void SetCold(float cold)
    {
        Cold = Mathf.Clamp01(cold);
        Shader.SetGlobalFloat(ColdId, Cold);
    }

    /// The same as ForgeHeat in ForgeFire.hlsl.
    static float GetHeat(Vector3 position)
    {
        float distance = new Vector2(position.x - HearthPosition.x, position.z - HearthPosition.z).magnitude;
        return Mathf.SmoothStep(0f, 1f, (Mathf.Lerp(330f, -30f, Cold) - distance) / 24f);
    }

    /// Starts a stroke that hits after this many seconds, even while the forge is still cold.
    public void StrikeIn(float seconds)
    {
        stroke = 0f;
        hurry = (LiftTime + HoldTime + FallTime) / seconds;
    }

    void Awake()
    {
        ram = Find("Ram");
        (gearA, pivotA) = FindPivot("Gear A");
        (gearB, pivotB) = FindPivot("Gear B");
        (gearC, pivotC) = FindPivot("Gear C");
        (gearD, pivotD) = FindPivot("Gear D");
        lid = Find("Bellows Lid");
        folds = Find("Bellows Folds");
        Bounds bounds = folds.GetComponent<MeshFilter>().sharedMesh.bounds;
        foldsBottom = bounds.min.y;
        foldsHeight = bounds.size.y;
        foreach (Transform part in model)
        {
            if (!part.name.StartsWith("Chain") && part.name != "Ladle") continue;
            Bounds hanging = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            chains.Add((part, new Vector3(hanging.center.x, hanging.max.y, hanging.center.z), chains.Count * 1.7f));
        }
        foreach (Light fire in lights.GetComponentsInChildren<Light>())
        {
            if (fire.type == LightType.Point && fire != strikeFlash) fires.Add((fire, fire.intensity, fires.Count * 7.3f));
        }
        flashSize = strikeFlash.intensity;
        emberRates = Array.ConvertAll(embers, e => e.emission.rateOverTime.constant);
    }

    // Not in Awake: GameAudio starts after the first scene has loaded.
    void Start()
    {
        if (!playSounds) return;
        foreach (var (clip, position) in Loops) loops.Add(GameAudio.AddHallLoop(clip, position, transform));
    }

    void OnEnable()
    {
        GameSettings.Changed += ShowExtras;
        ShowExtras();
    }

    void OnDisable() => GameSettings.Changed -= ShowExtras;

    void ShowExtras()
    {
        foreach (GameObject extra in extras) extra.SetActive(GameSettings.WorldEffects.Value == 1);
    }

    void Update()
    {
        MoveHammer();
        MoveBellows();
        Swing();
        BurnLights();
        BlowSteam();
        MakeNoise();
    }

    void MakeNoise()
    {
        foreach (AudioSource loop in loops) GameAudio.SetHallLoop(loop, GetHeat(loop.transform.position));
        if (Cold > 0f) return;
        nextChain -= Time.deltaTime;
        if (nextChain > 0f) return;
        nextChain = Random.Range(14f, 30f);
        PlaySound(Sound.Chain, chains[Random.Range(0, chains.Count)].pivot + Vector3.down * 25f);
    }

    void PlaySound(Sound sound, Vector3 position)
    {
        if (playSounds) GameAudio.PlayInHall(sound, position);
    }

    void MoveHammer()
    {
        const float hit = LiftTime + HoldTime + FallTime;
        float before = stroke;
        // A cold machine stands still, with its hammer down.
        if (hurry != 1f || GetHeat(AnvilPosition) > 0.5f) stroke += Time.deltaTime * hurry;
        if (stroke < LiftTime) lift = LiftHeight * Mathf.SmoothStep(0f, 1f, stroke / LiftTime);
        else if (stroke < LiftTime + HoldTime) lift = LiftHeight;
        else if (stroke < hit)
        {
            float fall = (stroke - LiftTime - HoldTime) / FallTime;
            lift = LiftHeight * (1f - fall * fall);
        }
        else lift = 0f;
        // The intro lifts the hammer faster than the sound, so it stays silent there.
        if (before == 0f && stroke > 0f && hurry == 1f) PlaySound(Sound.Winch, HammerPosition);
        if (before < hit && stroke >= hit) Hit();
        if (stroke >= hit + RestTime) stroke = 0f;

        ram.localPosition = Vector3.up * lift;
        // The wheels carry the weight, so they turn back when it falls.
        Turn(gearA, pivotA, Vector3.right, lift * GearTurn);
        Turn(gearB, pivotB, Vector3.right, -lift * GearTurn * 2f);

        flash = Mathf.Max(0f, flash - Time.deltaTime / FlashTime);
        strikeFlash.enabled = flash > 0f;
        strikeFlash.intensity = flashSize * flash * flash;
    }

    void Hit()
    {
        flash = 1f;
        hurry = 1f;
        strikeSparks.Play();
        if (playSounds) GameAudio.PlayDistant(Sound.HammerStrike);
        Struck?.Invoke();
    }

    void MoveBellows()
    {
        float before = blow;
        blow = Mathf.Repeat(blow + Time.deltaTime / BellowsTime * HearthHeat, 1f);
        // Opens slowly for two thirds of the time, then blows.
        const float turn = 0.66f;
        float open = blow < turn ? Mathf.SmoothStep(0f, 1f, blow / turn) : 1f - Mathf.SmoothStep(0f, 1f, (blow - turn) / 0.2f);
        if (before < turn && blow >= turn) PlaySound(Sound.Bellows, BellowsPosition);
        breath = blow < turn ? 0f : Mathf.Sin(Mathf.Clamp01((blow - turn) / (1f - turn)) * Mathf.PI);
        float size = 1f - BellowsSqueeze * (1f - open);
        folds.localScale = new Vector3(1f, size, 1f);
        folds.localPosition = Vector3.up * (foldsBottom * (1f - size));
        lid.localPosition = Vector3.down * (foldsHeight * (1f - size));
        Turn(gearC, pivotC, Vector3.forward, blow * 360f);
        Turn(gearD, pivotD, Vector3.forward, -blow * 360f);
        Shader.SetGlobalFloat(BreathId, breath);
    }

    void Swing()
    {
        foreach (var (part, pivot, seed) in chains)
        {
            float a = Mathf.Sin(Time.time * 0.55f + seed) * 1.4f, b = Mathf.Sin(Time.time * 0.41f + seed * 2f) * 1f;
            Quaternion swing = Quaternion.Euler(a, 0f, b);
            part.SetLocalPositionAndRotation(pivot - swing * pivot, swing);
        }
    }

    void BurnLights()
    {
        foreach (var (fire, brightness, seed) in fires)
        {
            float heat = GetHeat(fire.transform.position);
            fire.enabled = heat > 0f;
            if (heat <= 0f) continue;
            float flicker = 0.86f + 0.28f * Mathf.PerlinNoise(Time.time * 2.2f, seed);
            bool isHearth = (fire.transform.position - HearthPosition).sqrMagnitude < 50f * 50f;
            fire.intensity = brightness * heat * flicker * (isHearth ? 1f + 0.35f * breath : 1f);
        }
        for (int i = 0; i < embers.Length; i++)
        {
            ParticleSystem.EmissionModule emission = embers[i].emission;
            emission.rateOverTime = emberRates[i] * GetHeat(embers[i].transform.position) * (i == 0 ? 1f + 2f * breath : 1f);
        }
    }

    void BlowSteam()
    {
        if (Cold > 0f || valves.Length == 0) return;
        nextSteam -= Time.deltaTime;
        if (nextSteam <= 0f)
        {
            nextSteam = Random.Range(3f, 7f);
            steamLeft = 1.4f;
            valve = valves[Random.Range(0, valves.Length)];
            PlaySound(Sound.Steam, valve.position);
        }
        if (steamLeft <= 0f) return;
        steamLeft -= Time.deltaTime;
        if (Random.value > Time.deltaTime * 18f) return;
        steam.Emit(new ParticleSystem.EmitParams
        {
            position = valve.position,
            velocity = (valve.forward + Random.insideUnitSphere * 0.25f) * Random.Range(7f, 11f),
        }, 1);
    }

    static void Turn(Transform part, Vector3 pivot, Vector3 axis, float angle)
    {
        Quaternion turn = Quaternion.AngleAxis(angle, axis);
        part.SetLocalPositionAndRotation(pivot - turn * pivot, turn);
    }

    Transform Find(string part)
    {
        Transform found = model.Find(part);
        if (found == null) throw new InvalidOperationException($"ForgeHall.fbx has no part named {part}. Run Tools/Blender/make_forge_hall.py.");
        return found;
    }

    (Transform, Vector3) FindPivot(string part)
    {
        Transform found = Find(part);
        return (found, found.GetComponent<MeshFilter>().sharedMesh.bounds.center);
    }
}
