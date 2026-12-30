using System.Collections.Generic;
using UnityEngine;

/// Moves the machines on the baseplate and shows when they do something: parts move and sparks fly, or the beam stutters on a fail.
/// The parts of a model named move_... move. The next word says how, see `moving` in Tools/Blender/shape_parts.py.
/// Only looks: ore and collisions don't depend on it.
[RequireComponent(typeof(Factory))]
public class MachineMotion : MonoBehaviour
{
    internal enum Kind { Roll, Spin, Float, Press, Kick, Pump, Launch }

    internal class Part
    {
        public Transform Transform;
        public Kind Kind;
        public Bounds Bounds;
        public Vector3 Rest;
        public float Direction;
        public float Angle;
    }

    /// The moving things of one placed item.
    public class Machine
    {
        internal PlacedItem Placed;
        internal readonly List<Part> Parts = new();
        internal Renderer Beam;
        internal Color BeamColor;
        internal float SinceWork = 100f;
        internal float SinceReject = 100f;
        internal bool IsStuttering;
        internal float Seed;
    }

    // Further away nobody sees the small movements. Tall machines move at twice this distance.
    const float NearDistance = 70f;
    const float WorkTime = 0.7f;
    const float RejectTime = 0.5f;
    // However much ore passes, a beam stutters no more often than this.
    const float RejectRest = 1f;
    const float SpinSpeed = 22f;
    const float RollerRadius = 0.6f;
    const float LaunchHeight = 0.5f;
    // Puffs of air per second above each vent.
    const float UpdraftPuffs = 7f;
    const float EffectDistance = 45f;
    // However many machines there are.
    const float MaxBurstsPerSecond = 40f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    // The glow colours of the tiers, see Docs/STYLE_GUIDE.md.
    static readonly Color[] TierColors =
    {
        new Color32(255, 106, 31, 255), new Color32(79, 216, 255, 255), new Color32(61, 255, 110, 255),
        new Color32(180, 76, 255, 255), new Color32(255, 42, 60, 255),
    };

    [Tooltip("One particle system for the sparks of all machines.")]
    [SerializeField] ParticleSystem sparks;
    [Tooltip("One particle system for the dust of placed items and the smoke of furnaces.")]
    [SerializeField] ParticleSystem puffs;

    readonly List<Machine> machines = new();
    MaterialPropertyBlock block;
    Transform view;
    float bursts;

    void Awake() => block = new MaterialPropertyBlock();

