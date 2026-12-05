using UnityEngine;

/// <summary>
/// AI soupeř: jede plynule po trase (míří na bod kus před sebou, ne na nejbližší waypoint),
/// před ostrou zatáčkou přibrzdí, drží si vlastní stopu, přeskakuje kutálející se polena
/// a mírně se přizpůsobuje hráči (dotahuje, když je pozadu, ubere, když je daleko vpředu).
/// </summary>
[RequireComponent(typeof(TurtleController))]
public class AITurtleDriver : MonoBehaviour
{
    public WaypointPath path;
    [Tooltip("Obtížnost 0.5–1: ovlivňuje maximální rychlost (0.5 = 88 %, 1 = 100 % rychlosti postavy).")]
    [Range(0.5f, 1f)] public float skill = 0.9f;

    [Header("Řízení")]
    [Tooltip("Jak daleko před sebe míří (m) + kolik přidá za každý m/s.")]
    public float lookAhead = 5f;
    public float lookAheadPerSpeed = 0.4f;
    [Tooltip("Úhel (°), při kterém zatáčí naplno.")]
    public float steerAngle = 22f;
    [Tooltip("Jak daleko dopředu hledá zatáčky (m).")]
    public float cornerLookAhead = 24f;
    [Tooltip("Kolik ubere plynu v nejostřejší zatáčce (0–1).")]
    [Range(0f, 1f)] public float cornerSlowdown = 0.45f;
    [Tooltip("Max. odchylka vlastní stopy od středu trati (m).")]
    public float laneRange = 1.3f;

    [Header("Dotahování (rubber band)")]
    public bool rubberBand = true;
    [Tooltip("Vzdálenost od hráče (m), při které je efekt naplno.")]
    public float rubberRange = 80f;
    [Range(0f, 0.3f)] public float maxCatchUp = 0.12f;
    [Range(0f, 0.3f)] public float maxHoldBack = 0.08f;

    [Header("Ostatní")]
    public bool jumpOverLogs = true;
    [Tooltip("Po kolika sekundách stání se AI vrátí na trať.")]
    public float stuckTime = 3f;

    TurtleController controller;
    RacerProgress racer;
    int seg;              // index úseku trasy (mezi bodem seg a seg+1)
    float laneOffset, laneTarget, laneTimer;
    float stuckTimer, rubberTimer, rubberScale = 1f;
    float pathLength;
    readonly RaycastHit[] hits = new RaycastHit[6];

    void Awake()
    {
        controller = GetComponent<TurtleController>();
        racer = GetComponent<RacerProgress>();
        controller.steerResponse = Mathf.Max(controller.steerResponse, 6f); // AI reaguje rychleji než klávesnice
        laneOffset = laneTarget = Random.Range(-laneRange, laneRange);
    }

    void Start()
    {
        if (path == null) path = FindFirstObjectByType<WaypointPath>();
        if (path == null || path.Count < 2) { Debug.LogWarning($"{name}: AI nemá trasu (WaypointPath).", this); enabled = false; return; }
        for (int i = 0; i < path.Count; i++) pathLength += Vector3.Distance(P(i), P(i + 1));
        seg = NearestSegment(transform.position);
    }

    Vector3 P(int i) { int n = path.Count; return path.GetPoint(((i % n) + n) % n); }

