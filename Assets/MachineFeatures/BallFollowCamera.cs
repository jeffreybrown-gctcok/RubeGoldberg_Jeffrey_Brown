using UnityEngine;

[DisallowMultipleComponent]
public sealed class BallFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 viewOffset = new Vector3(13f, 4f, -8f);
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, -1.8f, 0f);
    [SerializeField, Min(0.01f)] private float smoothTime = 0.16f;

    private Vector3 focus;
    private Vector3 focusVelocity;

    private void OnEnable()
    {
        focus = target.position;
        FrameBall();
    }

    private void LateUpdate()
    {
        focus = Vector3.SmoothDamp(focus, target.position, ref focusVelocity, smoothTime);
        FrameBall();
    }

    private void FrameBall()
    {
        // Smooth a shared focus point so the view and camera position stay in sync.
        transform.position = focus + viewOffset;
        transform.rotation = Quaternion.LookRotation(focus + lookOffset - transform.position, Vector3.up);
    }
}
