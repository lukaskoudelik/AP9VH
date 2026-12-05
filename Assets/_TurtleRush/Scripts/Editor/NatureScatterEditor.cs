using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NatureScatter))]
public class NatureScatterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var ns = (NatureScatter)target;
        EditorGUILayout.HelpBox("1) Načíst výchozí pravidla  2) Rozmístit. Pravidla jde upravovat a rozmístit znovu.", MessageType.Info);
        if (GUILayout.Button("Načíst výchozí pravidla (Quaternius)")) { Undo.RecordObject(ns, "Rules"); NatureDefaults.Fill(ns); EditorUtility.SetDirty(ns); }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Rozmístit", GUILayout.Height(30))) NatureScatterGenerator.Scatter(ns);
        if (GUILayout.Button("Smazat", GUILayout.Height(30))) NatureScatterGenerator.Clear(ns);
        GUILayout.EndHorizontal();
        GUILayout.Space(8);
        DrawDefaultInspector();
    }
}

public static class NatureDefaults
{
    const string F = "Assets/_TurtleRush/Models/Nature/";

    static GameObject[] M(params string[] names)
    {
        var list = new List<GameObject>();
        foreach (string n in names)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(F + n + ".fbx");
            if (go != null) list.Add(go); else Debug.LogWarning("Chybí model " + n);
        }
        return list.ToArray();
    }
    static string[] Range(string prefix, int from, int to)
    {
        var r = new List<string>();
        for (int i = from; i <= to; i++) r.Add(prefix + i);
        return r.ToArray();
    }

    static NatureScatter.Rule R(string name, NatureScatter.Zone zone, GameObject[] p, float density, float sMin, float sMax,
                                float minD, float maxD, float spacing, NatureScatter.ColliderType col = NatureScatter.ColliderType.None,
                                bool slope = false, float bank = 5f)
        => new NatureScatter.Rule
        {
            name = name, zone = zone, prefabs = p, density = density, scale = new Vector2(sMin, sMax),
            minTrackDistance = minD, maxTrackDistance = maxD, spacing = spacing, collider = col, alignToSlope = slope, bankWidth = bank
        };

    public static void Fill(NatureScatter ns)
    {
        var trunk = NatureScatter.ColliderType.TreeTrunk;
        var rock = NatureScatter.ColliderType.Rock;
        string[] pines = Range("Pine_", 1, 5), commons = Range("CommonTree_", 1, 5), deads = Range("DeadTree_", 1, 5),
                 twisted = Range("TwistedTree_", 1, 5), rocks = Range("Rock_Medium_", 1, 3);
        string[] pebbles = { "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Round_4", "Pebble_Round_5",
                             "Pebble_Square_1", "Pebble_Square_2", "Pebble_Square_3", "Pebble_Square_4", "Pebble_Square_5", "Pebble_Square_6" };
        string[] grass = { "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wispy_Short", "Grass_Wispy_Tall" };
        string[] flowers = { "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single", "Clover_1", "Clover_2" };

        ns.rules = new List<NatureScatter.Rule>
        {
            // --- bývalý les: jen řídké stromy (hustý les zrušen kvůli výkonu) ---
            R("Les – řídké stromy",  NatureScatter.Zone.Forest, M(pines[0], pines[1], pines[2], commons[0], commons[1]), 0.07f, 1.3f, 2.2f, 10f, 0f, 7f, trunk),
            R("Les – keře",          NatureScatter.Zone.Forest, M("Bush_Common", "Fern_1"), 0.12f, 0.9f, 1.5f, 8f, 60f, 3f),

            // --- louka ---
            R("Louka – stromy",    NatureScatter.Zone.Meadow, M(commons),  0.045f, 1.2f, 2.0f, 11f, 0f, 7f, trunk),
            R("Louka – podzimní stromy", NatureScatter.Zone.Meadow, M(twisted), 0.012f, 1.0f, 1.6f, 11f, 0f, 10f, trunk),
            R("Louka – keře",      NatureScatter.Zone.Meadow, M("Bush_Common", "Bush_Common_Flowers"), 0.18f, 0.9f, 1.6f, 8.5f, 70f, 3f),
            R("Louka – květiny",   NatureScatter.Zone.Meadow, M(flowers),  0.45f, 0.9f, 1.5f, 5.5f, 40f, 1.4f),
            R("Louka – trsy trávy",NatureScatter.Zone.Meadow, M(grass),    0.8f, 1.0f, 1.7f, 5.2f, 30f, 1.2f),
            R("Louka – balvany",   NatureScatter.Zone.Meadow, M(rocks),    0.03f, 1.2f, 3.0f, 10f, 0f, 5f, rock, true),

            // --- řeka ---
            R("Břeh – kameny",     NatureScatter.Zone.Riverbank, M(rocks),   0.5f, 0.9f, 2.2f, 8f, 0f, 2.5f, rock, true, 4f),
            R("Břeh – oblázky",    NatureScatter.Zone.Riverbank, M(pebbles), 0.8f, 1.2f, 2.2f, 6f, 60f, 1.4f, NatureScatter.ColliderType.None, true, 5f),
            R("Břeh – rákosí",     NatureScatter.Zone.Riverbank, M("Grass_Wispy_Tall", "Grass_Common_Tall", "Plant_7_Big"), 1.3f, 1.3f, 2.2f, 6f, 0f, 1.2f, NatureScatter.ColliderType.None, false, 3f),

            // --- pole ---
            R("Pole – vysoká tráva", NatureScatter.Zone.Field, M("Grass_Wispy_Tall", "Grass_Wispy_Short", "Grass_Common_Tall"), 1.4f, 1.1f, 1.8f, 5.5f, 45f, 1.1f),
            R("Pole – osamělé stromy", NatureScatter.Zone.Field, M(twisted), 0.012f, 1.1f, 1.7f, 12f, 0f, 12f, trunk),

            // --- okraj trati: přírodní hranice ---
            R("Okraj trati – kameny", NatureScatter.Zone.AnyLand, M(rocks),   1.8f, 1.0f, 1.9f, 8.3f, 10.5f, 2f, rock, true),
            R("Okraj trati – keře",   NatureScatter.Zone.AnyLand, M("Bush_Common"), 0.9f, 0.9f, 1.4f, 9.5f, 12f, 2.5f),
            R("Okraj trati – oblázky",NatureScatter.Zone.AnyLand, M(pebbles), 1.1f, 1.1f, 2.0f, 6.5f, 9f, 1.4f, NatureScatter.ColliderType.None, true),

        };
        foreach (var r in ns.rules) r.fullDensityRange = 0f;
    }
}

