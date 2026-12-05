using UnityEngine;

/// <summary>
/// Nastavení generátoru trati. Patří na objekt TrackSpline (vedle TrackInfo).
/// Samotné generování dělají tlačítka v Inspectoru (TrackBuilderEditor).
/// Silnice je vidět jako namalovaná hlína/štěrk na terénu, jezdí se po neviditelném
/// collideru trati. Mimo trať je terén pomalejší a za krajnicí stojí neviditelná stěna.
/// </summary>
[RequireComponent(typeof(TrackInfo))]
public class TrackBuilder : MonoBehaviour
{
    [Header("Trať")]
    [Tooltip("Šířka vyjeté cesty (m).")]
    public float roadWidth = 9f;
    [Tooltip("Pruh trávy mezi cestou a hranicí (m). Jezdí se po něm pomaleji.")]
    public float vergeWidth = 3f;
    [Tooltip("Hustota vzorkování křivky (m). Menší = hladší, pomalejší generování.")]
    public float sampleSpacing = 1f;

    [Header("Hranice trati")]
    [Tooltip("Neviditelné stěny podél trati. Vypnuto = hranici tvoří jen pomalejší tráva a později stromy, kameny apod.")]
    public bool invisibleWalls = false;
    public float wallHeight = 3f;
    public float wallSegmentLength = 4f;
    [Tooltip("Rychlost mimo vyjetou cestu (násobek). 1 = bez zpomalení.")]
    [Range(0.2f, 1f)] public float offroadSpeed = 0.6f;

    [Header("Závod")]
    public int totalLaps = 2;
    [Tooltip("Vzdálenost mezi checkpointy (m).")]
    public float checkpointSpacing = 60f;
    [Tooltip("Vzdálenost mezi body trasy AI (m).")]
    public float waypointSpacing = 12f;

    [Header("Mosty")]
    [Tooltip("O kolik je most širší než cesta (m).")]
    public float bridgeExtraWidth = 1.5f;
    public Material bridgeMaterial;

    [Header("Terén")]
    [Tooltip("Šířka plynulého přechodu srovnaného terénu do kopců (m).")]
    public float flattenFalloff = 10f;

    [Header("Okolí mapy")]
    [Tooltip("Jak daleko od okraje mapy stojí neviditelná hranice (m). Hned za ní začíná les na okolních kopcích.")]
    public float borderWallInset = 4f;
    [Tooltip("Nejvyšší kopce v okolí (m).")]
    public float surroundingHeight = 120f;
    [Tooltip("Stromy na okolních kopcích. Prázdné = smrky a listnáče z Models/Nature.")]
    public GameObject[] surroundingTrees;
    [Tooltip("Počet stromů na jednom okolním terénu.")]
    public int treesPerTerrain = 1500;
    [Tooltip("Hustota mlhy (0 = bez mlhy). Mlha schová konec světa v dálce.")]
    public float fogDensity = 0.003f;
    public Color fogColor = new Color(0.72f, 0.8f, 0.88f);

    [Header("Textury terénu (Terrain Layers)")]
    public TerrainLayer grass;
    public TerrainLayer dirt;
    public TerrainLayer gravel;
    public TerrainLayer sand;
    public TerrainLayer forestFloor;
    public TerrainLayer fieldGrass;
}
