using UnityEngine;

/// Keeps an effect around the camera, such as the dust in the air. What it already made stays where it is.
public class FollowCamera : MonoBehaviour
{
    [SerializeField] float ahead = 12f;

    Transform view;

    void LateUpdate()
    {
        if (view == null)
        {
            if (Camera.main == null) return;
            view = Camera.main.transform;
        }
        transform.position = view.position + view.forward * ahead;
    }
}
