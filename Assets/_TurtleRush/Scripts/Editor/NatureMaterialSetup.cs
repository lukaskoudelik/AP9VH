using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turtle Rush > Setup Nature Materials: pro modely Quaternius ve složce Models/Nature
/// vytvoří URP materiály s texturami (kůra s normálovou mapou, listí s průhledností)
/// a přiřadí je všem FBX. Stačí spustit jednou (a znovu po přidání dalších modelů).
/// </summary>
public static class NatureMaterialSetup
{
    const string Folder = "Assets/_TurtleRush/Models/Nature";

    // název materiálu ve FBX -> (barevná textura, normálová mapa, průhledné listí)
    static readonly (string mat, string albedo, string normal, bool foliage)[] Defs =
    {
        ("Bark_NormalTree",   "Bark_NormalTree",    "Bark_NormalTree_Normal",  false),
        ("Bark_DeadTree",     "Bark_DeadTree",      "Bark_DeadTree_Normal",    false),
        ("Bark_TwistedTree",  "Bark_TwistedTree",   "Bark_TwistedTree_Normal", false),
        ("Leaves_NormalTree", "Leaves_NormalTree_C", null, true),
        ("Leaves_TwistedTree","Leaves_TwistedTree_C",null, true),
        ("Leaves_Pine",       "Leaf_Pine_C",        null, true),
        ("Leaves",            "Leaves",             null, true),
        ("Flowers",           "Flowers",            null, true),
        ("Grass",             "Grass",              null, true),
        ("Mushrooms",         "Mushrooms",          null, false),
        ("PathRocks",         "PathRocks_Diffuse",  null, false),
        ("Rocks",             "Rocks_Diffuse",      null, false),
    };

    [MenuItem("Turtle Rush/Setup Nature Materials")]
    static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) { Debug.LogError("Nenalezena složka " + Folder); return; }
        if (!AssetDatabase.IsValidFolder(Folder + "/Materials")) AssetDatabase.CreateFolder(Folder, "Materials");

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { Debug.LogError("Nenalezen URP Lit shader – je projekt v URP?"); return; }

        var mats = new Dictionary<string, Material>();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var d in Defs)
            {
                if (d.normal != null) SetTextureType(d.normal, TextureImporterType.NormalMap, false);
                SetTextureType(d.albedo, TextureImporterType.Default, d.foliage);
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        foreach (var d in Defs)
        {
            string path = $"{Folder}/Materials/M_{d.mat}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;

            m.SetTexture("_BaseMap", Tex(d.albedo));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", d.foliage ? 0.25f : 0.1f);
            m.SetFloat("_Metallic", 0f);

            Texture2D n = d.normal != null ? Tex(d.normal) : null;
            m.SetTexture("_BumpMap", n);
            if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");

            if (d.foliage)
            {
                // listí: průhlednost ořezem (alpha clipping) a viditelné z obou stran
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                m.SetOverrideTag("RenderType", "TransparentCutout");
            }
            else
            {
                m.SetFloat("_AlphaClip", 0f);
                m.DisableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 2f);
                m.renderQueue = -1;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            mats[d.mat] = m;
        }
        mats["Material"] = mats["Leaves_TwistedTree"]; // Bush_Common má navíc nepojmenovaný materiál

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) continue;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.SaveAndReimport();
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Materiály přírody nastaveny: {mats.Count - 1} materiálů, {count} modelů.");
    }

    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

    static void SetTextureType(string name, TextureImporterType type, bool alpha)
    {
        string path = $"{Folder}/{name}.png";
        if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) { Debug.LogWarning("Chybí textura " + path); return; }
        bool changed = t.textureType != type || t.alphaIsTransparency != alpha;
        t.textureType = type;
        if (type == TextureImporterType.Default) t.alphaIsTransparency = alpha;
        if (t.maxTextureSize > 2048) { t.maxTextureSize = 2048; changed = true; }
        if (changed) t.SaveAndReimport();
    }
}
