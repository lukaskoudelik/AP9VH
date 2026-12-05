using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Údaje o trati načtené z plánku (vytváří ho Turtle Rush > Import Track).
/// Používají ho další nástroje: generátor silnice, malování terénu, rozmístění vegetace.
/// </summary>
public class TrackInfo : MonoBehaviour
{
    public string trackId = "Track01";
    public float baseHeight = 10f;
    public float waterLevel = 9f;
    public float trackLength;
    [Tooltip("Úseky trati, které vedou po mostě (0–1 = podíl délky okruhu).")]
    public List<Vector2> bridges = new List<Vector2>();
    [Tooltip("Mapa biomů přes celý terén: louka / les / voda / pole.")]
    public Texture2D biomeMap;
    public Terrain terrain;
}
