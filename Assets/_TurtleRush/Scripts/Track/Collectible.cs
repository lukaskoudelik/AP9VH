using System.Collections;
using UnityEngine;

/// <summary>
/// Sběratelný předmět (např. salátový list / mušle). Přidá body závodníkovi, který ho sebere.
/// Collider musí být Trigger. Po čase se znovu objeví (respawnTime 0 = jednorázový).
/// </summary>
[RequireComponent(typeof(Collider))]
public class Collectible : MonoBehaviour
{
    public int points = 5;
    public float rotateSpeed = 90f;
    public float respawnTime = 8f;

    Collider col;
    Renderer[] renderers;

    void Awake()
    {
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Update() => transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);

    void OnTriggerEnter(Collider other)
    {
        RacerProgress racer = other.GetComponentInParent<RacerProgress>();
        if (racer == null) return;

        racer.collectedPoints += points;

        if (respawnTime <= 0f) { Destroy(gameObject); return; }
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        SetVisible(false);
        yield return new WaitForSeconds(respawnTime);
        SetVisible(true);
    }

    void SetVisible(bool visible)
    {
        col.enabled = visible;
        foreach (Renderer r in renderers) r.enabled = visible;
    }
}
