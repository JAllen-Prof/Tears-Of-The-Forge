using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// Runs the factory: mines drop ore, belts carry it, upgraders raise its value when it touches their beam and
/// processors sell it. Teleporters and gates notice it with a scan line.
/// Ore is moved by code instead of physics, so large factories stay fast and nothing jams.
/// It has momentum: BeltMotion decides how belts change its velocity. Ore that lands on the baseplate is lost.
[RequireComponent(typeof(Factory))]
public class OreFlow : MonoBehaviour
{
    // Heights match Tools/Blender/item_shapes.py.
    const float BeltHeight = 0.21f;
    const float OreRadius = 0.17f;
    const float OreHalfSize = 0.2f;
    const float WallHeight = 0.54f;
    public const float BeltHalfWidth = 1f;
    // How far ore can drift from the middle of a belt before its edge or wall stops it.
    const float BeltRim = 0.6f;

    const float Gravity = -14f;
    const float PadSpeed = 2f;
    const float PadReach = 0.3f;
    const float FirstOreDelay = 0.5f;
    const float StuckDistance = 0.75f;
    const float StuckTime = 6f;
    // Stops ore from circling forever in a loop of belts.
    const float MaxAge = 180f;
    const float RemoveBelowY = -25f;
    // A longer frame is split up, or fast ore could cross a gate in one step and never be pushed.
    const float MaxStepTime = 0.025f;

    // However much ore there is, so sparks never cost much.
    const float MaxSparksPerSecond = 60f;
    // From the middle of the ore to its top.
    const float SparkHeight = 0.23f;
    // At each end of a teleporter.
    const int TeleportSparks = 2;

    [SerializeField] GameObject oreModel;
    [Tooltip("One particle system for the sparks of all ore.")]
    [SerializeField] ParticleSystem sparks;

    readonly List<Ore> ores = new();
    ObjectPool<Ore> pool;
    Factory factory;
    MachineMotion motion;
    Material[] plainMaterials;
    float sparksWanted;
    readonly List<PlacedItem> receivers = new();
    // Which receiver gets the next ore, for each colour of teleporters.
    readonly int[] turns = new int[Channels.All.Count];

    public int Count => ores.Count;
    public IReadOnlyList<Ore> Ores => ores;

    void Awake()
    {
        factory = GetComponent<Factory>();
        motion = GetComponent<MachineMotion>();
        plainMaterials = oreModel.GetComponentInChildren<MeshRenderer>().sharedMaterials;
        pool = new ObjectPool<Ore>(
            () =>
            {
                Transform model = Instantiate(oreModel, transform).transform;
                return new Ore { Transform = model, Renderer = model.GetComponentInChildren<MeshRenderer>() };
            },
            ore => ore.Transform.gameObject.SetActive(true),
            ore =>
            {
                ore.Transform.gameObject.SetActive(false);
                ore.Forget();
            });
    }

    void OnEnable() => PlayerData.WasReset += Clear;

    void OnDisable() => PlayerData.WasReset -= Clear;

    void Update()
    {
        RunMines();
        double earned = 0;
        // Shares the sparks out when there is too much ore for all of them.
        float sparkChance = Time.deltaTime * Mathf.Min(1f, MaxSparksPerSecond / Mathf.Max(1f, sparksWanted));
        sparksWanted = 0f;
        for (int i = ores.Count - 1; i >= 0; i--)
        {
            Ore ore = ores[i];
            if (Advance(ore, Time.deltaTime, ref earned))
            {
                ore.Transform.position = ore.Position;
                sparksWanted += ore.Source.OreSparks;
                if (Random.value < ore.Source.OreSparks * sparkChance) Spark(ore);
                continue;
            }
            pool.Release(ore);
            ores[i] = ores[^1];
            ores.RemoveAt(ores.Count - 1);
        }
        // Once per frame, because every change in money redraws the interface.
        if (earned > 0) PlayerData.Earn(earned);
    }

    void RunMines()
    {
        foreach (PlacedItem placed in factory.Items)
        {
            // An item that is being moved is switched off.
            if (placed.Item.Tag != ItemTag.Mine || !placed.isActiveAndEnabled) continue;
            placed.OreTimer += Time.deltaTime;
            float interval = Mathf.Max(0.1f, placed.Item.SecondsPerOre);
            if (!placed.HasDroppedOre && placed.OreTimer < FirstOreDelay) continue;
            if (placed.HasDroppedOre && placed.OreTimer < interval) continue;
            placed.OreTimer = 0f;
            placed.HasDroppedOre = true;
            Drop(placed);
        }
    }

