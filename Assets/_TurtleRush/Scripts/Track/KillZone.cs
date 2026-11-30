using UnityEngine;

/// <summary>
/// Velký Trigger pod tratí (voda, propast). Kdo do něj spadne, vrátí se na poslední checkpoint.
/// </summary>
[RequireComponent(typeof(Collider))]
public class KillZone : MonoBehaviour
{
    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        RacerProgress racer = other.GetComponentInParent<RacerProgress>();
        if (racer != null && RaceManager.Instance != null)
            RaceManager.Instance.RespawnRacer(racer);
    }
}
