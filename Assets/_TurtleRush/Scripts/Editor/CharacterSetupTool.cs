using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Turtle Rush > Setup Characters: vytvoří modely všech postav (klasická, malá, silná) ve všech barvách,
/// katalog Resources/TurtleCatalog (postavy, skiny, tratě, ceny, vylepšení) a nastaví AI v otevřené trati.
/// Opakované spuštění zachová vaše úpravy hodnot v katalogu a jen doplní chybějící modely.
/// </summary>
public static class CharacterSetupTool
{
    const string ResDir = "Assets/_TurtleRush/Resources";
    const string CatalogPath = ResDir + "/TurtleCatalog.asset";
    static readonly string[] Shapes = { "Classic", "Small", "Strong" };
    static readonly string[] Skins = { "Green", "Desert", "Dark" };

    [MenuItem("Turtle Rush/Setup Characters (postavy, skiny, tratě)")]
    static void Run() => Setup(false);

    [MenuItem("Turtle Rush/Rebuild Character Models")]
    static void Rebuild() => Setup(true);

    static void Setup(bool rebuildModels)
    {
        // --- modely 3 × 3 ---
        var models = new GameObject[3, 3];
        int n = 0;
        try
        {
            for (int s = 0; s < 3; s++)
                for (int k = 0; k < 3; k++)
                {
                    EditorUtility.DisplayProgressBar("Postavy", $"Model {Shapes[s]} {Skins[k]}", ++n / 9f);
                    models[s, k] = TurtleModelBuilder.EnsureModel(Shapes[s], Skins[k], rebuildModels);
                }
        }
        finally { EditorUtility.ClearProgressBar(); }

        // --- katalog ---
        if (!AssetDatabase.IsValidFolder(ResDir)) AssetDatabase.CreateFolder("Assets/_TurtleRush", "Resources");
        var cat = AssetDatabase.LoadAssetAtPath<TurtleCatalog>(CatalogPath);
        bool fresh = cat == null;
        if (fresh)
        {
            cat = ScriptableObject.CreateInstance<TurtleCatalog>();
            FillDefaults(cat);
            AssetDatabase.CreateAsset(cat, CatalogPath);
        }
        for (int s = 0; s < 3 && s < cat.characters.Count; s++)
            cat.characters[s].models = new[] { models[s, 0], models[s, 1], models[s, 2] };
        ApplyEnglishAndTuning(cat);
        EditorUtility.SetDirty(cat);
        AssetDatabase.SaveAssets();

        // --- AI v otevřené trati: klasický tvar v pouštní a tmavé barvě ---
        var sp = Object.FindFirstObjectByType<RaceSpawner>();
        if (sp != null)
        {
            Undo.RecordObject(sp, "AI models");
            for (int i = 0; i < sp.ai.Count; i++) sp.ai[i].model = models[0, i < 2 ? 1 : 2];
            sp.playerModel = models[0, 0];
            sp.playerName = "You";
            string[] names = { "Sandy", "Dune", "Tank", "Shadow" };
            for (int i = 0; i < sp.ai.Count && i < names.Length; i++) sp.ai[i].name = names[i];
            EditorUtility.SetDirty(sp);
            EditorSceneManager.MarkSceneDirty(sp.gameObject.scene);
            EditorSceneManager.SaveScene(sp.gameObject.scene);
        }

        Selection.activeObject = cat;
        EditorUtility.DisplayDialog("Setup Characters",
            (fresh ? "Katalog vytvořen" : "Katalog aktualizován") + ": Assets/_TurtleRush/Resources/TurtleCatalog\n\n" +
            "• 3 postavy × 3 barvy (modely v Models/Turtle)\n• Ceny, vlastnosti a vylepšení jdou ladit v katalogu\n" +
            (sp != null ? "• AI v této trati mají nové modely\n" : "") + "\nHrajte od scény MainMenu.", "OK");
    }

    /// Anglické texty (vždy) a pomalejší zatáčení (jen pokud jsou ještě původní hodnoty).
    static void ApplyEnglishAndTuning(TurtleCatalog cat)
    {
        void C(string id, string name, string desc, string ability, float oldHandling, float newHandling)
        {
            var c = cat.characters.Find(x => x.id == id);
            if (c == null) return;
            c.displayName = name; c.description = desc; c.ability = ability;
            if (Mathf.Approximately(c.handling, oldHandling)) c.handling = newHandling;
        }
        C("classic", "Classic", "A balanced all-rounder. Decent speed, solid jump – nothing catches it off guard.", "", 120f, 85f);
        C("small", "Small", "Tiny and nimble: faster and more agile, but it only hops low and short.", "short hop – clears logs, not puddles", 140f, 100f);
        C("strong", "Strong", "Heavy knobbly armour. Slower start, but the best jump and the biggest speed gain from upgrades.", "smashes through obstacles", 108f, 75f);
        foreach (var c in cat.characters)
            if (Mathf.Approximately(c.slowPerLevel, 0.08f)) c.slowPerLevel = 0.25f;   // úroveň 5 efektů = bahno nepůsobí
        var small = cat.characters.Find(x => x.id == "small");
        if (small != null && Mathf.Approximately(small.jumpPerLevel, 0.06f)) small.jumpPerLevel = 0.03f; // ani vylepšená malá louži nepřeskočí

        void K(string id, string name) { var k = cat.skins.Find(x => x.id == id); if (k != null) k.displayName = name; }
        K("green", "Green"); K("desert", "Desert"); K("dark", "Dark");

        void T(string id, string name, string desc) { var t = cat.tracks.Find(x => x.id == id); if (t != null) { t.displayName = name; t.description = desc; } }
        T("Track01", "Meadow Run", "A winding dirt path through meadows and fields, past the river with two wooden bridges.");
        T("Track02", "Swamp Trail", "Wetlands full of mud and boardwalks. Rivals here are noticeably faster.");
        T("Track03", "Mountain Pass", "Rocks, hairpins and jumps over ravines. Only for the best turtles.");
    }

