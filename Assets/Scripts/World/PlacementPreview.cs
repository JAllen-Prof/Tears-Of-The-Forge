using UnityEngine;

/// The see-through model and outline of one item that is about to be placed.
public class PlacementPreview
{
    const float FollowSpeed = 28f;
    // The bands run just above the lip of the belt, and between its walls.
    const float FlowHeight = 0.28f;
    const float FlowWidth = 1.5f;
    // The bands follow the speed of the belt, but stay readable. In metres per second.
    const float MinFlowSpeed = 1.5f;
    const float MaxFlowSpeed = 4f;
    static readonly int FlowId = Shader.PropertyToID("_Flow");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    readonly Factory factory;
    readonly Material validMaterial;
    readonly GridFrame frame;
    readonly GameObject model;
    readonly Renderer[] renderers;
    // Null for items without a belt.
    readonly Renderer flow;
    readonly MaterialPropertyBlock flowLook = new();
    readonly Color glow = Color.white;
    bool isShown;

    public PlacementPreview(Factory factory, ItemDefinition item, Material validMaterial)
    {
        this.factory = factory;
        this.validMaterial = validMaterial;
        frame = new GridFrame(factory.transform);
        model = new GameObject("Placement Preview");
        model.transform.SetParent(factory.transform, false);
        factory.CreateModel(item, model.transform);
        renderers = model.GetComponentsInChildren<Renderer>();
        if (item.ConveyorSpeed is float speed)
        {
            foreach (Renderer r in renderers)
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m.IsKeywordEnabled("_EMISSION")) glow = m.GetColor(EmissionId);
                }
            }
            flow = CreateFlow(item.Footprint.y);
            flowLook.SetVector(FlowId, new Vector4(item.Footprint.y, Mathf.Clamp(speed, MinFlowSpeed, MaxFlowSpeed)));
        }
        model.SetActive(false);
    }

    /// A flat sheet over the belt. Its shader draws the bands.
    Renderer CreateFlow(float length)
    {
        GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sheet.name = "Belt Flow";
        Object.Destroy(sheet.GetComponent<Collider>());
        sheet.transform.SetParent(model.transform, false);
        sheet.transform.localPosition = Vector3.up * FlowHeight;
        sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        sheet.transform.localScale = new Vector3(FlowWidth, length, 1f);
        var renderer = sheet.GetComponent<Renderer>();
        renderer.sharedMaterial = factory.BeltFlowMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return renderer;
    }

    public void Show(RectInt cells, int rotation, Material material)
    {
        // The outline snaps at once; the model glides after it.
        Pose pose = factory.GetPose(cells, rotation);
        float follow = isShown ? 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime) : 1f;
        model.transform.SetPositionAndRotation(
            Vector3.Lerp(model.transform.position, pose.position, follow),
            Quaternion.Slerp(model.transform.rotation, pose.rotation, follow));
        isShown = true;
        model.SetActive(true);
        frame.Show(pose.position, cells.size, material);

        if (flow != null)
        {
            // White stands out on the red of a place where it doesn't fit.
            // A vector, because SetColor would convert the glow, which is linear already.
            flowLook.SetVector(ColorId, material == validMaterial ? glow : Color.white);
            flow.SetPropertyBlock(flowLook);
        }

        foreach (Renderer r in renderers)
        {
            if (r.sharedMaterial == material) continue;
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                // Glowing parts keep their colour, so the lip shows which way a belt runs.
                if (!materials[i].IsKeywordEnabled("_EMISSION")) materials[i] = material;
            }
            r.sharedMaterials = materials;
        }
    }

    public void Hide()
    {
        isShown = false;
        // Already gone when the scene is closing.
        if (model != null) model.SetActive(false);
        frame.Hide();
    }

    public void Destroy()
    {
        if (model != null) Object.Destroy(model);
        frame.Destroy();
    }
}
