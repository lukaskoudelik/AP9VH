using UnityEngine;

/// <summary>
/// Jednoduchý AI soupeř: jede po bodech WaypointPath. Pokud se zasekne, vrátí se na trať.
/// Obtížnost se ladí parametrem skill (0.5 = pomalý, 1 = jede naplno).
/// </summary>
[RequireComponent(typeof(TurtleController))]
public class AITurtleDriver : MonoBehaviour
{
    public WaypointPath path;
    [Tooltip("Vzdálenost, při které AI považuje bod za dosažený a míří na další.")]
    public float waypointReachDistance = 5f;
    [Tooltip("Kolik plynu AI dává (0.5–1). Hlavní nastavení obtížnosti.")]
    [Range(0.5f, 1f)] public float skill = 0.9f;
    [Tooltip("Úhel (°), při kterém AI zatáčí naplno. Menší = ostřejší reakce.")]
    public float steerSensitivity = 30f;
    [Tooltip("Po kolika sekundách stání se AI vrátí na trať.")]
    public float stuckTime = 3f;

    TurtleController controller;
    RacerProgress racer;
    int currentIndex;
    float stuckTimer;

    void Awake()
    {
        controller = GetComponent<TurtleController>();
        racer = GetComponent<RacerProgress>();
    }

    void Start()
    {
        if (path == null) Debug.LogWarning($"{name}: AI nemá přiřazenou WaypointPath.", this);
        else currentIndex = path.GetIndexAhead(transform);
    }

    void Update()
    {
        if (path == null || path.Count == 0) return;

        Vector3 toTarget = Flat(path.GetPoint(currentIndex) - transform.position);
        if (toTarget.magnitude < waypointReachDistance)
        {
            currentIndex = (currentIndex + 1) % path.Count;
            toTarget = Flat(path.GetPoint(currentIndex) - transform.position);
        }

        float angle = Vector3.SignedAngle(transform.forward, toTarget, Vector3.up);
        float steer = Mathf.Clamp(angle / steerSensitivity, -1f, 1f);
        float throttle = skill * (Mathf.Abs(angle) > 60f ? 0.5f : 1f); // v ostré zatáčce zpomalí

        controller.SetInput(throttle, steer, false);

        // Detekce uvíznutí (zeď, roh...)
        if (controller.controlsEnabled && controller.ActualSpeed < 1f) stuckTimer += Time.deltaTime;
        else stuckTimer = 0f;

        if (stuckTimer > stuckTime && racer != null && RaceManager.Instance != null)
        {
            stuckTimer = 0f;
            RaceManager.Instance.RespawnRacer(racer);
            currentIndex = path.GetIndexAhead(transform);
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
