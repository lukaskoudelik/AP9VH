using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Turtle Rush > Setup Race: v otevřené scéně s tratí připraví závod (hráč + 4 AI ve dvou barvách, 3 kola,
/// UI s cílovým menu) a propojí hlavní menu s touto tratí (tlačítko Hrát, scény v buildu).
/// </summary>
public static class RaceSetupTool
{
    const string Prefabs = "Assets/_TurtleRush/Prefabs/";
    const string Data = "Assets/_TurtleRush/Data/";
    const string MenuScene = "Assets/_TurtleRush/Scenes/MainMenu.unity";

    [MenuItem("Turtle Rush/Setup Race (hráč + 4 AI, menu)")]
    static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        var tb = Object.FindFirstObjectByType<TrackBuilder>();
        if (tb == null) { EditorUtility.DisplayDialog("Setup Race", "Otevřete scénu s tratí (Track01_Nature).", "OK"); return; }
        if (string.IsNullOrEmpty(scene.path)) { EditorUtility.DisplayDialog("Setup Race", "Scénu nejdřív uložte.", "OK"); return; }
        var info = tb.GetComponent<TrackInfo>();

        // --- modely ---
        GameObject desert = TurtleModelBuilder.EnsurePreset("Desert");
        GameObject dark = TurtleModelBuilder.EnsurePreset("Dark");

        GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Turtle_Player.prefab");
        GameObject aiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Turtle_AI.prefab");
        if (player == null || aiPrefab == null)
        {
            EditorUtility.DisplayDialog("Setup Race", "Nenalezen prefab Prefabs/Turtle_Player nebo Prefabs/Turtle_AI.", "OK");
            return;
        }
        EnsureAiComponents(aiPrefab);

        TurtleStats S(string n) => AssetDatabase.LoadAssetAtPath<TurtleStats>(Data + n + ".asset");

        // --- želvy ze scény pryč (nově je vytváří RaceSpawner) ---
        foreach (var r in Object.FindObjectsByType<RacerProgress>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Undo.DestroyObjectImmediate(r.gameObject);

        // --- RaceSpawner ---
        var sp = Object.FindFirstObjectByType<RaceSpawner>();
        if (sp == null)
        {
            var go = new GameObject("RaceSpawner");
            Undo.RegisterCreatedObjectUndo(go, "RaceSpawner");
            sp = go.AddComponent<RaceSpawner>();
        }
        Undo.RecordObject(sp, "RaceSpawner");
        sp.playerPrefab = player;
        sp.aiPrefab = aiPrefab;
        sp.playerStats = S("Stats_Shelly");
        sp.laps = 3;
        sp.ai = new List<RaceSpawner.AISlot>
        {
            new RaceSpawner.AISlot { name = "Písečka", model = desert, stats = S("Stats_Rychlik"), skill = 0.88f },
            new RaceSpawner.AISlot { name = "Duna",    model = desert, stats = S("Stats_Hbita"),   skill = 0.93f },
            new RaceSpawner.AISlot { name = "Tank",    model = dark,   stats = S("Stats_Tank"),    skill = 0.97f },
            new RaceSpawner.AISlot { name = "Stín",    model = dark,   stats = S("Stats_Shelly"),  skill = 0.9f },
        };
        EditorUtility.SetDirty(sp);

        // --- kamera ---
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (cam != null && cam.GetComponent<CameraFollow>() == null) Undo.AddComponent<CameraFollow>(cam.gameObject);

        // --- RaceManager ---
        var rm = Object.FindFirstObjectByType<RaceManager>();
        if (rm != null)
        {
            Undo.RecordObject(rm, "RaceManager");
            rm.totalLaps = 3;
            if (info != null) rm.trackId = info.trackId;
            EditorUtility.SetDirty(rm);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // --- scény v buildu: menu první, pak tato trať ---
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(scene.path, true),
        };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != MenuScene && s.path != scene.path) list.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = list.ToArray();

        // --- hlavní menu: tlačítko Hrát vede sem ---
        string trackScene = Path.GetFileNameWithoutExtension(scene.path);
        if (File.Exists(MenuScene))
        {
            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Additive);
            foreach (GameObject root in menu.GetRootGameObjects())
                foreach (MainMenu mm in root.GetComponentsInChildren<MainMenu>(true))
                {
                    mm.firstTrackScene = trackScene;
                    if (info != null) mm.firstTrackId = info.trackId;
                    mm.modernUI = true;
                    mm.previewModel = TurtleModelBuilder.EnsurePreset("Green");
                    var decor = new List<GameObject>();
                    foreach (string n in new[] { "Bush_Common_Flowers", "Flower_4_Group", "Rock_Medium_1", "Pine_2", "Grass_Wispy_Tall", "CommonTree_2", "Fern_1", "Flower_3_Group", "Mushroom_Common" })
                    {
                        var d = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TurtleRush/Models/Nature/" + n + ".fbx");
                        if (d != null) decor.Add(d);
                    }
                    mm.decor = decor.ToArray();
                    EditorUtility.SetDirty(mm);
                }
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);
            EditorSceneManager.CloseScene(menu, true);
        }

        Selection.activeGameObject = sp.gameObject;
        EditorUtility.DisplayDialog("Setup Race",
            "Hotovo.\n\n• Závod: hráč + 4 AI (2 pouštní, 2 tmavé), 3 kola\n• UI a cílové menu se vytvoří při spuštění\n• Hlavní menu → Hrát spustí " + trackScene +
            "\n\nHru hrajte od scény MainMenu.", "OK");
    }

    /// AI prefab musí mít AI řízení a nesmí mít ovládání hráče.
    static void EnsureAiComponents(GameObject aiPrefab)
    {
        string path = AssetDatabase.GetAssetPath(aiPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool changed = false;
        var input = root.GetComponent<PlayerTurtleInput>();
        if (input != null) { Object.DestroyImmediate(input); changed = true; }
        if (root.GetComponent<AITurtleDriver>() == null) { root.AddComponent<AITurtleDriver>(); changed = true; }
        if (root.GetComponent<TurtleAnimator>() == null) { root.AddComponent<TurtleAnimator>(); changed = true; }
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
