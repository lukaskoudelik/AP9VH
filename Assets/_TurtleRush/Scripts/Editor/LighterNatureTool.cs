using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Turtle Rush > Lighter Nature (výkon): jedním kliknutím zruší hustý les, prořídí drobnosti (květiny,
/// tráva, oblázky), sníží počet stromů na okolních kopcích a použije všechny optimalizace výkonu.
/// </summary>
public static class LighterNatureTool
{
    [MenuItem("Turtle Rush/Lighter Nature (výkon)")]
    static void Run()
    {
        var tb = Object.FindFirstObjectByType<TrackBuilder>();
        var ns = Object.FindFirstObjectByType<NatureScatter>();
        if (tb == null || ns == null) { EditorUtility.DisplayDialog("Lighter Nature", "Otevřete scénu s tratí (TrackSpline s TrackBuilder a NatureScatter).", "OK"); return; }

        // 1) příroda kolem trati: nová lehčí pravidla a nové rozmístění
        Undo.RecordObject(ns, "Nature rules");
        NatureDefaults.Fill(ns);
        EditorUtility.SetDirty(ns);
        NatureScatterGenerator.Scatter(ns);

        // 2) okolní kopce: méně stromů
        Undo.RecordObject(tb, "Trees");
        tb.treesPerTerrain = 600;
        EditorUtility.SetDirty(tb);
        WorldBorderGenerator.Build(tb);

        // 3) stíny, terény, instancing
        string perf = PerformanceTool.Apply();

        int count = 0;
        var root = GameObject.Find(tb.GetComponent<TrackInfo>().trackId + "_Nature");
        if (root != null) count = root.GetComponentsInChildren<Renderer>().Length;

        EditorSceneManager.MarkSceneDirty(tb.gameObject.scene);
        EditorSceneManager.SaveScene(tb.gameObject.scene);
        EditorUtility.DisplayDialog("Lighter Nature",
            $"Hotovo, scéna uložena.\n\n• Objektů přírody kolem trati: {count}\n• Stromů na jednom okolním kopci: 600\n{perf}", "OK");
    }
}
