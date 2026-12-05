using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Na začátku závodu vytvoří hráče a AI soupeře z prefabů, každému dá model (barvu), vlastnosti a jméno,
/// postaví je na start (StartGrid), nastaví počet kol, kameru a případně vytvoří UI.
/// Želvy tak nemusí být ve scéně ručně – stačí tento objekt.
/// </summary>
[DefaultExecutionOrder(-300)]
public class RaceSpawner : MonoBehaviour
{
    [Serializable]
    public class AISlot
    {
        public string name = "AI";
        [Tooltip("Model želvy (barva). Prázdné = model z AI prefabu.")]
        public GameObject model;
        public TurtleStats stats;
        [Range(0.5f, 1f)] public float skill = 0.9f;
    }

    [Header("Hráč")]
    public GameObject playerPrefab;
    [Tooltip("Prázdné = model z prefabu hráče.")]
    public GameObject playerModel;
    [Tooltip("Prázdné = vlastnosti z prefabu hráče.")]
    public TurtleStats playerStats;
    public string playerName = "You";

    [Header("Soupeři")]
    public GameObject aiPrefab;
    public List<AISlot> ai = new List<AISlot>();

    [Tooltip("Soupeři dostanou náhodnou postavu a skin z katalogu podle obtížnosti tratě (jméno a obtížnost zůstanou ze seznamu).")]
    public bool randomAI = true;

    [Header("Závod")]
    [Min(1)] public int laps = 3;
    [Tooltip("Body za 1., 2., 3., ... místo.")]
    public int[] pointsForPosition = { 100, 70, 45, 25, 10 };
    [Tooltip("Vytvořit HUD a cílové menu, pokud ve scéně žádné není.")]
    public bool createUIIfMissing = true;

    public GameObject SpawnedPlayer { get; private set; }

    void Awake()
    {
        // želvy, které zůstaly ve scéně z dřívějška, nahradíme
        foreach (var r in FindObjectsByType<RacerProgress>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            r.gameObject.SetActive(false);
            Destroy(r.gameObject);
        }

        var rm = FindFirstObjectByType<RaceManager>();
        if (rm != null)
        {
            rm.totalLaps = laps;
            rm.unlockTrackId = ""; // tratě se odemykají v menu (vítězství + body)
            var sel = TurtleCatalog.Load()?.GetTrack(ProgressManager.SelectedTrack);
            if (sel != null && sel.sceneName == gameObject.scene.name) rm.trackId = sel.id;
            if (pointsForPosition != null && pointsForPosition.Length > 0) rm.pointsForPosition = pointsForPosition;
        }

        List<Pose> spots = Spots(1 + ai.Count);
        var holder = new GameObject("_SpawnHolder");
        holder.SetActive(false); // instance se "probudí" až po výměně modelu a nastavení

        WaypointPath path = FindFirstObjectByType<WaypointPath>();

        // zvolená postava, skin a vylepšení z menu
        GameObject pModel = playerModel;
        TurtleStats pStats = playerStats;
        float pScale = 1f;
        TurtleCatalog cat = TurtleCatalog.Load();
        if (cat != null)
        {
            TurtleCatalog.Character ch = cat.GetCharacter(ProgressManager.SelectedCharacter);
            if (ch != null && ch.Owned)
            {
                GameObject m = cat.Model(ch, ProgressManager.SelectedSkin);
                if (m != null) pModel = m;
                pStats = ch.BuildStatsFromProgress();
                pScale = ch.scale;
            }
        }
        SpawnedPlayer = Spawn(playerPrefab, pModel, pStats, spots[0], holder.transform, playerName, 1f, true, path, pScale);
        if (cat != null && randomAI && cat.characters.Count > 0)
            SpawnRandomAI(cat, spots, holder.transform, path);
        else
            for (int i = 0; i < ai.Count; i++)
                Spawn(aiPrefab, ai[i].model, ai[i].stats, spots[i + 1], holder.transform, ai[i].name, ai[i].skill, false, path);
        Destroy(holder);

        var cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null && SpawnedPlayer != null) cam.target = SpawnedPlayer.transform;

