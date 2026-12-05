using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Občas vypustí na trať kutálející se poleno: objeví se kus před hráčem a valí se proti směru jízdy.
/// Jakmile ho minou všichni závodníci (je dostatečně za nimi), zmizí.
/// </summary>
public class LogSpawner : MonoBehaviour
{
    public SplineContainer spline;
    public TrackInfo info;
    public GameObject logPrefab;
    public Material fxMaterial;

    [Header("Kdy a kde")]
    [Tooltip("Náhodný interval mezi polenami (s).")]
    public Vector2 interval = new Vector2(10f, 20f);
    [Tooltip("Za kolik sekund od startu se může objevit první poleno.")]
    public float startDelay = 8f;
    [Tooltip("Jak daleko před hráčem se poleno objeví (m).")]
    public Vector2 spawnAhead = new Vector2(70f, 100f);
    public int maxLogs = 3;
    [Tooltip("Polovina šířky cesty (m) – poleno se objeví náhodně napříč cestou.")]
    public float roadHalfWidth = 4.5f;

    [Header("Pohyb")]
    public Vector2 rollSpeed = new Vector2(4f, 7f);
    [Tooltip("Zmizí, když je tolik metrů za posledním závodníkem.")]
    public float despawnBehind = 30f;
    public float maxLifetime = 40f;

    Vector3[] pos, fwd;
    float length, step;
    float timer;
    readonly List<RollingLog> live = new List<RollingLog>();

    public float Length => length;

    void Start()
    {
        if (spline == null) spline = GetComponentInParent<SplineContainer>();
        if (spline == null || logPrefab == null) { Debug.LogWarning("LogSpawner: chybí spline nebo prefab polena.", this); enabled = false; return; }
        length = spline.CalculateLength();
        int n = Mathf.Max(32, Mathf.CeilToInt(length));
        step = length / n;
        pos = new Vector3[n]; fwd = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            pos[i] = (Vector3)spline.EvaluatePosition(t);
            Vector3 f = (Vector3)spline.EvaluateTangent(t); f.y = 0f;
            fwd[i] = f.normalized;
        }
        timer = startDelay;
    }

    void Update()
    {
        live.RemoveAll(l => l == null);
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.State != RaceState.Racing) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(interval.x, interval.y);
        if (live.Count < maxLogs) TrySpawn(rm);
    }

    void TrySpawn(RaceManager rm)
    {
        RacerProgress target = rm.Player != null ? rm.Player : (rm.Racers.Count > 0 ? rm.Racers[0] : null);
        if (target == null) return;
        float d = Progress(target.transform.position) + Random.Range(spawnAhead.x, spawnAhead.y);
        // ne na mostě
        for (int k = 0; k < 6 && OnBridge(d); k++) d += 15f;
        float halfLog = 1.2f;
        float lateral = Random.Range(-roadHalfWidth + halfLog, roadHalfWidth - halfLog);
        var go = Instantiate(logPrefab);
        var log = go.GetComponent<RollingLog>();
        if (log == null) log = go.AddComponent<RollingLog>();
        log.Init(this, d, lateral, Random.Range(rollSpeed.x, rollSpeed.y));
        live.Add(log);
    }

    bool OnBridge(float d)
    {
        if (info == null) return false;
        float t = Wrap01(d / length);
        foreach (Vector2 b in info.bridges) if (t > b.x - 0.02f && t < b.y + 0.02f) return true;
        return false;
    }

    static float Wrap01(float t) => t - Mathf.Floor(t);

    /// <summary>Pozice a směr trati ve vzdálenosti d (m) od startu.</summary>
    public void Pose(float d, out Vector3 p, out Vector3 f, out Vector3 r)
    {
        d = Mathf.Repeat(d, length);
        float x = d / step;
        int i = (int)x % pos.Length, j = (i + 1) % pos.Length;
        float k = x - Mathf.Floor(x);
        p = Vector3.Lerp(pos[i], pos[j], k);
        f = Vector3.Slerp(fwd[i], fwd[j], k).normalized;
        r = Vector3.Cross(Vector3.up, f);
    }

    /// <summary>Vzdálenost (m) od startu podél trati pro bod ve světě (nejbližší bod trati).</summary>
    public float Progress(Vector3 world)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < pos.Length; i += 2)
        {
            float dx = pos[i].x - world.x, dz = pos[i].z - world.z;
            float dd = dx * dx + dz * dz;
            if (dd < bd) { bd = dd; best = i; }
        }
        return best * step;
    }

    public bool ShouldDespawn(float logDist, float age)
    {
        if (age > maxLifetime) return true;
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.Racers.Count == 0) return age > 10f;
        foreach (RacerProgress r in rm.Racers)
        {
            if (r == null) continue;
            float delta = Mathf.Repeat(Progress(r.transform.position) - logDist + length / 2f, length) - length / 2f;
            if (delta < despawnBehind) return false; // poleno je ještě před tímto závodníkem nebo blízko něj
        }
        return true;
    }
}