    int NearestSegment(Vector3 pos)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < path.Count; i++)
        {
            float d = DistToSegment(pos, P(i), P(i + 1), out _);
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    static float DistToSegment(Vector3 p, Vector3 a, Vector3 b, out float t)
    {
        Vector3 ab = b - a; ab.y = 0f;
        Vector3 ap = p - a; ap.y = 0f;
        t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        Vector3 c = a + ab * t; c.y = p.y;
        Vector3 d = p - c; d.y = 0f;
        return d.magnitude;
    }

    /// Bod na trase o "dist" metrů dál od pozice (seg, t). Vrací i směr trasy v tom bodě.
    Vector3 PointAhead(int s, float t, float dist, out Vector3 dir)
    {
        Vector3 a = P(s), b = P(s + 1);
        float segLen = Vector3.Distance(a, b);
        float remain = segLen * (1f - t);
        int guard = 0;
        while (dist > remain && guard++ < path.Count)
        {
            dist -= remain;
            s++;
            a = P(s); b = P(s + 1);
            segLen = Vector3.Distance(a, b);
            remain = segLen;
            t = 0f;
        }
        dir = (b - a); dir.y = 0f; dir.Normalize();
        float k = t + dist / Mathf.Max(0.001f, segLen);
        return Vector3.Lerp(a, b, k);
    }

    void Update()
    {
        if (path == null) return;
        Vector3 pos = transform.position;

        // posun po trase (hledá jen kousek dopředu, ať nepřeskočí do jiné části okruhu)
        float bestD = DistToSegment(pos, P(seg), P(seg + 1), out float tSeg);
        for (int k = 1; k <= 3; k++)
        {
            float d = DistToSegment(pos, P(seg + k), P(seg + k + 1), out float tk);
            if (d < bestD) { bestD = d; seg = (seg + k) % path.Count; tSeg = tk; }
        }
        if (bestD > 25f) { seg = NearestSegment(pos); DistToSegment(pos, P(seg), P(seg + 1), out tSeg); }

        // vlastní stopa – občas se trochu přesune
        laneTimer -= Time.deltaTime;
        if (laneTimer <= 0f) { laneTimer = Random.Range(3f, 7f); laneTarget = Random.Range(-laneRange, laneRange); }
        laneOffset = Mathf.MoveTowards(laneOffset, laneTarget, Time.deltaTime * 0.6f);

        float speed = Mathf.Abs(controller.CurrentSpeed);
        Vector3 target = PointAhead(seg, tSeg, lookAhead + speed * lookAheadPerSpeed, out Vector3 pathDir);
        Vector3 right = Vector3.Cross(Vector3.up, pathDir);
        target += right * laneOffset;

        Vector3 to = target - pos; to.y = 0f;
        float angle = Vector3.SignedAngle(Flat(transform.forward), to, Vector3.up);
        float steer = Mathf.Clamp(angle / steerAngle, -1f, 1f);

        // zatáčka před námi: přibrzdit podle ostrosti a rychlosti
        PointAhead(seg, tSeg, cornerLookAhead, out Vector3 farDir);
        float corner = Vector3.Angle(pathDir, farDir);
        float maxSpeed = controller.stats != null ? controller.stats.maxSpeed : 17f;
        float sharp = Mathf.Clamp01((corner - 25f) / 70f) * Mathf.Clamp01(speed / (maxSpeed * 0.6f));
        float throttle = 1f - cornerSlowdown * sharp;
        if (Mathf.Abs(angle) > 70f) throttle = Mathf.Min(throttle, 0.5f);

        // přeskočit poleno
        bool jump = false;
        if (jumpOverLogs && controller.IsGrounded)
        {
            float reach = 2.5f + speed * 0.3f;
            int count = Physics.SphereCastNonAlloc(pos + Vector3.up * 0.4f, 0.5f, Flat(transform.forward), hits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<RollingLog>() != null) { jump = true; break; }
        }

        // obtížnost + dotahování
        rubberTimer -= Time.deltaTime;
        if (rubberTimer <= 0f) { rubberTimer = 0.5f; rubberScale = ComputeRubber(); }
        controller.speedScale = Mathf.Lerp(0.88f, 1f, (skill - 0.5f) / 0.5f) * rubberScale;

        controller.SetInput(throttle, steer, jump);

        // uvíznutí
        if (controller.controlsEnabled && controller.ActualSpeed < 1f) stuckTimer += Time.deltaTime;
        else stuckTimer = 0f;
        if (stuckTimer > stuckTime && racer != null && RaceManager.Instance != null)
        {
            stuckTimer = 0f;
            RaceManager.Instance.RespawnRacer(racer);
            seg = NearestSegment(transform.position);
        }
    }

    float Progress(Vector3 pos, RacerProgress rp)
    {
        int s = NearestSegment(pos);
        DistToSegment(pos, P(s), P(s + 1), out float t);
        float d = 0f;
        for (int i = 0; i < s; i++) d += Vector3.Distance(P(i), P(i + 1));
        d += Vector3.Distance(P(s), P(s + 1)) * t;
        int lap = rp != null ? rp.currentLap : 1;
        if (lap == 1 && d > pathLength * 0.8f) d -= pathLength; // ještě před první cílovou čárou
        return (lap - 1) * pathLength + d;
    }

    float ComputeRubber()
    {
        if (!rubberBand) return 1f;
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.Player == null || rm.State != RaceState.Racing || rm.Player.finished) return 1f;
        float delta = Progress(rm.Player.transform.position, rm.Player) - Progress(transform.position, racer);
        if (delta > 0f) return 1f + maxCatchUp * Mathf.Clamp01(delta / rubberRange);   // AI je pozadu → dotáhne
        return 1f - maxHoldBack * Mathf.Clamp01(-delta / rubberRange);                   // AI je vpředu → trochu ubere
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