        if (createUIIfMissing && FindFirstObjectByType<RaceHUD>() == null) RaceUIFactory.Create();
    }

    GameObject Spawn(GameObject prefab, GameObject model, TurtleStats stats, Pose spot, Transform holder,
                     string racerName, float skill, bool isPlayer, WaypointPath path, float scale = 1f)
    {
        if (prefab == null) { Debug.LogError("RaceSpawner: chybí prefab želvy.", this); return null; }
        GameObject go = Instantiate(prefab, spot.position, spot.rotation, holder);
        go.name = isPlayer ? "Player_" + racerName : "AI_" + racerName;

        // velikost postavy: collider se zvětší/zmenší, spodek zůstane na zemi
        if (!Mathf.Approximately(scale, 1f))
        {
            var cap = go.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                float half = cap.direction == 1 ? cap.height / 2f : cap.radius;
                float bottom = cap.center.y - half;
                cap.radius *= scale;
                cap.height *= scale;
                float newHalf = cap.direction == 1 ? cap.height / 2f : cap.radius;
                cap.center = new Vector3(cap.center.x, bottom + newHalf, cap.center.z * scale);
            }
        }

        if (model != null)
        {
            TurtleRig oldRig = go.GetComponentInChildren<TurtleRig>(true);
            Vector3 lp = Vector3.zero;
            if (oldRig != null) { lp = oldRig.transform.localPosition; DestroyImmediate(oldRig.gameObject); }
            GameObject m = Instantiate(model, go.transform);
            m.transform.localPosition = lp;
            m.transform.localRotation = Quaternion.identity;
            var anim = go.GetComponent<TurtleAnimator>();
            if (anim != null) anim.rig = m.GetComponent<TurtleRig>();
        }

        var ctrl = go.GetComponent<TurtleController>();
        if (stats != null && ctrl != null) ctrl.stats = stats;

        var rp = go.GetComponent<RacerProgress>();
        if (rp != null) { rp.isPlayer = isPlayer; rp.racerName = racerName; }

        if (isPlayer)
        {
            var aiDrv = go.GetComponent<AITurtleDriver>();
            if (aiDrv != null) DestroyImmediate(aiDrv);
        }
        else
        {
            var input = go.GetComponent<PlayerTurtleInput>();
            if (input != null) DestroyImmediate(input);
            var aiDrv = go.GetComponent<AITurtleDriver>();
            if (aiDrv != null) { aiDrv.skill = skill; if (aiDrv.path == null) aiDrv.path = path; }
        }

        go.transform.SetParent(null, true); // teď proběhne Awake všech komponent
        return go;
    }

    /// Náhodné postavy soupeřů. 1. trať: hlavně klasické + 1–2 malé, silné až na dalších tratích.
    /// Úrovně vylepšení soupeřů rostou s obtížností tratě.
    void SpawnRandomAI(TurtleCatalog cat, List<Pose> spots, Transform holder, WaypointPath path)
    {
        int tier = 0;
        for (int i = 0; i < cat.tracks.Count; i++)
            if (cat.tracks[i].sceneName == gameObject.scene.name) tier = i;

        // váhy postav: klasická, malá, silná
        float[] w = tier == 0 ? new[] { 0.75f, 0.25f, 0f } : tier == 1 ? new[] { 0.45f, 0.3f, 0.25f } : new[] { 0.34f, 0.33f, 0.33f };
        var rng = new System.Random(System.Environment.TickCount);
        var picks = new List<int>();
        for (int i = 0; i < ai.Count; i++)
        {
            double r = rng.NextDouble() * (w[0] + w[1] + w[2]);
            picks.Add(r < w[0] ? 0 : r < w[0] + w[1] ? 1 : 2);
        }
        if (tier == 0 && ai.Count > 1 && !picks.Contains(1)) picks[rng.Next(picks.Count)] = 1; // aspoň jedna malá
        int lvlMin = tier == 0 ? 1 : tier == 1 ? 2 : 3, lvlMax = tier == 0 ? 3 : tier == 1 ? 4 : 5;

        for (int i = 0; i < ai.Count; i++)
        {
            var ch = cat.characters[Mathf.Min(picks[i], cat.characters.Count - 1)];
            string skin = cat.skins[rng.Next(cat.skins.Count)].id;
            int sp = rng.Next(lvlMin, lvlMax + 1), jp = rng.Next(lvlMin, lvlMax + 1), fx = rng.Next(lvlMin, lvlMax + 1);
            Spawn(aiPrefab, cat.Model(ch, skin), ch.BuildStats(sp, jp, fx), spots[i + 1], holder, ai[i].name, ai[i].skill, false, path, ch.scale);
        }
    }

    List<Pose> Spots(int count)
    {
        var list = new List<Pose>();
        StartGrid grid = FindFirstObjectByType<StartGrid>();
        if (grid != null)
        {
            var children = new List<Transform>();
            foreach (Transform t in grid.transform) children.Add(t);
            children.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (Transform t in children) list.Add(new Pose(t.position, t.rotation));
        }
        if (list.Count == 0) list.Add(new Pose(transform.position, transform.rotation));
        // chybějící místa: další řady dozadu
        while (list.Count < count)
        {
            Pose src = list[Mathf.Max(0, list.Count - 2)];
            list.Add(new Pose(src.position - src.rotation * Vector3.forward * 6f, src.rotation));
        }
        return list;
    }
}
