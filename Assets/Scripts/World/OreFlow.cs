using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// Runs the factory: mines drop ore, belts carry it, upgraders raise its value and processors sell it.
/// Ore is moved by code instead of physics, so large factories stay fast and nothing jams.
/// It has momentum: BeltMotion decides how belts change its velocity. Ore that lands on the baseplate is lost.
[RequireComponent(typeof(Factory))]
public class OreFlow : MonoBehaviour
{
    // Heights match Tools/Blender/item_shapes.py.
    const float BeltHeight = 0.21f;
    const float OreRadius = 0.17f;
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

    [SerializeField] GameObject oreModel;

    class Ore
    {
        public Transform Transform;
        public Vector3 Position;
        public Vector3 Velocity;
        public double Value;
        public float Age;
        public Vector3 StuckPosition;
        public float StuckAge;
        public readonly HashSet<PlacedItem> UpgradedBy = new();
    }

    readonly List<Ore> ores = new();
    ObjectPool<Ore> pool;
    Factory factory;

    public int Count => ores.Count;

    void Awake()
    {
        factory = GetComponent<Factory>();
        pool = new ObjectPool<Ore>(
            () => new Ore { Transform = Instantiate(oreModel, transform).transform },
            ore => ore.Transform.gameObject.SetActive(true),
            ore =>
            {
                ore.Transform.gameObject.SetActive(false);
                ore.UpgradedBy.Clear();
            });
    }

    void OnEnable() => PlayerData.WasReset += Clear;

    void OnDisable() => PlayerData.WasReset -= Clear;

    void Update()
    {
        RunMines();
        double earned = 0;
        for (int i = ores.Count - 1; i >= 0; i--)
        {
            Ore ore = ores[i];
            if (Step(ore, Time.deltaTime, ref earned))
            {
                ore.Transform.position = ore.Position;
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

    void Drop(PlacedItem mine)
    {
        Ore ore = pool.Get();
        ore.Position = mine.transform.TransformPoint(mine.Item.OreOutput);
        ore.Velocity = Vector3.zero;
        ore.Value = mine.Item.OreValue;
        ore.Age = 0f;
        ore.StuckPosition = ore.Position;
        ore.StuckAge = 0f;
        ore.Transform.SetPositionAndRotation(ore.Position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        ores.Add(ore);
        GameAudio.PlayAt(Sound.OreDrop, ore.Position);
    }

    /// Moves one ore. Returns false when it is gone: sold, stuck, on the baseplate, or fallen off the world.
    bool Step(Ore ore, float deltaTime, ref double earned)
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
        return false;
    }

    bool MoveOnBelt(Ore ore, PlacedItem belt, float deltaTime)
    {
        Transform t = belt.transform;
        ore.Velocity = BeltMotion.OnBelt(ore.Velocity, t, belt.Item.ConveyorSpeed ?? 0f, deltaTime);
        float side = Vector3.Dot(ore.Position - t.position, t.right);
        float sideways = Vector3.Dot(ore.Velocity, t.right);
        if (Mathf.Abs(side) >= BeltRim && side * sideways > 0f) ore.Velocity -= t.right * sideways;
        Vector3 next = ore.Position + ore.Velocity * deltaTime;

        // Wait at the edge of anything ore can't pass through.
        PlacedItem ahead = factory.GetItemAt(next);
        if (IsSolid(ahead, next) || (ahead != null && ahead != belt && ahead.IsWalledFrom(ore.Position)))
        {
            ore.Velocity = Vector3.zero;
            return true;
        }
        ore.Position = next;

        bool passedMiddle = Vector3.Dot(ore.Position - t.position, t.forward) >= 0f;
        if (belt.Item.Tag == ItemTag.Upgrader && passedMiddle && CanUpgrade(ore, belt) && ore.UpgradedBy.Add(belt))
        {
            ore.Value *= belt.Item.ValueMultiplier;
        }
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

    /// Ore can't enter mines, decorations or the pillars beside an upgrader's belt.
    static bool IsSolid(PlacedItem placed, Vector3 position)
    {
        if (placed == null) return false;
        switch (placed.Item.Tag)
        {
            case ItemTag.Mine:
            case ItemTag.Decoration:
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
    }
}
