using UnityEngine;

/// <summary>
/// Attach this scene service once. It returns Rigidbody characters that fall
/// below the world to the player spawn, preventing a permanent fall-through.
/// </summary>
public sealed class FallSafetyReset : MonoBehaviour
{
    const float ResetHeight = -15f;
    Transform spawn;

    void Awake() => spawn = FindAnyObjectByType<PlayerSpawnMarker>()?.transform;

    void FixedUpdate()
    {
        if (spawn == null) return;
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>())
        {
            if (body.isKinematic || body.transform.position.y > ResetHeight) continue;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = spawn.position + Vector3.up;
        }
    }
}
