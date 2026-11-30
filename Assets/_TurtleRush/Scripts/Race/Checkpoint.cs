using UnityEngine;

/// <summary>
/// Neviditelná brána přes trať (Box Collider jako Trigger). Modrá osa Z musí mířit ve směru jízdy –
/// podle ní se želva otočí po respawnu. Pořadí checkpointů se nastavuje v RaceManageru.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [HideInInspector] public int index;
    [Tooltip("Výška nad středem checkpointu, kam se závodník vrátí.")]
    public float respawnHeight = 1f;

    public Vector3 RespawnPosition => transform.position + Vector3.up * respawnHeight;
    public Quaternion RespawnRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        RacerProgress racer = other.GetComponentInParent<RacerProgress>();
        if (racer != null && RaceManager.Instance != null)
            RaceManager.Instance.OnCheckpointPassed(racer, this);
    }

    void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = index == 0 ? new Color(1f, 0.2f, 0.2f, 0.35f) : new Color(1f, 0.85f, 0f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        if (box != null) Gizmos.DrawCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, transform.forward * 3f);
    }
}
