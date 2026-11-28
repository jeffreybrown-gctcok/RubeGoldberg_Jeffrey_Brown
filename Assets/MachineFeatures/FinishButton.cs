using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class FinishButton : MonoBehaviour
{
    [SerializeField] private MeshRenderer cap;
    [SerializeField] private ParticleSystem fireworks;
    [SerializeField, Min(0f)] private float pressDistance = 0.18f;
    [SerializeField, Min(0f)] private float resetDelaySeconds = 5f;

    private bool pressed;

    public void Press()
    {
        if (pressed)
        {
            return;
        }

        pressed = true;

        // Move a visual copy of the cap, leaving the existing collider in place.
        GameObject depressedCap = new GameObject("Depressed Cap");
        depressedCap.layer = cap.gameObject.layer;
        depressedCap.transform.SetParent(cap.transform, false);
        depressedCap.transform.localPosition = Vector3.down * pressDistance;
        depressedCap.AddComponent<MeshFilter>().sharedMesh = cap.GetComponent<MeshFilter>().sharedMesh;
        MeshRenderer copy = depressedCap.AddComponent<MeshRenderer>();
        copy.sharedMaterials = cap.sharedMaterials;
        cap.enabled = false;

        fireworks.Play(true);
        StartCoroutine(ResetAfterCelebration());
    }

    private IEnumerator ResetAfterCelebration()
    {
        // Let the celebration play before reloading the machine for a fresh run.
        yield return new WaitForSecondsRealtime(resetDelaySeconds);
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
