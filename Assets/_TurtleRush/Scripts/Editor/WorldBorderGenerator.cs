using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Okolí mapy: 8 terénů kolem hlavního, které plynule navazují na jeho okraj a stoupají do kopců
/// porostlých lesem. Řeka pokračuje údolím. Přidá mlhu (schová konec světa) a neviditelnou hranici
/// schovanou v lese u okraje hlavní mapy.
/// </summary>
public static class WorldBorderGenerator
{
    public static void Build(TrackBuilder b)
    {
        var info = b.GetComponent<TrackInfo>();
        if (info == null || info.terrain == null) { Debug.LogError("Chybí TrackInfo nebo Terrain."); return; }
        Terrain main = info.terrain;
        TerrainData md = main.terrainData;
        Vector3 o = main.transform.position;
        float S = md.size.x;
        int res = md.heightmapResolution;
        float maxH = Mathf.Max(b.surroundingHeight, md.size.y);
        string folder = TrackGenerator.Folder(info);

        string rootName = info.trackId + "_Surroundings";
        GameObject old = GameObject.Find(rootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, "Surroundings");

        GameObject[] treePrefabs = b.surroundingTrees != null && b.surroundingTrees.Length > 0 ? b.surroundingTrees : DefaultTrees();
        var protos = new List<TreePrototype>();
        foreach (var t in treePrefabs) if (t != null) protos.Add(new TreePrototype { prefab = LodTree(t) });

        int iGrass = LayerIndex(md, b.grass, 0), iForest = LayerIndex(md, b.forestFloor, iGrass), iSand = LayerIndex(md, b.sand, iGrass);

        var grid = new Terrain[3, 3];
        grid[1, 1] = main;
        var rng = new System.Random(77);

        try
        {
            int done = 0;
            for (int gz = -1; gz <= 1; gz++)
                for (int gx = -1; gx <= 1; gx++)
                {
                    if (gx == 0 && gz == 0) continue;
                    EditorUtility.DisplayProgressBar("Okolí mapy", $"Terén {++done}/8", done / 8f);
                    Vector3 to = new Vector3(o.x + gx * S, o.y, o.z + gz * S);

                    // --- výšky ---
                    var td = new TerrainData { heightmapResolution = res };
                    td.size = new Vector3(S, maxH, S);
                    var h = new float[res, res];
                    float step = S / (res - 1);
                    for (int z = 0; z < res; z++)
                        for (int x = 0; x < res; x++)
                            h[z, x] = (WorldHeight(info, main, o, S, maxH, to.x + x * step, to.z + z * step) - o.y) / maxH;
                    td.SetHeights(0, 0, h);

                    // --- textury ---
                    td.terrainLayers = md.terrainLayers;
                    int ares = 128, L = Mathf.Max(1, td.terrainLayers.Length);
                    td.alphamapResolution = ares;
                    var a = new float[ares, ares, L];
                    for (int z = 0; z < ares; z++)
                        for (int x = 0; x < ares; x++)
                        {
                            float wx = to.x + (x + 0.5f) * S / ares, wz = to.z + (z + 0.5f) * S / ares;
                            float hy = td.GetInterpolatedHeight((x + 0.5f) / ares, (z + 0.5f) / ares) + o.y;
                            float dist = DistToMain(o, S, wx, wz);
                            float forest = Mathf.Clamp01(Mathf.PerlinNoise(wx * 0.01f, wz * 0.01f) * 1.2f + dist / 400f - 0.2f);
                            if (L == 1) { a[z, x, 0] = 1f; continue; }
                            if (hy < info.waterLevel + 0.6f) { a[z, x, iSand] = 1f; continue; }
                            a[z, x, iForest] += forest;
                            a[z, x, iGrass] += 1f - forest;
                        }
                    if (md.terrainLayers.Length > 0) td.SetAlphamaps(0, 0, a);

                    // --- stromy (terrain trees = rychlé vykreslení) ---
                    if (protos.Count > 0)
                    {
                        td.treePrototypes = protos.ToArray();
                        var trees = new List<TreeInstance>();
                        for (int i = 0; i < b.treesPerTerrain * 4 && trees.Count < b.treesPerTerrain; i++)
                        {
                            float u = (float)rng.NextDouble(), w = (float)rng.NextDouble();
                            float wx = to.x + u * S, wz = to.z + w * S;
                            float dist = DistToMain(o, S, wx, wz);
                            if (dist < 1.5f || dist > 420f) continue;
                            if (rng.NextDouble() > Mathf.Exp(-dist / 160f)) continue;           // hustý les hned u okraje mapy, dál řidší
                            float hy = td.GetInterpolatedHeight(u, w) + o.y;
                            if (hy < info.waterLevel + 1f) continue;
                            if (td.GetSteepness(u, w) > 38f) continue;
                            float sc = Mathf.Lerp(1.4f, 2.6f, (float)rng.NextDouble());
                            trees.Add(new TreeInstance
                            {
                                position = new Vector3(u, (hy - o.y) / maxH, w),
                                prototypeIndex = rng.Next(protos.Count),
                                widthScale = sc, heightScale = sc,
                                rotation = (float)(rng.NextDouble() * Mathf.PI * 2),
                                color = Color.white, lightmapColor = Color.white
                            });
                        }
                        td.SetTreeInstances(trees.ToArray(), true);
                    }

                    string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Surrounding_{gx + 1}{gz + 1}.asset");
                    AssetDatabase.CreateAsset(td, path);
                    GameObject go = Terrain.CreateTerrainGameObject(td);
                    go.name = $"Surrounding_{gx}_{gz}";
                    go.transform.SetParent(root.transform);
                    go.transform.position = to;
                    var terr = go.GetComponent<Terrain>();
                    terr.drawInstanced = true;
                    terr.treeDistance = 1200f;
                    terr.treeBillboardDistance = 900f;
                    terr.detailObjectDistance = 0f;
                    terr.heightmapPixelError = 8f;
                    terr.basemapDistance = 300f;
                    // okolí není hratelné: collider vypnout, ušetří výkon
                    var tc = go.GetComponent<TerrainCollider>();
                    if (tc != null) tc.enabled = false;
                    grid[gx + 1, gz + 1] = terr;
                }
        }
        finally { EditorUtility.ClearProgressBar(); }

        // sousedství (plynulé švy mezi terény)
        for (int z = 0; z < 3; z++)
            for (int x = 0; x < 3; x++)
                grid[x, z].SetNeighbors(x > 0 ? grid[x - 1, z] : null, z < 2 ? grid[x, z + 1] : null,
                                        x < 2 ? grid[x + 1, z] : null, z > 0 ? grid[x, z - 1] : null);

        // voda pokračuje údolím
        Transform water = main.transform.parent != null ? main.transform.parent.Find("Water") : null;
        if (water != null)
        {
            Undo.RecordObject(water, "Water");
            water.localScale = new Vector3(S * 3f / 10f, 1f, S * 3f / 10f);
        }

        // neviditelná hranice (schovaná v lese u okraje)
        GameObject walls = new GameObject("MapBoundary");
        walls.transform.SetParent(root.transform);
        float inset = b.borderWallInset, wallH = 120f, cy = o.y + wallH / 2f - 10f;
        int wallLayer = TrackGenerator.Layer("Wall");
        void Wall(string n, Vector3 c, Vector3 size)
        {
            var w = new GameObject(n) { layer = wallLayer };
            w.transform.SetParent(walls.transform);
            w.transform.position = c;
            w.AddComponent<BoxCollider>().size = size;
        }
        Wall("West", new Vector3(o.x + inset, cy, o.z + S / 2f), new Vector3(1f, wallH, S));
        Wall("East", new Vector3(o.x + S - inset, cy, o.z + S / 2f), new Vector3(1f, wallH, S));
        Wall("South", new Vector3(o.x + S / 2f, cy, o.z + inset), new Vector3(S, wallH, 1f));
        Wall("North", new Vector3(o.x + S / 2f, cy, o.z + S - inset), new Vector3(S, wallH, 1f));

        // mlha a dohled kamery
        if (b.fogDensity > 0f)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = b.fogDensity;
            RenderSettings.fogColor = b.fogColor;
        }
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(cam, "Camera");
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 2000f);
        }

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(main.gameObject.scene);
        Debug.Log("Okolí mapy vytvořeno.");
    }

    static float DistToMain(Vector3 o, float S, float wx, float wz)
    {
        float cx = Mathf.Clamp(wx, o.x, o.x + S), cz = Mathf.Clamp(wz, o.z, o.z + S);
        return Mathf.Sqrt((wx - cx) * (wx - cx) + (wz - cz) * (wz - cz));
    }

    /// Výška ve světě: na švu přesně okraj hlavní mapy, dál plynule do kopců. Řeka pokračuje údolím.
    static float WorldHeight(TrackInfo info, Terrain main, Vector3 o, float S, float maxH, float wx, float wz)
    {
        float cx = Mathf.Clamp(wx, o.x, o.x + S), cz = Mathf.Clamp(wz, o.z, o.z + S);
        float edge = main.SampleHeight(new Vector3(cx, 0f, cz)) + o.y;
        float dist = Mathf.Sqrt((wx - cx) * (wx - cx) + (wz - cz) * (wz - cz));

        float n = Mathf.PerlinNoise(wx * 0.0035f + 13f, wz * 0.0035f + 7f) * 0.6f
                + Mathf.PerlinNoise(wx * 0.011f + 3f, wz * 0.011f + 91f) * 0.3f
                + Mathf.PerlinNoise(wx * 0.04f, wz * 0.04f) * 0.1f;
        float mountain = info.baseHeight + 18f + n * (maxH - 30f) * Mathf.Clamp01(dist / 500f + 0.35f);

        // říční údolí: tam, kde je na okraji mapy voda, terén stoupá jen velmi málo
        float land = Mathf.InverseLerp(info.waterLevel - 2f, info.baseHeight + 3f, edge);
        float rise = Mathf.Lerp(0.03f, 1f, land);

        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dist / 220f)) * rise;
        return Mathf.Min(Mathf.Lerp(edge, mountain, t), o.y + maxH);
    }

    static int LayerIndex(TerrainData td, TerrainLayer l, int fallback)
    {
        if (l == null) return fallback;
        var ls = td.terrainLayers;
        for (int i = 0; i < ls.Length; i++) if (ls[i] == l) return i;
        return fallback;
    }

    /// Strom pro terén zabalený do prefabu s LODGroup: Unity pak nehlásí varování o shaderu
    /// "Nature/Soft Occlusion" a vzdálené (na obrazovce malé) stromy se přestanou kreslit.
    static GameObject LodTree(GameObject model)
    {
        if (model.GetComponent<LODGroup>() != null) return model;
        const string dir = "Assets/_TurtleRush/Models/Nature/TreePrefabs";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_TurtleRush/Models/Nature", "TreePrefabs");
        string path = $"{dir}/{model.name}_LOD.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        var root = new GameObject(model.name + "_LOD");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        var lod = root.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.012f, inst.GetComponentsInChildren<Renderer>()) });
        lod.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject[] DefaultTrees()
    {
        var list = new List<GameObject>();
        foreach (string n in new[] { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5", "CommonTree_1", "CommonTree_2", "CommonTree_3" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TurtleRush/Models/Nature/" + n + ".fbx");
            if (go != null) list.Add(go);
        }
        return list.ToArray();
    }
}
