using UnityEngine;

// Test-only lifecycle probe; never copied into the distributed skill.
public sealed class ForgeGame : MonoBehaviour
{
    private void Start()
    {
        new GameObject("Entry started");
    }
}