public static class NatureScatterGenerator
{
    const int Grid = 512;

    public static void Clear(NatureScatter ns)
    {
        var info = ns.GetComponent<TrackInfo>();
        GameObject root = GameObject.Find(info.trackId + "_Nature");
        if (root != null) Undo.DestroyObjectImmediate(root);
    }

    public static void Scatter(NatureScatter ns)
    {
        var tb = ns.GetComponent<TrackBuilder>();
        if (tb == null) { Debug.LogError("NatureScatter potřebuje TrackBuilder na stejném objektu."); return; }
        if (!TrackGenerator.Prepare(tb, out TrackInfo info, out _, out List<TrackGenerator.Sample> samples)) return;
        if (info.biomeMap == null) { Debug.LogError("TrackInfo nemá přiřazenou mapu biomů."); return; }

        Terrain terr = info.terrain;
        Vector3 o = terr.transform.position;
        float size = terr.terrainData.size.x, cell = size / Grid;

        EditorUtility.DisplayProgressBar("Příroda", "Připravuji mapy…", 0f);
        int[,] biome = TrackGenerator.ReadBiomes(info.biomeMap, Grid);
        float[,] water = TrackGenerator.WaterDistance(biome, Grid, cell);
        float[,] track = TrackGenerator.DistanceField(samples, terr, Grid, cell, 0.5f, 220f, out _);

        Clear(ns);
        var root = new GameObject(info.trackId + "_Nature");
        Undo.RegisterCreatedObjectUndo(root, "Scatter Nature");

        var rng = new System.Random(ns.seed);
        var hash = new Dictionary<long, List<Vector4>>(); // xz + poloměr
        int total = 0;

        try
        {
            for (int ri = 0; ri < ns.rules.Count; ri++)
            {
                var r = ns.rules[ri];
                if (!r.enabled || r.prefabs == null || r.prefabs.Length == 0 || r.density <= 0f) continue;
                EditorUtility.DisplayProgressBar("Příroda", r.name, (float)ri / ns.rules.Count);

                var parent = new GameObject(r.name);
                parent.transform.SetParent(root.transform, false);

                float area = size * size;
                if (r.maxTrackDistance > 0f) area = Mathf.Min(area, samples.Count * tb.sampleSpacing * 2f * r.maxTrackDistance);
                int target = Mathf.CeilToInt(r.density * area / 100f);
                if (r.maxMapEdgeDistance > 0f) target = Mathf.CeilToInt(r.density * 4f * size * r.maxMapEdgeDistance / 100f);
                int attempts = target * (r.maxMapEdgeDistance > 0f ? 12 : 6), placed = 0;

                for (int a = 0; a < attempts && placed < target; a++)
                {
                    Vector3 p;
                    if (r.maxTrackDistance > 0f)
                    {
                        // vzorkovat jen u trati (rychlejší)
                        var sm = samples[rng.Next(samples.Count)];
                        float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                        float d = Mathf.Lerp(r.minTrackDistance, r.maxTrackDistance, (float)rng.NextDouble());
                        p = sm.pos + sm.right * side * d + sm.fwd * (float)(rng.NextDouble() * 2 - 1) * tb.sampleSpacing * 2f;
                    }
                    else p = new Vector3(o.x + (float)rng.NextDouble() * size, 0f, o.z + (float)rng.NextDouble() * size);

                    int gx = Mathf.Clamp((int)((p.x - o.x) / cell), 0, Grid - 1);
                    int gz = Mathf.Clamp((int)((p.z - o.z) / cell), 0, Grid - 1);
                    if (gx < 2 || gz < 2 || gx > Grid - 3 || gz > Grid - 3) continue;

                    // zóna
                    int b = biome[gz, gx];
                    float wd = water[gz, gx];
                    bool ok;
                    switch (r.zone)
                    {
                        case NatureScatter.Zone.Forest: ok = b == 1; break;
                        case NatureScatter.Zone.Meadow: ok = b == 0 && wd > 6f; break;
                        case NatureScatter.Zone.Field: ok = b == 3; break;
                        case NatureScatter.Zone.Riverbank: ok = b != 2 && wd > 0.3f && wd < r.bankWidth; break;
                        default: ok = b != 2 && wd > 1f; break;
                    }
                    if (!ok) continue;

                    // vzdálenost od okraje mapy
                    if (r.maxMapEdgeDistance > 0f)
                    {
                        float ed = Mathf.Min(Mathf.Min(p.x - o.x, o.x + size - p.x), Mathf.Min(p.z - o.z, o.z + size - p.z));
                        if (ed > r.maxMapEdgeDistance) continue;
                    }

                    // vzdálenost od trati
                    float td = track[gz, gx];
                    if (td < r.minTrackDistance) continue;
                    if (r.maxTrackDistance > 0f && td > r.maxTrackDistance) continue;
                    if (r.fullDensityRange > 0f && td > r.fullDensityRange && rng.NextDouble() > r.farDensity) continue;

                    // rozestup
                    if (!Free(hash, p, r.spacing)) continue;

                    // výška a sklon terénu
                    p.y = terr.SampleHeight(p) + o.y;
                    if (p.y < info.waterLevel - 0.2f) continue;

                    GameObject prefab = r.prefabs[rng.Next(r.prefabs.Length)];
                    if (prefab == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                    float s = Mathf.Lerp(r.scale.x, r.scale.y, (float)rng.NextDouble());
                    Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    if (r.alignToSlope)
                    {
                        Vector3 n = terr.terrainData.GetInterpolatedNormal((p.x - o.x) / size, (p.z - o.z) / size);
                        rot = Quaternion.FromToRotation(Vector3.up, n) * rot;
                    }
                    go.transform.SetPositionAndRotation(p - Vector3.up * 0.05f, rot * prefab.transform.localRotation);
                    go.transform.localScale = prefab.transform.localScale * s;
                    AddCollider(go, r.collider, s);
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

                    Mark(hash, p, r.spacing);
                    placed++;
                }
                total += placed;
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        Debug.Log($"Příroda rozmístěna: {total} objektů.");
    }

    static void AddCollider(GameObject go, NatureScatter.ColliderType type, float scale)
    {
        int wall = TrackGenerator.Layer("Wall");
        switch (type)
        {
            case NatureScatter.ColliderType.TreeTrunk:
                // samostatný svislý objekt, aby nevadilo případné natočení modelu z FBX
                var holder = new GameObject("TrunkCollider") { layer = wall };
                holder.transform.SetParent(go.transform, false);
                holder.transform.rotation = Quaternion.identity;
                float k = 1f / Mathf.Max(0.0001f, holder.transform.lossyScale.x);
                var cap = holder.AddComponent<CapsuleCollider>();
                cap.radius = 0.35f * scale * k;
                cap.height = 4f * scale * k;
                cap.center = new Vector3(0f, 2f * scale * k, 0f);
                break;
            case NatureScatter.ColliderType.Rock:
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                    mf.gameObject.layer = wall;
                }
                break;
        }
    }

    static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

    static bool Free(Dictionary<long, List<Vector4>> hash, Vector3 p, float r)
    {
        const float C = 4f;
        int cx = Mathf.FloorToInt(p.x / C), cz = Mathf.FloorToInt(p.z / C);
        int span = Mathf.CeilToInt((r + 6f) / C);
        for (int x = cx - span; x <= cx + span; x++)
            for (int z = cz - span; z <= cz + span; z++)
                if (hash.TryGetValue(Key(x, z), out var list))
                    foreach (var q in list)
                    {
                        float min = (r + q.w) * 0.5f;
                        float dx = p.x - q.x, dz = p.z - q.z;
                        if (dx * dx + dz * dz < min * min) return false;
                    }
        return true;
    }

    static void Mark(Dictionary<long, List<Vector4>> hash, Vector3 p, float r)
    {
        const float C = 4f;
        long k = Key(Mathf.FloorToInt(p.x / C), Mathf.FloorToInt(p.z / C));
        if (!hash.TryGetValue(k, out var list)) hash[k] = list = new List<Vector4>();
        list.Add(new Vector4(p.x, 0f, p.z, r));
    }
}
