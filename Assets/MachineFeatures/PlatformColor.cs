using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlatformColor : MonoBehaviour
{
    [SerializeField] private MeshRenderer surface;
    [SerializeField] private Material purple;
    [SerializeField] private Material gold;

    private bool changed;

    public void TurnGold()
    {
        if (changed)
        {
            return;
        }

        changed = true;
        // Swap the renderer's references. The material assets stay untouched.
        Material[] materials = surface.sharedMaterials;
        for (int index = 0; index < materials.Length; index++)
        {
            if (materials[index] == purple)
            {
                materials[index] = gold;
            }
        }

        surface.sharedMaterials = materials;
    }
}
