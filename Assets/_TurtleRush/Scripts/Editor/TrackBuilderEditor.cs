using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

[CustomEditor(typeof(TrackBuilder))]
public class TrackBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var b = (TrackBuilder)target;
        GUILayout.Space(10);
        EditorGUILayout.HelpBox("Postavit vše = srovnat terén, trať, hranice, mosty, checkpointy, AI a start. " +
                                "Malování terénu potřebuje vyplněné Terrain Layers (aspoň grass a dirt).", MessageType.Info);
        if (GUILayout.Button("Postavit vše", GUILayout.Height(32))) TrackGenerator.BuildAll(b);
        if (GUILayout.Button("Namalovat terén")) TrackGenerator.PaintTerrain(b);
        if (GUILayout.Button("Vytvořit okolí mapy (kopce, les, mlha, hranice)")) WorldBorderGenerator.Build(b);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Jen srovnat terén")) TrackGenerator.FlattenTerrain(b);
        if (GUILayout.Button("Smazat vygenerované")) TrackGenerator.Clear(b);
        GUILayout.EndHorizontal();
    }
}

public static class TrackGenerator
{
    internal struct Sample { public Vector3 pos, fwd, right; public float t; public bool bridge; }

    // ------------------------------------------------------------ společné
    internal static bool Prepare(TrackBuilder b, out TrackInfo info, out SplineContainer c, out List<Sample> s)
    {
        info = b.GetComponent<TrackInfo>();
        c = b.GetComponent<SplineContainer>();
        s = null;
        if (c == null || info == null || info.terrain == null)
        {
            Debug.LogError("TrackBuilder: chybí SplineContainer, TrackInfo nebo odkaz na Terrain.", b);
            return false;
        }
        float len = c.CalculateLength();
        int n = Mathf.Max(16, Mathf.CeilToInt(len / Mathf.Max(0.25f, b.sampleSpacing)));
        s = new List<Sample>(n);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            Vector3 p = (Vector3)c.EvaluatePosition(t);
            Vector3 f = (Vector3)c.EvaluateTangent(t);
            f.y = 0f; f.Normalize();
            p.y = info.baseHeight;
            s.Add(new Sample { pos = p, fwd = f, right = Vector3.Cross(Vector3.up, f), t = t, bridge = IsBridge(info, t) });
        }
        return true;
    }

    static bool IsBridge(TrackInfo info, float t)
    {
        foreach (Vector2 r in info.bridges) if (t >= r.x && t <= r.y) return true;
        return false;
    }

    internal static string Folder(TrackInfo info)
    {
        string f = "Assets/_TurtleRush/TrackData/" + info.trackId + "/Generated";
        if (!AssetDatabase.IsValidFolder(f))
            AssetDatabase.CreateFolder("Assets/_TurtleRush/TrackData/" + info.trackId, "Generated");
        return f;
    }

    static void SaveMesh(Mesh m, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static GameObject Root(TrackInfo info, bool recreate)
    {
        string name = info.trackId + "_Generated";
        GameObject root = GameObject.Find(name);
        if (root != null && recreate) { Undo.DestroyObjectImmediate(root); root = null; }
        if (root == null) { root = new GameObject(name); Undo.RegisterCreatedObjectUndo(root, "Build Track"); }
        return root;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    internal static int Layer(string name) { int l = LayerMask.NameToLayer(name); return l >= 0 ? l : 0; }

    static Material DefaultMat(string name, Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = name };
        m.color = color;
        return m;
    }

    /// Vzdálenost (vodorovně) každé buňky mřížky terénu ke středu trati.
    internal static float[,] DistanceField(List<Sample> s, Terrain terr, int res, float cell, float offset, float maxR, out bool[,] nearBridge)
    {
        var d = new float[res, res];
        nearBridge = new bool[res, res];
        for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) d[z, x] = float.MaxValue;
        Vector3 o = terr.transform.position;
        int r = Mathf.CeilToInt(maxR / cell);
        foreach (Sample sm in s)
        {
            int cx = Mathf.RoundToInt((sm.pos.x - o.x) / cell - offset);
            int cz = Mathf.RoundToInt((sm.pos.z - o.z) / cell - offset);
            for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(res - 1, cz + r); z++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(res - 1, cx + r); x++)
                {
                    float wx = o.x + (x + offset) * cell, wz = o.z + (z + offset) * cell;
                    float dd = Mathf.Sqrt((wx - sm.pos.x) * (wx - sm.pos.x) + (wz - sm.pos.z) * (wz - sm.pos.z));
                    if (dd < d[z, x]) { d[z, x] = dd; nearBridge[z, x] = sm.bridge; }
                }
        }
        return d;
    }

    // ------------------------------------------------------------ hlavní akce
    public static void BuildAll(TrackBuilder b)
    {
        if (!Prepare(b, out TrackInfo info, out SplineContainer c, out List<Sample> s)) return;
        FlattenTerrain(b);
        GameObject root = Root(info, true);
        BuildRoadCollider(b, info, s, root);
        if (b.invisibleWalls) BuildWalls(b, info, s, root);
        BuildBridges(b, info, s, root);
        BuildRaceObjects(b, info, s, root);

        var surf = info.terrain.GetComponent<Surface>();
        if (surf == null) surf = Undo.AddComponent<Surface>(info.terrain.gameObject);
        Undo.RecordObject(surf, "Surface");
        surf.speedMultiplier = b.offroadSpeed;

        if (b.grass != null && b.dirt != null) PaintTerrain(b);
        else Debug.LogWarning("TrackBuilder: terén se nenamaloval – vyplňte Terrain Layers (grass, dirt) a klikněte na Namalovat terén.");

        AssetDatabase.SaveAssets();
        Debug.Log($"Trať {info.trackId} postavena ({s.Count} vzorků).");
    }

    public static void Clear(TrackBuilder b)
    {
        var info = b.GetComponent<TrackInfo>();
        GameObject root = GameObject.Find(info.trackId + "_Generated");
        if (root != null) Undo.DestroyObjectImmediate(root);
    }

    public static void FlattenTerrain(TrackBuilder b)
    {
        if (!Prepare(b, out TrackInfo info, out _, out List<Sample> s)) return;
        TerrainData td = info.terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Flatten Terrain");
        int res = td.heightmapResolution;
        float cell = td.size.x / (res - 1);
        float inner = b.roadWidth / 2f + b.vergeWidth + 1.5f;
        float outer = inner + b.flattenFalloff;
        float[,] d = DistanceField(s, info.terrain, res, cell, 0f, outer, out _);
        // řeka zůstane, ale břehy u mostů se zvednou až k cestě (most pak leží na zemi, nelevituje)
        float[,] wd = info.biomeMap != null ? WaterDistance(ReadBiomes(info.biomeMap, res), res, cell) : null;
        float[,] h = td.GetHeights(0, 0, res, res);
        float target = (info.baseHeight - info.terrain.transform.position.y) / td.size.y;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                if (d[z, x] >= outer) continue;
                if (wd != null && wd[z, x] < 1.2f) continue;
                float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, d[z, x]));
                h[z, x] = Mathf.Lerp(h[z, x], target, w);
            }
        td.SetHeights(0, 0, h);
    }

    // ------------------------------------------------------------ jízdní plocha
    static void BuildRoadCollider(TrackBuilder b, TrackInfo info, List<Sample> s, GameObject root)
    {
        // Jízdní plocha + šikmý "lem" po stranách, který se noří pod terén.
        // Díky lemu nemá collider ostrou hranu, o kterou by želva při návratu z trávy zakopla.
        int n = s.Count;
        float hw = b.roadWidth / 2f + b.vergeWidth * 0.25f;   // kousek krajnice ještě jede normálně
        const float skirt = 1.2f, top = 0.02f, sink = 0.25f;
        var v = new Vector3[n * 4];
        var tri = new int[n * 18];
        for (int i = 0; i < n; i++)
        {
            Vector3 p = s[i].pos, r = s[i].right;
            v[i * 4 + 0] = p - r * (hw + skirt) + Vector3.up * -sink;
            v[i * 4 + 1] = p - r * hw + Vector3.up * top;
            v[i * 4 + 2] = p + r * hw + Vector3.up * top;
            v[i * 4 + 3] = p + r * (hw + skirt) + Vector3.up * -sink;
            int a = i * 4, nx = ((i + 1) % n) * 4, k = i * 18;
            for (int strip = 0; strip < 3; strip++, k += 6)
            {
                int l = a + strip, ln = nx + strip;
                tri[k] = l; tri[k + 1] = ln; tri[k + 2] = l + 1;
                tri[k + 3] = l + 1; tri[k + 4] = ln; tri[k + 5] = ln + 1;
            }
        }
        var mesh = new Mesh { name = info.trackId + "_RoadCollider", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = v; mesh.triangles = tri; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        SaveMesh(mesh, Folder(info) + "/RoadCollider.asset");

        GameObject go = Child(root, "RoadCollider");
        go.layer = Layer("Ground");
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    // ------------------------------------------------------------ neviditelné hranice
    static void BuildWalls(TrackBuilder b, TrackInfo info, List<Sample> s, GameObject root)
    {
        int n = s.Count;
        int step = Mathf.Max(1, Mathf.RoundToInt(b.wallSegmentLength / b.sampleSpacing));
        float off = b.roadWidth / 2f + b.vergeWidth + 0.5f;
        float clear = b.roadWidth / 2f + b.vergeWidth;         // stěna nesmí stát na jiné části trati

        var v = new List<Vector3>(); var tri = new List<int>();
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < n; i += step)
            {
                int j = (i + step) % n;
                if (s[i].bridge || s[j].bridge) continue;      // na mostě je zábradlí
                Vector3 a = s[i].pos + s[i].right * side * off;
                Vector3 c = s[j].pos + s[j].right * side * off;
                if (TooClose(s, (a + c) / 2f, i, clear) || TooClose(s, a, i, clear)) continue;

                int k = v.Count;
                v.Add(a - Vector3.up); v.Add(c - Vector3.up);
                v.Add(a + Vector3.up * b.wallHeight); v.Add(c + Vector3.up * b.wallHeight);
                tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });   // obě strany
                tri.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }

        var mesh = new Mesh { name = info.trackId + "_Walls", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        SaveMesh(mesh, Folder(info) + "/Walls.asset");

        GameObject go = Child(root, "Walls_Invisible");
        go.layer = Layer("Wall");
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    static bool TooClose(List<Sample> s, Vector3 p, int ownIndex, float clear)
    {
        int n = s.Count, skip = Mathf.Max(30, n / 40);
        for (int i = 0; i < n; i += 2)
        {
            int di = Mathf.Abs(i - ownIndex); di = Mathf.Min(di, n - di);
            if (di < skip) continue;
            Vector3 d = s[i].pos - p; d.y = 0f;
            if (d.sqrMagnitude < clear * clear) return true;
        }
        return false;
    }

    // ------------------------------------------------------------ mosty
    static Material LoadMat(string path, string fallbackName, Color fallback)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        return m != null ? m : DefaultMat(fallbackName, fallback);
    }

    static void BuildBridges(TrackBuilder b, TrackInfo info, List<Sample> s, GameObject root)
    {
        const string NM = "Assets/_TurtleRush/Models/Nature/Materials/";
        Material wood = b.bridgeMaterial != null ? b.bridgeMaterial : LoadMat(NM + "M_Bark_DeadTree.mat", "BridgeWood", new Color(0.45f, 0.3f, 0.18f));
        Material stone = LoadMat(NM + "M_Rocks.mat", "BridgeStone", new Color(0.5f, 0.5f, 0.48f));
        Terrain terr = info.terrain;
        int n = s.Count, idx = 0;
        float hw = b.roadWidth / 2f + b.bridgeExtraWidth / 2f;
        float top = info.baseHeight + 0.03f, thick = 0.35f;

        for (int i = 0; i < n; i++)
        {
            if (!s[i].bridge || s[(i - 1 + n) % n].bridge) continue;   // začátek mostu
            var seg = new List<Sample>();
            for (int j = i; s[j % n].bridge && seg.Count < n; j++) seg.Add(s[j % n]);
            if (seg.Count < 3) continue;

            GameObject br = Child(root, "Bridge_" + (++idx));

            // --- mostovka (prkna) s UV, aby šla otexturovat ---
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int k = 0; k < seg.Count; k++)
            {
                Vector3 p = seg[k].pos, r = seg[k].right;
                p.y = top;
                float vv = k * b.sampleSpacing / 2f;
                v.Add(p - r * hw); v.Add(p + r * hw);
                v.Add(p - r * hw - Vector3.up * thick); v.Add(p + r * hw - Vector3.up * thick);
                uv.Add(new Vector2(0f, vv)); uv.Add(new Vector2(hw, vv)); uv.Add(new Vector2(0.2f, vv)); uv.Add(new Vector2(hw - 0.2f, vv));
                if (k == 0) continue;
                int a = (k - 1) * 4, c = k * 4;
                tri.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });             // vrch
                tri.AddRange(new[] { a + 2, a + 3, c + 2, a + 3, c + 3, c + 2 }); // spodek
                tri.AddRange(new[] { a, a + 2, c, c, a + 2, c + 2 });             // levý bok
                tri.AddRange(new[] { a + 1, c + 1, a + 3, a + 3, c + 1, c + 3 }); // pravý bok
            }
            var mesh = new Mesh { name = "BridgeDeck_" + idx };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            SaveMesh(mesh, Folder(info) + $"/BridgeDeck_{idx}.asset");
            GameObject deck = Child(br, "Deck");
            deck.layer = Layer("Ground");
            deck.AddComponent<MeshFilter>().sharedMesh = mesh;
            deck.AddComponent<MeshRenderer>().sharedMaterial = wood;
            deck.AddComponent<MeshCollider>().sharedMesh = mesh;

            // --- nosné trámy pod okraji, zábradlí, sloupky a pilíře ---
            int postStep = Mathf.Max(1, Mathf.RoundToInt(2.5f / b.sampleSpacing));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 prev = Vector3.zero; bool hasPrev = false;
                for (int k = 0; k < seg.Count; k += postStep)
                {
                    Vector3 p = seg[k].pos + seg[k].right * side * (hw - 0.15f);
                    p.y = top;
                    Quaternion fr = Quaternion.LookRotation(seg[k].fwd);
                    Cube(br, "Post", p + Vector3.up * 0.55f, fr, new Vector3(0.22f, 1.1f, 0.22f), wood, Layer("Wall"));

                    float ground = terr.SampleHeight(p) + terr.transform.position.y;
                    float gap = top - thick - ground;
                    if (gap > 0.6f && k % (postStep * 2) == 0)
                    {
                        float bottom = Mathf.Min(ground, info.waterLevel) - 2f;
                        float hgt = top - thick - bottom;
                        Cube(br, "Pillar", new Vector3(p.x, bottom + hgt / 2f, p.z), fr, new Vector3(0.5f, hgt, 0.5f), wood, 0, collider: false);
                    }
                    if (hasPrev)
                    {
                        Vector3 mid = (prev + p) / 2f, dir = p - prev;
                        var rot = Quaternion.LookRotation(dir);
                        float len = dir.magnitude + 0.1f;
                        Cube(br, "Rail", mid + Vector3.up * 1.0f, rot, new Vector3(0.14f, 0.14f, len), wood, Layer("Wall"));
                        Cube(br, "Rail", mid + Vector3.up * 0.5f, rot, new Vector3(0.1f, 0.1f, len), wood, Layer("Wall"));
                        Cube(br, "Beam", mid - Vector3.up * (thick + 0.3f), rot, new Vector3(0.35f, 0.6f, len + 0.2f), wood, 0, collider: false);
                    }
                    prev = p; hasPrev = true;
                }
            }

            // --- kamenné opěry na obou březích (zakryjí přechod terénu pod mostem) ---
            int first = -1, last = -1;
            for (int k = 0; k < seg.Count; k++)
            {
                float g = terr.SampleHeight(seg[k].pos) + terr.transform.position.y;
                if (g < info.baseHeight - 0.4f) { if (first < 0) first = k; last = k; }
            }
            if (first >= 0)
            {
                foreach (int k in new[] { first, last })
                {
                    Sample sm = seg[k];
                    float bottom = info.waterLevel - 2.5f;
                    float hgt = top - thick - bottom;
                    Cube(br, "Abutment", new Vector3(sm.pos.x, bottom + hgt / 2f, sm.pos.z), Quaternion.LookRotation(sm.fwd),
                         new Vector3(hw * 2f + 0.8f, hgt, 2.2f), stone, Layer("Wall"));
                }
            }
        }
    }

    static void Cube(GameObject parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, int layer, bool collider = true)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        c.layer = layer;
        c.transform.SetParent(parent.transform, false);
        c.transform.SetPositionAndRotation(pos, rot);
        c.transform.localScale = scale;
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(c.GetComponent<Collider>());
    }

    // ------------------------------------------------------------ checkpointy, AI, start
    static void BuildRaceObjects(TrackBuilder b, TrackInfo info, List<Sample> s, GameObject root)
    {
        int n = s.Count;
        float len = n * b.sampleSpacing;
        float gateWidth = b.roadWidth + b.vergeWidth * 2f + 2f;

        // checkpointy
        GameObject cpRoot = Child(root, "Checkpoints");
        int count = Mathf.Max(4, Mathf.RoundToInt(len / b.checkpointSpacing));
        var cps = new List<Checkpoint>();
        for (int k = 0; k < count; k++)
        {
            Sample sm = s[k * n / count];
            GameObject go = Child(cpRoot, k == 0 ? "CP_00_Finish" : $"CP_{k:00}");
            go.transform.SetPositionAndRotation(sm.pos + Vector3.up * 2f, Quaternion.LookRotation(sm.fwd));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(gateWidth, 5f, 2f);
            cps.Add(go.AddComponent<Checkpoint>());
        }

        // cílová čára
        // bílá čára jen pokud ještě není cílová brána (Track Items)
        if (GameObject.Find(info.trackId + "_Items/FinishGate") == null)
            Cube(root, "FinishLine", s[0].pos + Vector3.up * 0.03f, Quaternion.LookRotation(s[0].fwd),
                 new Vector3(b.roadWidth, 0.02f, 0.8f), DefaultMat("FinishLine", Color.white), 0, collider: false);

        // trasa pro AI
        GameObject path = Child(root, "AIPath");
        path.AddComponent<WaypointPath>();
        int wpStep = Mathf.Max(1, Mathf.RoundToInt(b.waypointSpacing / b.sampleSpacing));
        for (int i = 0, k = 0; i < n; i += wpStep, k++)
            Child(path, $"WP_{k:000}").transform.position = s[i].pos + Vector3.up * 0.5f;

        // startovní pozice (3 řady × 2) PŘED cílovou čárou – brána je pak vidět před želvou, ne nad kamerou.
        // Průjezd cílem na začátku se nepočítá (první se čeká checkpoint 1), takže kola sedí.
        GameObject grid = Child(root, "StartGrid");
        grid.AddComponent<StartGrid>();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 2; col++)
            {
                int back = Mathf.RoundToInt((10f + row * 6f) / b.sampleSpacing);
                Sample sm = s[((n - back) % n + n) % n];
                Vector3 p = sm.pos + sm.right * (col == 0 ? -2.2f : 2.2f) + Vector3.up * 0.8f;
                GameObject sp = Child(grid, $"Start_{row * 2 + col + 1}");
                sp.transform.SetPositionAndRotation(p, Quaternion.LookRotation(sm.fwd));
            }

        // RaceManager
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        if (rm == null)
        {
            var go = new GameObject("RaceManager");
            Undo.RegisterCreatedObjectUndo(go, "RaceManager");
            rm = go.AddComponent<RaceManager>();
        }
        Undo.RecordObject(rm, "Setup RaceManager");
        rm.trackId = info.trackId;
        rm.totalLaps = b.totalLaps;
        rm.checkpoints = cps;
        EditorUtility.SetDirty(rm);

        // AI řidiči ve scéně dostanou novou trasu
        foreach (var ai in Object.FindObjectsByType<AITurtleDriver>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(ai, "AI Path");
            ai.path = path.GetComponent<WaypointPath>();
        }
    }

    // ------------------------------------------------------------ malování terénu
    public static void PaintTerrain(TrackBuilder b)
    {
        if (!Prepare(b, out TrackInfo info, out _, out List<Sample> s)) return;
        if (b.grass == null || b.dirt == null) { Debug.LogError("TrackBuilder: vyplňte aspoň Terrain Layers grass a dirt."); return; }

        var layers = new List<TerrainLayer>();
        int Add(TerrainLayer l, int fallback) { if (l == null) return fallback; layers.Add(l); return layers.Count - 1; }
        int iGrass = Add(b.grass, 0), iDirt = Add(b.dirt, 0);
        int iGravel = Add(b.gravel, iDirt), iSand = Add(b.sand, iGrass);
        int iForest = Add(b.forestFloor, iGrass), iField = Add(b.fieldGrass, iGrass);

        TerrainData td = info.terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Paint Terrain");
        td.alphamapResolution = 512;
        td.terrainLayers = layers.ToArray();
        int res = td.alphamapResolution, L = layers.Count;
        float cell = td.size.x / res;
        Vector3 o = info.terrain.transform.position;

        // biomy
        int[,] biome = ReadBiomes(info.biomeMap, res);
        float[,] waterDist = WaterDistance(biome, res, cell);
        float hw = b.roadWidth / 2f;
        float[,] d = DistanceField(s, info.terrain, res, cell, 0.5f, hw + 6f, out bool[,] nb);

        var a = new float[res, res, L];
        var w = new float[L];
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                System.Array.Clear(w, 0, L);
                float wx = o.x + (x + 0.5f) * cell, wz = o.z + (z + 0.5f) * cell;
                float n1 = Mathf.PerlinNoise(wx * 0.07f, wz * 0.07f);
                float n2 = Mathf.PerlinNoise(wx * 0.25f + 100f, wz * 0.25f + 100f);
                float n3 = Mathf.PerlinNoise(wx * 0.02f + 50f, wz * 0.02f + 50f);

                switch (biome[z, x])
                {
                    case 1: w[iForest] += 0.75f + 0.25f * n2; w[iGrass] += 0.25f * (1f - n2); break;
                    case 2: w[iSand] += 1f; break;
                    case 3: w[iField] += 1f; break;
                    default:
                        w[iGrass] += 1f;
                        if (n3 > 0.62f) w[iForest] += (n3 - 0.62f) * 2f;   // místy tmavší zem
                        break;
                }

                // písčitý břeh řeky
                float bank = 4f + 4f * n1;
                if (waterDist[z, x] < bank)
                {
                    float sb = 1f - waterDist[z, x] / bank;
                    for (int l = 0; l < L; l++) w[l] *= 1f - sb;
                    w[iSand] += sb;
                }

                // vyjetá cesta s nepravidelným okrajem a místy štěrku
                if (!nb[z, x] && d[z, x] < hw + 4f)
                {
                    float edge = hw + (n1 - 0.5f) * 1.6f;
                    float road = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - 0.8f, edge + 1.4f, d[z, x]));
                    float gr = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.75f, n2)) * 0.8f;
                    for (int l = 0; l < L; l++) w[l] *= 1f - road;
                    w[iDirt] += road * (1f - gr);
                    w[iGravel] += road * gr;
                }

                float sum = 0f;
                for (int l = 0; l < L; l++) sum += w[l];
                for (int l = 0; l < L; l++) a[z, x, l] = sum > 0f ? w[l] / sum : (l == iGrass ? 1f : 0f);
            }
        td.SetAlphamaps(0, 0, a);
        Debug.Log("Terén namalován.");
    }

    internal static int[,] ReadBiomes(Texture2D tex, int res)
    {
        var result = new int[res, res];
        if (tex == null) return result;
        string path = AssetDatabase.GetAssetPath(tex);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (!imp.isReadable || imp.textureCompression != TextureImporterCompression.Uncompressed))
        {
            imp.isReadable = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        Color[] pal = { new Color32(35, 177, 76, 255), new Color32(20, 85, 35, 255), new Color32(0, 162, 232, 255), new Color32(255, 201, 14, 255) };
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                Color c = tex.GetPixel(x * tex.width / res, z * tex.height / res);
                int best = 0; float bd = float.MaxValue;
                for (int k = 0; k < pal.Length; k++)
                {
                    float dd = (c.r - pal[k].r) * (c.r - pal[k].r) + (c.g - pal[k].g) * (c.g - pal[k].g) + (c.b - pal[k].b) * (c.b - pal[k].b);
                    if (dd < bd) { bd = dd; best = k; }
                }
                result[z, x] = best;
            }
        return result;
    }

    /// Vzdálenost od vody v metrech (jednoduchá dvouprůchodová chamfer transformace).
    internal static float[,] WaterDistance(int[,] biome, int res, float cell)
    {
        var d = new float[res, res];
        const float BIG = 1e6f, D = 1f, DD = 1.41421f;
        for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) d[z, x] = biome[z, x] == 2 ? 0f : BIG;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float v = d[z, x];
                if (x > 0) v = Mathf.Min(v, d[z, x - 1] + D);
                if (z > 0) v = Mathf.Min(v, d[z - 1, x] + D);
                if (x > 0 && z > 0) v = Mathf.Min(v, d[z - 1, x - 1] + DD);
                if (x < res - 1 && z > 0) v = Mathf.Min(v, d[z - 1, x + 1] + DD);
                d[z, x] = v;
            }
        for (int z = res - 1; z >= 0; z--)
            for (int x = res - 1; x >= 0; x--)
            {
                float v = d[z, x];
                if (x < res - 1) v = Mathf.Min(v, d[z, x + 1] + D);
                if (z < res - 1) v = Mathf.Min(v, d[z + 1, x] + D);
                if (x < res - 1 && z < res - 1) v = Mathf.Min(v, d[z + 1, x + 1] + DD);
                if (x > 0 && z < res - 1) v = Mathf.Min(v, d[z + 1, x - 1] + DD);
                d[z, x] = v;
            }
        for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) d[z, x] *= cell;
        return d;
    }
}
