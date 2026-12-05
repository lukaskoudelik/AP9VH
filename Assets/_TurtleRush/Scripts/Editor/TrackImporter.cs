using System;
using System.Collections.Generic;
using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Turtle Rush > Import Track: z dat vygenerovaných z plánku vytvoří
/// terén s kopci a korytem řeky, křivku trati (Spline), hladinu vody a KillZone.
/// Vyžaduje balíček Splines (Package Manager > Unity Registry > Splines).
/// </summary>
public class TrackImporter : EditorWindow
{
    [Serializable] class Knot { public float x, z; }
    [Serializable] class Bridge { public float from, to; public float lengthM; }
    [Serializable] class TrackData
    {
        public string trackId;
        public float terrainSize, terrainHeight, baseHeight, waterLevel, trackLengthM;
        public int heightmapResolution;
        public List<Bridge> bridges;
        public List<Knot> knots;
    }

    TextAsset dataJson;
    DefaultAsset heightRaw;
    Texture2D biomeMap;

    [MenuItem("Turtle Rush/Import Track")]
    static void Open() => GetWindow<TrackImporter>("Import Track");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Přetáhněte soubory ze složky TrackData/Track01.", MessageType.Info);
        dataJson = (TextAsset)EditorGUILayout.ObjectField("Data (.json)", dataJson, typeof(TextAsset), false);
        heightRaw = (DefaultAsset)EditorGUILayout.ObjectField("Výšková mapa (.raw)", heightRaw, typeof(DefaultAsset), false);
        biomeMap = (Texture2D)EditorGUILayout.ObjectField("Biomy (.png)", biomeMap, typeof(Texture2D), false);

        GUI.enabled = dataJson != null && heightRaw != null;
        if (GUILayout.Button("Vytvořit terén a trasu", GUILayout.Height(32))) Import();
        GUI.enabled = true;
    }

    void Import()
    {
        TrackData data = JsonUtility.FromJson<TrackData>(dataJson.text);
        string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(dataJson));

        // --- Terén ---
        int res = data.heightmapResolution;
        byte[] bytes = File.ReadAllBytes(AssetDatabase.GetAssetPath(heightRaw));
        if (bytes.Length != res * res * 2)
        {
            Debug.LogError($"Výšková mapa má špatnou velikost ({bytes.Length} B, čekáno {res * res * 2} B).");
            return;
        }
        float[,] heights = new float[res, res];
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                int i = (z * res + x) * 2;
                heights[z, x] = (bytes[i] | (bytes[i + 1] << 8)) / 65535f;
            }

        var td = new TerrainData { heightmapResolution = res };
        td.size = new Vector3(data.terrainSize, data.terrainHeight, data.terrainSize);
        td.SetHeights(0, 0, heights);
        string tdPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{data.trackId}_TerrainData.asset");
        AssetDatabase.CreateAsset(td, tdPath);

        GameObject root = new GameObject($"{data.trackId}_Environment");
        Undo.RegisterCreatedObjectUndo(root, "Import Track");

        GameObject terrainGo = Terrain.CreateTerrainGameObject(td);
        terrainGo.name = "Terrain";
        terrainGo.transform.SetParent(root.transform);
        terrainGo.layer = LayerMask.NameToLayer("Ground") >= 0 ? LayerMask.NameToLayer("Ground") : 0;

        // --- Křivka trati ---
        GameObject splineGo = new GameObject("TrackSpline");
        splineGo.transform.SetParent(root.transform);
        var container = splineGo.AddComponent<SplineContainer>();
        Spline spline = container.Spline;
        spline.Clear();
        foreach (Knot k in data.knots)
            spline.Add(new BezierKnot(new float3(k.x, data.baseHeight, k.z)), TangentMode.AutoSmooth);
        spline.Closed = true;

        // --- Údaje o trati ---
        var info = splineGo.AddComponent<TrackInfo>();
        info.trackId = data.trackId;
        info.baseHeight = data.baseHeight;
        info.waterLevel = data.waterLevel;
        info.trackLength = data.trackLengthM;
        info.biomeMap = biomeMap;
        info.terrain = terrainGo.GetComponent<Terrain>();
        foreach (Bridge b in data.bridges) info.bridges.Add(new Vector2(b.from, b.to));
        splineGo.AddComponent<TrackBuilder>();

        // --- Voda (dočasná, později ji nahradí shader vody) ---
        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water";
        water.transform.SetParent(root.transform);
        water.transform.position = new Vector3(data.terrainSize / 2f, data.waterLevel, data.terrainSize / 2f);
        water.transform.localScale = new Vector3(data.terrainSize / 10f, 1f, data.terrainSize / 10f);
        DestroyImmediate(water.GetComponent<Collider>());
        var waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        waterMat.color = new Color(0.15f, 0.45f, 0.6f);
        AssetDatabase.CreateAsset(waterMat, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{data.trackId}_WaterTemp.mat"));
        water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;

        // --- KillZone pod hladinou ---
        GameObject kill = new GameObject("KillZone_Water");
        kill.transform.SetParent(root.transform);
        float top = data.waterLevel + 0.3f;
        kill.transform.position = new Vector3(data.terrainSize / 2f, top / 2f - 5f, data.terrainSize / 2f);
        var box = kill.AddComponent<BoxCollider>();
        box.size = new Vector3(data.terrainSize, top + 10f, data.terrainSize);
        box.isTrigger = true;
        kill.AddComponent<KillZone>();

        AssetDatabase.SaveAssets();
        Selection.activeGameObject = splineGo;
        Debug.Log($"Trať {data.trackId} importována: délka {data.trackLengthM:0} m, {data.knots.Count} bodů, {data.bridges.Count} mosty.");
    }
}
