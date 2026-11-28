using UnityEngine;

[DisallowMultipleComponent]
public sealed class ImpactReporter : MonoBehaviour
{
    [SerializeField] private ImpactAudio impactAudio;
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        impactAudio.PlayImpact(body, collision);
    }
}
