using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pravidla pro rozmístění přírody kolem trati (stromy, keře, kameny, květiny...).
/// Patří na TrackSpline vedle TrackInfo a TrackBuilder. Generuje se tlačítky v Inspectoru.
/// Vzdálenosti od trati se měří od středové čáry (cesta má poloměr 4,5 m, krajnice končí na 7,5 m).
/// </summary>
[RequireComponent(typeof(TrackInfo))]
public class NatureScatter : MonoBehaviour
{
    public enum Zone { Meadow, Forest, Field, Riverbank, AnyLand }
    public enum ColliderType { None, TreeTrunk, Rock }

    [Serializable]
    public class Rule
    {
        public string name = "Pravidlo";
        public bool enabled = true;
        public GameObject[] prefabs;
        public Zone zone = Zone.Meadow;
        [Tooltip("Počet kusů na 100 m² (v plné hustotě).")]
        public float density = 1f;
        [Tooltip("Náhodné měřítko (min, max).")]
        public Vector2 scale = new Vector2(1f, 1.5f);
        [Tooltip("Nejmenší vzdálenost od středu trati (m).")]
        public float minTrackDistance = 9f;
        [Tooltip("Největší vzdálenost od středu trati (m). 0 = celá mapa.")]
        public float maxTrackDistance = 0f;
        [Tooltip("Do této vzdálenosti od trati plná hustota, dál se řídne (výkon). 0 = všude plná.")]
        public float fullDensityRange = 120f;
        [Tooltip("Hustota daleko od trati (násobek).")]
        [Range(0f, 1f)] public float farDensity = 0.35f;
        [Tooltip("Minimální rozestup od ostatních objektů (m).")]
        public float spacing = 3f;
        [Tooltip("Jen do této vzdálenosti od okraje mapy (m). 0 = kdekoli.")]
        public float maxMapEdgeDistance = 0f;
        [Tooltip("Jen pro Riverbank: jak daleko od vody (m).")]
        public float bankWidth = 5f;
        public ColliderType collider = ColliderType.None;
        [Tooltip("Natočit podle sklonu terénu (kameny, keře).")]
        public bool alignToSlope;
    }

    public int seed = 12345;
    public List<Rule> rules = new List<Rule>();
}