    /// Finds what can move in a new item. Factory calls this.
    public void Add(PlacedItem placed)
    {
        var machine = new Machine { Placed = placed, Seed = machines.Count * 1.37f };
        foreach (MeshRenderer renderer in placed.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name.StartsWith("beam"))
            {
                machine.Beam = renderer;
                machine.BeamColor = renderer.sharedMaterial.GetColor(BaseColor);
            }
            if (!PlacedItem.IsMoving(renderer.name)) continue;
            string[] words = renderer.name.Split('_');
            if (words.Length < 2 || !System.Enum.TryParse(words[1], true, out Kind kind))
            {
                Debug.LogWarning($"{placed.name} has a part named {renderer.name}, which is not a kind of movement.");
                continue;
            }
            // Parts with a letter turn against each other.
            float direction = words.Length > 2 && words[2].StartsWith("b") ? -1f : 1f;
            machine.Parts.Add(new Part
            {
                Transform = renderer.transform, Kind = kind, Direction = direction, Rest = renderer.transform.localPosition,
                Bounds = renderer.GetComponent<MeshFilter>().sharedMesh.bounds,
            });
        }
        placed.Machine = machine;
        if (machine.Parts.Count > 0 || machine.Beam != null) machines.Add(machine);
    }

    public void Remove(PlacedItem placed) => machines.Remove(placed.Machine);

    public void Clear() => machines.Clear();

    /// Call when a machine does its job on an ore, and where that happened.
    public void Work(PlacedItem placed, Vector3 position)
    {
        placed.Machine.SinceWork = 0f;
        if (!TakeBurst(position)) return;
        Color color = GetColor(placed.Item);
        switch (placed.Item.Tag)
        {
            case ItemTag.Processor:
                Burst(position, 7, color, 0.6f, 3.2f);
                Puff(position + Vector3.up * 0.3f, Vector3.up * 1.1f, 0.45f, new Color(0.32f, 0.33f, 0.4f, 0.3f));
                break;
            case ItemTag.Upgrader:
                Burst(position, 5, color, 1.4f, 2f);
                break;
            case ItemTag.Mobility:
                Burst(position, 12, color, 1.8f, 3f);
                break;
            default:
                Burst(position, 4, color, 1f, 0.6f);
                Puff(position, Vector3.up * 0.4f, 0.3f, new Color(0.45f, 0.45f, 0.52f, 0.28f));
                break;
        }
    }

    /// Call when an upgrader can do nothing for an ore. Its beam stutters like a failing lamp, in its own colour.
    public void Reject(PlacedItem placed)
    {
        if (placed.Machine.SinceReject >= RejectRest) placed.Machine.SinceReject = 0f;
    }

    /// Dust from under an item that lands on the plate.
    public void Land(PlacedItem placed)
    {
        Vector3 middle = placed.transform.position;
        if (!TakeBurst(middle)) return;
        Vector2 half = (Vector2)placed.Cells.size * 0.5f;
        int count = Mathf.Clamp(Mathf.RoundToInt((half.x + half.y) * 2.5f), 6, 40);
        float size = Mathf.Clamp(half.x * 0.28f, 0.3f, 1.3f);
        for (int i = 0; i < count; i++)
        {
            // A place on the edge of its cells.
            float angle = (i + Random.value) / count * Mathf.PI * 2f;
            var side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float reach = 1f / Mathf.Max(Mathf.Abs(side.x) / half.x, Mathf.Abs(side.y) / half.y);
            var way = new Vector3(side.x, 0f, side.y);
            Puff(middle + way * reach + Vector3.up * 0.1f, way * Random.Range(1.2f, 2.4f) + Vector3.up * 0.4f,
                size * Random.Range(0.7f, 1.2f), new Color(0.42f, 0.43f, 0.5f, 0.42f));
        }
        Burst(middle + Vector3.up * 0.2f, 6, GetColor(placed.Item), half.x * 1.6f, 1.5f);
    }

    void Update()
    {
        BeltSurface.Run(Time.deltaTime);
        bursts = Mathf.Max(0f, bursts - MaxBurstsPerSecond * Time.deltaTime);
        if (view == null)
        {
            if (Camera.main == null) return;
            view = Camera.main.transform;
        }
        foreach (Machine machine in machines)
        {
            machine.SinceWork += Time.deltaTime;
            machine.SinceReject += Time.deltaTime;
            float limit = machine.Placed.Height > 12f ? NearDistance * 2f : NearDistance;
            if ((machine.Placed.transform.position - view.position).sqrMagnitude > limit * limit) continue;
            foreach (Part part in machine.Parts) Move(part, machine);
            if (machine.Placed.Item.MobilityKind == MobilityKind.Updraft) Blow(machine.Placed);
            Stutter(machine);
        }
    }

    /// Air that rises from a vent.
    void Blow(PlacedItem vent)
    {
        if (Random.value > UpdraftPuffs * Time.deltaTime || !TakeBurst(vent.transform.position)) return;
        Vector2 half = (Vector2)vent.Cells.size * 0.32f;
        var place = new Vector3(Random.Range(-half.x, half.x), 0.4f, Random.Range(-half.y, half.y));
        Puff(vent.transform.position + place, Vector3.up * Random.Range(6f, 10f), 0.35f, new Color(0.6f, 0.75f, 0.68f, 0.3f));
        Burst(vent.transform.position + place, 1, GetColor(vent.Item), 0.2f, 7f);
    }

    static void Move(Part part, Machine machine)
    {
        float work = Mathf.Clamp01(machine.SinceWork / WorkTime);
        Vector3 size = part.Bounds.size;
        switch (part.Kind)
        {
            case Kind.Roll:
                // The underside runs along with the belt.
                part.Angle -= (machine.Placed.Item.ConveyorSpeed ?? 2f) / RollerRadius * Mathf.Rad2Deg * Time.deltaTime;
                Turn(part, Quaternion.Euler(part.Angle, 0f, 0f), Vector3.zero);
                break;
            case Kind.Spin:
                part.Angle += part.Direction * SpinSpeed * (1f + 5f * (1f - work)) * Time.deltaTime;
                Turn(part, Quaternion.Euler(0f, part.Angle, 0f), Vector3.zero);
                break;
            case Kind.Float:
                float time = Time.time * 0.9f + machine.Seed + part.Direction;
                Turn(part, Quaternion.Euler(0f, Mathf.Sin(time * 0.6f) * 7f * part.Direction, 0f),
                    Vector3.up * (Mathf.Sin(time) * Mathf.Min(0.35f, size.y * 0.07f)));
                break;
            case Kind.Press:
                // Hangs high, slams down at once and is pulled up again. The model shows it at its lowest.
                float up = work < 0.1f ? 1f - work / 0.1f : Mathf.SmoothStep(0f, 1f, (work - 0.25f) / 0.75f);
                part.Transform.localPosition = part.Rest + Vector3.up * (size.y * 0.22f * up);
                break;
            case Kind.Kick:
                float kick = work < 0.08f ? work / 0.08f : 1f - Mathf.SmoothStep(0f, 1f, (work - 0.08f) / 0.6f);
                part.Transform.localPosition = part.Rest + Vector3.up * (size.y * 0.16f * kick);
                break;
            case Kind.Launch:
                float thrown = work < 0.08f ? work / 0.08f : 1f - Mathf.SmoothStep(0f, 1f, (work - 0.15f) / 0.85f);
                part.Transform.localPosition = part.Rest + Vector3.up * (LaunchHeight * thrown);
                break;
            case Kind.Pump:
                float squeeze = work < 0.15f ? work / 0.15f : 1f - Mathf.SmoothStep(0f, 1f, (work - 0.15f) / 0.85f);
                float scale = 1f - 0.22f * squeeze;
                part.Transform.localScale = new Vector3(1f, scale, 1f);
                part.Transform.localPosition = part.Rest + Vector3.up * (part.Bounds.min.y * (1f - scale));
                break;
        }
    }

    static void Turn(Part part, Quaternion turn, Vector3 offset)
    {
        Vector3 pivot = part.Bounds.center;
        part.Transform.SetLocalPositionAndRotation(part.Rest + pivot - turn * pivot + offset, turn);
    }

    /// Only for a fail: a beam that does its job stays calm.
    void Stutter(Machine machine)
    {
        if (machine.Beam == null) return;
        if (machine.SinceReject >= RejectTime)
        {
            // Without a property block the beam is drawn together with the others again.
            if (machine.IsStuttering) machine.Beam.SetPropertyBlock(null);
            machine.IsStuttering = false;
            return;
        }
        // Out, bright, out, bright.
        bool isOut = (int)(machine.SinceReject / RejectTime * 4f) % 2 == 0;
        Color color = machine.BeamColor * (isOut ? 0.1f : 2.6f);
        color.a = isOut ? 0.03f : 0.85f;
        machine.IsStuttering = true;
        block.SetColor(BaseColor, color);
        machine.Beam.SetPropertyBlock(block);
    }

    bool TakeBurst(Vector3 position)
    {
        if (view == null || bursts > 6f || (position - view.position).sqrMagnitude > EffectDistance * EffectDistance) return false;
        bursts++;
        return true;
    }

    void Burst(Vector3 position, int count, Color color, float sideways, float up)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 way = Random.insideUnitCircle;
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = position + new Vector3(way.x, 0.2f, way.y) * 0.2f,
                velocity = new Vector3(way.x * sideways, up * Random.Range(0.6f, 1.2f), way.y * sideways),
                startColor = color,
            }, 1);
        }
    }

    void Puff(Vector3 position, Vector3 velocity, float size, Color color) => puffs.Emit(new ParticleSystem.EmitParams
    {
        position = position, velocity = velocity, startSize = size, startColor = color, rotation = Random.Range(0f, 360f),
    }, 1);

    static Color GetColor(ItemDefinition item) => TierColors[Mathf.Clamp((int)item.Tier - 1, 0, TierColors.Length - 1)];
}
