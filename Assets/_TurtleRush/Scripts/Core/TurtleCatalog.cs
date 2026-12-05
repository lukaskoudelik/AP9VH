using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Katalog postav, skinů a tratí (asset Resources/TurtleCatalog). Hodnoty jde ladit v Inspectoru.
/// Z postavy + úrovní vylepšení skládá za běhu TurtleStats pro hráče.
/// </summary>
[CreateAssetMenu(fileName = "TurtleCatalog", menuName = "Turtle Rush/Turtle Catalog")]
public class TurtleCatalog : ScriptableObject
{
    public const string Speed = "speed", Jump = "jump", Effect = "effect";
    public static readonly string[] StatIds = { Speed, Jump, Effect };
    public const int MaxLevel = 5;

    [Serializable]
    public class Character
    {
        public string id = "classic";
        public string displayName = "Klasická";
        [TextArea] public string description;
        [Tooltip("Cena v bodech (0 = dostupná od začátku).")]
        public int price;
        [Tooltip("Speciální schopnost (krátký text do menu).")]
        public string ability;
        [Tooltip("Velikost postavy (collider i model).")]
        public float scale = 1f;
        [Tooltip("Modely podle skinu ve stejném pořadí jako seznam skinů.")]
        public GameObject[] models;

        [Header("Základ (úroveň 1)")]
        public float maxSpeed = 17f;
        public float acceleration = 12f;
        public float handling = 120f;
        [Range(0f, 1f)] public float stability = 0.5f;
        public float jumpForce = 6f;
        [Range(0.1f, 1f)] public float jumpForwardFactor = 1f;
        public float boostDuration = 1f;
        public float slowDuration = 1f;
        public bool smashLogs;

        [Header("Přírůstek za úroveň")]
        [Tooltip("Rychlost: +x (podíl) za každé vylepšení. 0.05 = +5 %.")]
        public float speedPerLevel = 0.05f;
        public float jumpPerLevel = 0.06f;
        [Tooltip("Efekty: zrychlení trvá déle o x, zpomalení kratší o y za úroveň.")]
        public float boostPerLevel = 0.1f;
        public float slowPerLevel = 0.25f;

        [Tooltip("Ceny vylepšení na úroveň 2, 3, 4, 5.")]
        public int[] upgradeCosts = { 60, 110, 170, 250 };

        public bool Owned => price <= 0 || ProgressManager.IsCharacterOwned(id);

        public int UpgradeCost(int currentLevel)
            => currentLevel >= MaxLevel ? -1 : upgradeCosts[Mathf.Clamp(currentLevel - 1, 0, upgradeCosts.Length - 1)];

        public float SpeedAt(int lvl) => maxSpeed * (1f + speedPerLevel * (lvl - 1));
        public float JumpAt(int lvl) => jumpForce * (1f + jumpPerLevel * (lvl - 1));
        public float BoostAt(int lvl) => boostDuration * (1f + boostPerLevel * (lvl - 1));
        public float SlowAt(int lvl) => slowDuration * Mathf.Max(0f, 1f - slowPerLevel * (lvl - 1));

        /// <summary>Vlastnosti postavy pro dané úrovně vylepšení.</summary>
        public TurtleStats BuildStats(int speedLvl, int jumpLvl, int effectLvl)
        {
            var s = ScriptableObject.CreateInstance<TurtleStats>();
            s.name = displayName;
            s.turtleName = displayName;
            s.maxSpeed = SpeedAt(speedLvl);
            s.acceleration = acceleration * (1f + speedPerLevel * 0.6f * (speedLvl - 1));
            s.handling = handling;
            s.stability = stability;
            s.jumpForce = JumpAt(jumpLvl);
            s.jumpForwardFactor = jumpForwardFactor;
            s.boostDurationMultiplier = BoostAt(effectLvl);
            s.slowDurationMultiplier = SlowAt(effectLvl);
            s.smashLogs = smashLogs;
            return s;
        }

        public TurtleStats BuildStatsFromProgress()
            => BuildStats(ProgressManager.GetLevel(id, Speed), ProgressManager.GetLevel(id, Jump), ProgressManager.GetLevel(id, Effect));
    }

    [Serializable]
    public class Skin
    {
        public string id = "green";
        public string displayName = "Zelená";
        public int price;
        public Color swatch = Color.green;
        public bool Owned => price <= 0 || ProgressManager.IsSkinOwned(id);
    }

    [Serializable]
    public class Track
    {
        public string id = "Track01";
        public string displayName = "Lesní okruh";
        [TextArea] public string description;
        [Tooltip("Název scény (musí být v Build Settings).")]
        public string sceneName = "Track01_Nature";
        public int price;
        [Tooltip("Trať, kterou je potřeba aspoň jednou vyhrát (prázdné = nic).")]
        public string requiresWinOn;
        public Color color = new Color(0.3f, 0.6f, 0.3f);

        public bool Unlocked => price <= 0 || ProgressManager.IsTrackUnlocked(id);
        public bool Available => Application.CanStreamedLevelBeLoaded(sceneName);
        public bool RequirementMet => string.IsNullOrEmpty(requiresWinOn) || ProgressManager.GetWins(requiresWinOn) > 0;
    }

    public List<Character> characters = new List<Character>();
    public List<Skin> skins = new List<Skin>();
    public List<Track> tracks = new List<Track>();

    static TurtleCatalog cached;
    public static TurtleCatalog Load()
    {
        if (cached == null) cached = Resources.Load<TurtleCatalog>("TurtleCatalog");
        return cached;
    }

    public Character GetCharacter(string id) => characters.Find(c => c.id == id) ?? (characters.Count > 0 ? characters[0] : null);
    public int SkinIndex(string id) { int i = skins.FindIndex(s => s.id == id); return i < 0 ? 0 : i; }
    public Track GetTrack(string id) => tracks.Find(t => t.id == id);

    public GameObject Model(Character c, string skinId)
    {
        if (c == null || c.models == null || c.models.Length == 0) return null;
        int i = Mathf.Clamp(SkinIndex(skinId), 0, c.models.Length - 1);
        return c.models[i] != null ? c.models[i] : c.models[0];
    }
}
