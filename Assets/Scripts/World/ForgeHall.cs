using UnityEngine;

/// The parts of the hall that follow the edge of the baseplate as it grows: a flight of steps on every side and
/// a stone under every pylon. The hall itself is made by Tools/Blender/make_forge_hall.py.
public class ForgeHall : MonoBehaviour
{
    /// The floor of the hall, below the buildable surface.
    public const float FloorHeight = -1.2f;
    /// Nothing in the middle of the hall hangs lower than this.
    public const float ClearHeight = 105f;

    const float FootingHeight = 0.36f;

    [SerializeField] Baseplate baseplate;
    [Tooltip("One for each side: north, east, south and west.")]
    [SerializeField] Transform[] steps;
    [Tooltip("One for each corner.")]
    [SerializeField] Transform[] footings;

    void OnEnable()
    {
        baseplate.Resized += Arrange;
        Arrange(baseplate.Size);
    }

    void OnDisable() => baseplate.Resized -= Arrange;

    void Arrange(int size)
    {
        float half = size * 0.5f;
        for (int i = 0; i < steps.Length; i++)
        {
            Quaternion side = Quaternion.Euler(0f, 90f * i, 0f);
            steps[i].SetLocalPositionAndRotation(side * new Vector3(0f, FloorHeight, half + Baseplate.RimWidth), side);
        }
        float width = baseplate.PylonWidth;
        for (int i = 0; i < footings.Length; i++)
        {
            Quaternion corner = Quaternion.Euler(0f, 90f * i, 0f);
            float offset = half + width * 0.5f;
            footings[i].localPosition = corner * new Vector3(offset, FloorHeight, offset);
            footings[i].localScale = new Vector3(width * 1.12f, FootingHeight, width * 1.12f);
        }
    }
}
