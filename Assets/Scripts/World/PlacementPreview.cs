using UnityEngine;

/// The see-through model and outline of one item that is about to be placed.
public class PlacementPreview
{
    const float FollowSpeed = 28f;

    readonly Factory factory;
    readonly GridFrame frame;
    readonly GameObject model;
    readonly Renderer[] renderers;
    bool isShown;

    public PlacementPreview(Factory factory, ItemDefinition item)
    {
        this.factory = factory;
        frame = new GridFrame(factory.transform);
        model = new GameObject("Placement Preview");
        model.transform.SetParent(factory.transform, false);
        factory.CreateModel(item, model.transform);
        renderers = model.GetComponentsInChildren<Renderer>();
        model.SetActive(false);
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

        foreach (Renderer r in renderers)
        {
            if (r.sharedMaterial == material) continue;
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                // Glowing parts keep their colour, so the arrows show which way a belt runs.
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
