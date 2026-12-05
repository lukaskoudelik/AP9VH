using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Na začátku scény postaví závodníky na startovní pozice (potomci Start_1, Start_2, ...).
/// Hráč stojí na Start_1, AI na dalších. Díky tomu nemusíte želvy ve scéně ručně umisťovat.
/// </summary>
[DefaultExecutionOrder(-200)]
public class StartGrid : MonoBehaviour
{
    void Awake()
    {
        // když závodníky vytváří RaceSpawner, postaví je na start sám
        if (FindFirstObjectByType<RaceSpawner>() != null) return;

        var spots = new List<Transform>();
        foreach (Transform t in transform) spots.Add(t);
        spots = spots.OrderBy(t => t.name).ToList();
        if (spots.Count == 0) return;

        var racers = FindObjectsByType<RacerProgress>(FindObjectsSortMode.None)
                        .OrderByDescending(r => r.isPlayer).ThenBy(r => r.name).ToList();
        for (int i = 0; i < racers.Count && i < spots.Count; i++)
        {
            Transform r = racers[i].transform;
            r.SetPositionAndRotation(spots[i].position, spots[i].rotation);
            var rb = r.GetComponent<Rigidbody>();
            if (rb != null) { rb.position = spots[i].position; rb.rotation = spots[i].rotation; }
        }
    }
}
