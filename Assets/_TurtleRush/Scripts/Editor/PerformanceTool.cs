using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Turtle Rush > Optimize Performance: zrychlí vykreslování scény s tratí.
/// Malým objektům (tráva, květiny, oblázky, houby) vypne stíny, okolním terénům sníží dohled stromů
/// a detail, zkrátí vzdálenost stínů a zapne GPU instancing na materiálech přírody.
/// </summary>
public static class PerformanceTool
{
    [MenuItem("Turtle Rush/Optimize Performance")]
    static void Run()
    {
        string summary = Apply();
        EditorUtility.DisplayDialog("Optimize Performance", summary +
            "\n\nScénu uložte (Ctrl+S).\n\nTip: v editoru hra běží pomaleji než v buildu. Během hraní zavřete okno Scene a nechte jen Game.", "OK");
    }

    /// Drobné díly modelů (oči, drápky, bublinky, lístky...) nevrhají stín – na pohyblivých věcech to hodně ušetří.
    static readonly string[] SmallParts = { "Claw", "Pupil", "Shine", "Nostril", "Mouth", "Bubble", "Leaves", "Stem", "Tail" };

    static int PrefabShadows(string folder)
    {
        int changed = 0;
        if (!AssetDatabase.IsValidFolder(folder)) return 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                bool small = false;
                foreach (string n in SmallParts) if (r.name.StartsWith(n)) small = true;
                if (small && r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; dirty = true; changed++; }
            }
            if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        return changed;
    }

    public static string Apply()
    {
        int prefabParts = PrefabShadows("Assets/_TurtleRush/Models/Turtle") + PrefabShadows("Assets/_TurtleRush/Models/Items");
        int noShadow = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.GetComponentInParent<TurtleRig>() != null) continue;
            Vector3 size = r.bounds.size;
            if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 1.3f && r.shadowCastingMode != ShadowCastingMode.Off)
            {
                Undo.RecordObject(r, "No shadows");
                r.shadowCastingMode = ShadowCastingMode.Off;
                noShadow++;
            }
        }

        int terrains = 0;
        foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(t, "Terrain settings");
            var tc = t.GetComponent<TerrainCollider>();
            bool surrounding = tc != null && !tc.enabled;
            if (surrounding)
            {
                t.treeDistance = 450f;
                t.heightmapPixelError = 12f;
                t.basemapDistance = 150f;
            }
            else
            {
                t.heightmapPixelError = 6f;
                t.basemapDistance = 250f;
            }
            t.drawInstanced = true;
            terrains++;
        }

        RenderPipelineAsset rp = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
        if (rp is UniversalRenderPipelineAsset urp)
        {
            Undo.RecordObject(urp, "URP shadows");
            urp.shadowDistance = 70f;
            urp.shadowCascadeCount = 2;
            EditorUtility.SetDirty(urp);
        }

        int mats = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_TurtleRush/Models" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m != null && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); mats++; }
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return $"• Stíny vypnuty u {noShadow} malých objektů ve scéně a {prefabParts} drobných dílů želv a předmětů\n" +
               $"• Upraveno terénů: {terrains}\n• Vzdálenost stínů: 70 m\n• Instancing zapnut u {mats} materiálů";
    }
}