    [MenuItem("Turtle Rush/Debug/Give 10 000 Crowns")]
    static void GiveCrowns()
    {
        ProgressManager.AddPoints(10000);
        EditorUtility.DisplayDialog("Crowns", $"Added 10 000 Crowns.\nBalance: {UIKit.Money(ProgressManager.TotalPoints)}", "OK");
    }

    static void FillDefaults(TurtleCatalog cat)
    {
        cat.characters = new List<TurtleCatalog.Character>
        {
            new TurtleCatalog.Character
            {
                id = "classic", displayName = "Klasická", price = 0, scale = 1f,
                description = "Vyvážená želva do každého terénu. Slušná rychlost, solidní skok, nic ji nezaskočí.",
                ability = "",
                maxSpeed = 17f, acceleration = 12f, handling = 120f, stability = 0.5f, jumpForce = 6f, jumpForwardFactor = 1f,
                speedPerLevel = 0.05f, jumpPerLevel = 0.06f, boostPerLevel = 0.1f, slowPerLevel = 0.08f,
                upgradeCosts = new[] { 60, 110, 170, 250 },
            },
            new TurtleCatalog.Character
            {
                id = "small", displayName = "Malá", price = 500, scale = 0.8f,
                description = "Drobná a hbitá: rychlejší a obratnější, ale skáče jen nízko a nakrátko.",
                ability = "lehký poskok – přeskočí poleno, ale ne louži",
                maxSpeed = 18.3f, acceleration = 15f, handling = 140f, stability = 0.25f, jumpForce = 4.2f, jumpForwardFactor = 0.3f,
                speedPerLevel = 0.05f, jumpPerLevel = 0.06f, boostPerLevel = 0.1f, slowPerLevel = 0.08f,
                upgradeCosts = new[] { 60, 110, 170, 250 },
            },
            new TurtleCatalog.Character
            {
                id = "strong", displayName = "Silná", price = 800, scale = 1.15f,
                description = "Těžký hrbolatý pancíř. Pomalejší rozjezd, ale nejlepší skok a největší přírůstek rychlosti z vylepšení.",
                ability = "prorazí kutálející se polena",
                maxSpeed = 16.3f, acceleration = 10f, handling = 108f, stability = 0.95f, jumpForce = 7f, jumpForwardFactor = 1f, smashLogs = true,
                speedPerLevel = 0.065f, jumpPerLevel = 0.06f, boostPerLevel = 0.1f, slowPerLevel = 0.08f,
                upgradeCosts = new[] { 70, 130, 200, 300 },
            },
        };
        cat.skins = new List<TurtleCatalog.Skin>
        {
            new TurtleCatalog.Skin { id = "green",  displayName = "Zelená",  price = 0,   swatch = new Color(0.45f, 0.62f, 0.3f) },
            new TurtleCatalog.Skin { id = "desert", displayName = "Pouštní", price = 300, swatch = new Color(0.85f, 0.62f, 0.32f) },
            new TurtleCatalog.Skin { id = "dark",   displayName = "Tmavá",   price = 300, swatch = new Color(0.3f, 0.34f, 0.32f) },
        };
        cat.tracks = new List<TurtleCatalog.Track>
        {
            new TurtleCatalog.Track { id = "Track01", displayName = "Lesní okruh", sceneName = "Track01_Nature", price = 0,
                description = "Klikatá cesta loukou, dva dřevěné mosty přes řeku a les na obzoru.", color = new Color(0.33f, 0.62f, 0.3f) },
            new TurtleCatalog.Track { id = "Track02", displayName = "Bažinatá stezka", sceneName = "Track02_Swamp", price = 1000, requiresWinOn = "Track01",
                description = "Mokřady plné bahna a lávek. Soupeři jsou tu o poznání rychlejší.", color = new Color(0.25f, 0.5f, 0.5f) },
            new TurtleCatalog.Track { id = "Track03", displayName = "Horský průsmyk", sceneName = "Track03_Mountains", price = 1500, requiresWinOn = "Track02",
                description = "Skály, serpentiny a skoky přes rokle. Jen pro nejlepší želvy.", color = new Color(0.42f, 0.46f, 0.6f) },
        };
    }
}