    void Spark(Ore ore)
    {
        var spark = new ParticleSystem.EmitParams
        {
            position = ore.Position + new Vector3(Random.Range(-0.18f, 0.18f), SparkHeight, Random.Range(-0.18f, 0.18f)),
            velocity = ore.Velocity * 0.5f + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1f), Random.Range(-0.2f, 0.2f)),
            startColor = ore.Look.SparkColor,
        };
        sparks.Emit(spark, 1);
    }

    void Drop(PlacedItem mine)
    {
        Ore ore = pool.Get();
        ore.Position = mine.transform.TransformPoint(mine.Item.OreOutput);
        ore.Velocity = Vector3.zero;
        ore.Value = mine.Item.OreValue;
        ore.Source = mine.Item;
        ore.Tags.UnionWith(mine.Item.OreTags);
        OreLook look = OreLook.Of(mine.Item, plainMaterials);
        if (ore.Look != look) ore.Renderer.sharedMaterials = look.Materials;
        ore.Look = look;
        ore.StuckPosition = ore.Position;
        ore.Transform.SetPositionAndRotation(ore.Position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        ores.Add(ore);
        GameAudio.PlayAt(Sound.OreDrop, ore.Position);
        motion.Work(mine, ore.Position);
    }

    bool Advance(Ore ore, float deltaTime, ref double earned)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime / MaxStepTime));
        for (int i = 0; i < steps; i++)
        {
            if (!Step(ore, deltaTime / steps, ref earned)) return false;
        }
        return true;
    }

    /// Moves one ore and lets machines notice it. Returns false when it is gone.
    bool Step(Ore ore, float deltaTime, ref double earned)
    {
        Vector3 from = ore.Position;
        if (!Move(ore, deltaTime, ref earned)) return false;
        PlacedItem left = factory.GetItemAt(from), entered = factory.GetItemAt(ore.Position);
        if (ore.Touching != null && ore.Touching != left && ore.Touching != entered) ore.Touching = null;
        Notice(ore, left, from);
        if (entered != left) Notice(ore, entered, from);
        return true;
    }

    /// Runs a machine once when ore starts to touch its beam or scan line.
    void Notice(Ore ore, PlacedItem machine, Vector3 from)
    {
        if (machine == null) return;
        if (!machine.IsSensed(from, ore.Position, OreHalfSize))
        {
            if (ore.Touching == machine) ore.Touching = null;
            return;
        }
        if (ore.Touching == machine) return;
        ore.Touching = machine;
        if (machine.Item.Tag == ItemTag.Upgrader)
        {
            Upgrade(ore, machine);
            return;
        }
        switch (machine.Item.ConveyorKind)
        {
            case ConveyorKind.Sender:
                Teleport(ore, machine);
                break;
            case ConveyorKind.CountGate:
                ore.Scans.TryGetValue(machine, out int scans);
                ore.Scans[machine] = ++scans;
                if (scans % machine.Record.Every == 0) ore.PushedBy = machine;
                break;
            case ConveyorKind.SortingGate:
                PlacedRecord wanted = machine.Record;
                if (ore.Value >= wanted.MinValue || ore.Tags.Contains(wanted.tag ?? "")) ore.PushedBy = machine;
                break;
        }
    }

    /// To the receivers of the same colour in turn. Without one, the sender is just a belt and the ore rides on.
    void Teleport(Ore ore, PlacedItem sender)
    {
        int channel = sender.Record.Channel;
        receivers.Clear();
        foreach (PlacedItem placed in factory.Items)
        {
            if (placed.Item.ConveyorKind == ConveyorKind.Receiver && placed.Record.Channel == channel && placed.isActiveAndEnabled) receivers.Add(placed);
        }
        if (receivers.Count == 0) return;
        Transform exit = receivers[turns[channel]++ % receivers.Count].transform;
        for (int i = 0; i < TeleportSparks; i++) Spark(ore);
        ore.Position = new Vector3(exit.position.x, factory.transform.position.y + BeltHeight + OreRadius, exit.position.z);
        ore.Velocity = exit.forward * ore.Velocity.magnitude;
        ore.Touching = ore.PushedBy = null;
        for (int i = 0; i < TeleportSparks; i++) Spark(ore);
    }

    void Upgrade(Ore ore, PlacedItem upgrader)
    {
        ItemDefinition item = upgrader.Item;
        double before = ore.Value;
        int tags = ore.Tags.Count;
        if (item.UpgradeKind == UpgradeKind.Stepped)
        {
            // The cap is the limit, so every pass counts.
            if (ore.Value < item.ValueCap) ore.Value = System.Math.Min(item.ValueCap, ore.Value + item.AddedValue);
        }
        else if (CanUpgrade(ore, upgrader))
        {
            ore.UpgradedBy.Add(upgrader);
            if (item.UpgradeKind == UpgradeKind.Additive) ore.Value += item.AddedValue;
            else ore.Value *= item.ValueMultiplier;
        }
        ore.Tags.UnionWith(item.OreTags);
        if (ore.Value != before || ore.Tags.Count != tags)
        {
            motion.Work(upgrader, ore.Position);
            return;
        }
        // The use limit or value cap is reached.
        motion.Reject(upgrader);
        GameAudio.PlayAt(Sound.Reject, ore.Position);
    }

    /// Returns false when it is gone: sold, stuck, on the baseplate, or fallen off the world.
    bool Move(Ore ore, float deltaTime, ref double earned)
    {
        ore.Age += deltaTime;
        if (ore.Age > MaxAge || ore.Position.y < RemoveBelowY || IsStuck(ore, deltaTime)) return false;

        PlacedItem below = factory.GetItemAt(ore.Position);
        if (IsSolid(below, ore.Position)) return false;
        bool onItem = below != null;
        float rest = factory.transform.position.y + OreRadius + (onItem ? BeltHeight : 0f);
        bool supported = onItem || factory.IsOverPlate(ore.Position);

        // Ore below the surface has dropped past an edge, so it keeps falling.
        if (!supported || ore.Position.y > rest + 0.01f || ore.Position.y < rest - BeltHeight - OreRadius)
        {
            ore.Velocity.y += Gravity * deltaTime;
            Vector3 next = ore.Position + ore.Velocity * deltaTime;
            PlacedItem ahead = factory.GetItemAt(next);
            if (ahead != null && ahead != below && next.y < factory.transform.position.y + WallHeight + OreRadius
                && ahead.IsWalledFrom(ore.Position))
            {
                // Bounces off dead and drops down along the wall.
                ore.Velocity.x = ore.Velocity.z = 0f;
                next = new Vector3(ore.Position.x, next.y, ore.Position.z);
            }
            if (supported && ore.Position.y >= rest && next.y <= rest)
            {
                if (!onItem) return false;
                next.y = rest;
                ore.Velocity.y = 0f;
            }
            ore.Position = next;
            return true;
        }

        if (!onItem) return false;
        ore.Position.y = rest;
        return below.Item.Tag == ItemTag.Processor
            ? MoveToPad(ore, below, deltaTime, ref earned)
            : MoveOnBelt(ore, below, deltaTime);
    }

    bool MoveToPad(Ore ore, PlacedItem pad, float deltaTime, ref double earned)
    {
        Vector3 target = pad.transform.position;
        target.y = ore.Position.y;
        ore.Position = Vector3.MoveTowards(ore.Position, target, PadSpeed * deltaTime);
        if ((ore.Position - target).sqrMagnitude > PadReach * PadReach) return true;
        earned += ore.Value * pad.Item.SellMultiplier;
        GameAudio.PlayAt(Sound.OreSold, ore.Position);
        motion.Work(pad, ore.Position);
        return false;
    }

    bool MoveOnBelt(Ore ore, PlacedItem belt, float deltaTime)
    {
        Transform t = belt.transform;
        if (ore.PushedBy != belt) ore.PushedBy = null;
        bool isPushed = ore.PushedBy != null;
        ore.Velocity = BeltMotion.OnBelt(ore.Velocity, isPushed ? belt.PushDirection : t.forward, belt.Item.ConveyorSpeed ?? 0f, deltaTime);
        float side = Vector3.Dot(ore.Position - t.position, t.right);
        float sideways = Vector3.Dot(ore.Velocity, t.right);
        if (!isPushed && Mathf.Abs(side) >= BeltRim && side * sideways > 0f) ore.Velocity -= t.right * sideways;
        if (isPushed)
        {
            // Fast ore must not shoot past a gate that pushes it aside.
            float along = Vector3.Dot(ore.Velocity, t.forward);
            if (Vector3.Dot(ore.Position - t.position, t.forward) >= BeltRim && along > 0f) ore.Velocity -= t.forward * along;
        }
        Vector3 next = ore.Position + ore.Velocity * deltaTime;

        // Wait at the edge of anything ore can't pass through.
        PlacedItem ahead = factory.GetItemAt(next);
        if (IsSolid(ahead, next) || (ahead != null && ahead != belt && ahead.IsWalledFrom(ore.Position)))
        {
            ore.Velocity = Vector3.zero;
            return true;
        }
        ore.Position = next;
        return true;
    }

    static bool CanUpgrade(Ore ore, PlacedItem upgrader)
    {
        int uses = 0;
        foreach (PlacedItem other in ore.UpgradedBy)
        {
            if (other == upgrader) return false;
            if (other.Item == upgrader.Item) uses++;
        }
        return uses < upgrader.Item.UseLimit;
    }

    /// Ore can't enter mines, decorations, mobility items or the pillars beside an upgrader's belt.
    static bool IsSolid(PlacedItem placed, Vector3 position)
    {
        if (placed == null) return false;
        switch (placed.Item.Tag)
        {
            case ItemTag.Mine:
            case ItemTag.Decoration:
            case ItemTag.Mobility:
                return true;
            case ItemTag.Upgrader:
                Transform t = placed.transform;
                return Mathf.Abs(Vector3.Dot(position - t.position, t.right)) > BeltHalfWidth;
            default:
                return false;
        }
    }

    static bool IsStuck(Ore ore, float deltaTime)
    {
        if ((ore.Position - ore.StuckPosition).sqrMagnitude > StuckDistance * StuckDistance)
        {
            ore.StuckPosition = ore.Position;
            ore.StuckAge = 0f;
        }
        ore.StuckAge += deltaTime;
        return ore.StuckAge > StuckTime;
    }

    void Clear()
    {
        foreach (Ore ore in ores) pool.Release(ore);
        ores.Clear();
        sparks.Clear();
    }
}
