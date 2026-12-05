using UnityEngine;

/// <summary>
/// Ovoce na trati (jahoda). Kdo ho sebere, na chvíli zrychlí. Ovoce se točí a pohupuje
/// a po chvíli se znovu objeví. Collider musí být Trigger.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FruitBoost : MonoBehaviour
{
    [Header("Efekt")]
    public float speedMultiplier = 1.25f;
    public float duration = 1.5f;
    public float respawnTime = 6f;

    [Header("Pozice")]
    [Tooltip("Počet možných míst napříč cestou. Ovoce je vždy jen na jednom z nich (náhodně, mění se po každém sebrání).")]
    public int lanes = 3;
    public float laneSpacing = 2.5f;

    [Header("Vzhled")]
    public Transform visual;
    public float spinSpeed = 90f;
    public float bobHeight = 0.12f;
    public float bobSpeed = 2.2f;
    public Color fxColor = new Color(1f, 0.25f, 0.25f);
    public Material fxMaterial;

    Collider col;
    Vector3 origin;
    Vector3 visualPos, visualScale;
    float offset, respawnAt, pop = 1f;
    bool active = true;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) { visualPos = visual.localPosition; visualScale = visual.localScale; }
        offset = Random.value * 10f;
        origin = transform.position;
        PickLane();
    }

    void PickLane()
    {
        if (lanes <= 1) return;
        int lane = Random.Range(0, lanes);
        transform.position = origin + transform.right * (lane - (lanes - 1) * 0.5f) * laneSpacing;
    }

    void Update()
    {
        if (!active)
        {
            if (Time.time >= respawnAt) SetActive(true);
            return;
        }
        if (visual == null) return;
        pop = Mathf.MoveTowards(pop, 1f, Time.deltaTime * 3f);
        float popScale = 1f + Mathf.Sin(pop * Mathf.PI) * 0.3f * (1f - pop) + (pop - 1f);
        visual.localPosition = visualPos + Vector3.up * Mathf.Sin((Time.time + offset) * bobSpeed) * bobHeight;
        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        visual.localScale = visualScale * Mathf.Max(0.01f, popScale);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!active) return;
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle == null) return;
        turtle.ApplyBoost(speedMultiplier, duration);
        if (visual != null) Fx.Burst(visual.position, fxColor, 20, fxMaterial, 5f, 0.2f, 1.5f);
        SetActive(false);
        respawnAt = Time.time + respawnTime;
    }

    void SetActive(bool a)
    {
        active = a;
        col.enabled = a;
        if (visual != null) visual.gameObject.SetActive(a);
        if (a) { pop = 0f; PickLane(); }
    }
}
