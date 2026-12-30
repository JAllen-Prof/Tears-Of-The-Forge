using UnityEngine;

/// How belts push things, shared by ore and the player. A belt never sets a velocity: it bends the one
/// something already has toward its own, so things swing around a corner instead of snapping to it.
public static class BeltMotion
{
    /// How far something slides on in its old direction while a belt turns it, in metres.
    /// Belts are 2 m wide, so 1 m brings it from the edge to the middle of the next belt at any speed.
    const float TurnDistance = 1f;

    /// How quickly the floor stops something that comes off a belt. Higher is shorter.
    const float FloorGrip = 10f;

    /// The new velocity of something lying on a belt that moves in a direction.
    public static Vector3 OnBelt(Vector3 velocity, Vector3 direction, float beltSpeed, float deltaTime)
    {
        // Half the belt's speed as a minimum, or something lying still would never start moving.
        float rate = Mathf.Max(velocity.magnitude, beltSpeed * 0.5f) / TurnDistance;
        return Vector3.Lerp(velocity, direction * beltSpeed, 1f - Mathf.Exp(-rate * deltaTime));
    }

    /// The new velocity of something sliding over a floor that doesn't move.
    public static Vector3 OnFloor(Vector3 velocity, float deltaTime) => velocity * Mathf.Exp(-FloorGrip * deltaTime);
}
