using UnityEngine;

[DisallowMultipleComponent]
public sealed class BallContacts : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        // Only this component, attached to the Ball, can activate these responses.
        Collider surface = collision.collider;
        if (surface.TryGetComponent(out PlatformColor platform))
        {
            platform.TurnGold();
        }

        if (surface.TryGetComponent(out FinishButton button))
        {
            button.Press();
        }
    }
}
