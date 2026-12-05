using UnityEngine;

/// <summary>
/// Kutálející se poleno (vytváří LogSpawner). Valí se proti směru jízdy, při nárazu odhodí želvu dozadu.
/// Želva ho musí objet nebo přeskočit.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class RollingLog : MonoBehaviour, ISmashable
{
    public float radius = 0.32f;
    [Tooltip("Rychlost, kterou poleno odhodí želvu dozadu (m/s).")]
    public float knockbackSpeed = 7f;
    [Tooltip("Malý poskok želvy při nárazu (m/s).")]
    public float knockbackHop = 3.5f;
    public Color dustColor = new Color(0.55f, 0.45f, 0.32f);

    LogSpawner spawner;
    Rigidbody rb;
    Collider[] myColliders;
    float dist, lateral, speed, roll, age, checkTimer, appear;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        myColliders = GetComponentsInChildren<Collider>();
    }

    public void Init(LogSpawner s, float d, float lat, float spd)
    {
        spawner = s; dist = d; lateral = lat; speed = spd;
        Place(true);
        transform.localScale = Vector3.one * 0.01f;
    }

    void FixedUpdate()
    {
        if (spawner == null) return;
        float dt = Time.fixedDeltaTime;
        age += dt;
        dist -= speed * dt;
        roll += speed / radius * Mathf.Rad2Deg * dt;
        Place(false);
    }

    void Update()
    {
        if (spawner == null) return;
        appear = Mathf.MoveTowards(appear, 1f, Time.deltaTime * 2.5f);
        transform.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, appear);

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = 0.5f;
            if (spawner.ShouldDespawn(dist, age))
            {
                Fx.Burst(transform.position, dustColor, 12, spawner.fxMaterial, 2.5f, 0.3f, 0.3f);
                Destroy(gameObject);
            }
        }
    }

    void Place(bool snap)
    {
        spawner.Pose(dist, out Vector3 p, out Vector3 f, out Vector3 r);
        Vector3 position = p + r * lateral + Vector3.up * radius;
        // osa polena napříč tratí, kutálí se ve směru -f (proti jízdě)
        Quaternion rotation = Quaternion.LookRotation(-f, Vector3.up) * Quaternion.Euler(roll, 0f, 0f);
        if (snap) { transform.SetPositionAndRotation(position, rotation); rb.position = position; rb.rotation = rotation; }
        else { rb.MovePosition(position); rb.MoveRotation(rotation); }
    }

    void OnCollisionEnter(Collision collision) => Hit(collision.collider);
    void OnTriggerEnter(Collider other) => Hit(other);

    bool smashed;

    /// <summary>Silná želva poleno prorazí: třísky, poleno zmizí, želva jede dál bez zpomalení.</summary>
    public void Smash(TurtleController turtle)
    {
        if (smashed) return;
        smashed = true;
        foreach (Collider c in turtle.GetComponentsInChildren<Collider>())
            foreach (Collider m in myColliders) Physics.IgnoreCollision(c, m, true);
        if (spawner != null)
        {
            Fx.Burst(transform.position, new Color(0.62f, 0.45f, 0.28f), 30, spawner.fxMaterial, 7f, 0.3f, 2f);
            Fx.Burst(transform.position, dustColor, 14, spawner.fxMaterial, 3f, 0.45f, 0.3f);
        }
        Destroy(gameObject);
    }

    void Hit(Collider other)
    {
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle == null) return;
        if (turtle.stats != null && turtle.stats.smashLogs) { Smash(turtle); return; }
        turtle.Knockback(knockbackSpeed + speed * 0.5f, knockbackHop);
        if (spawner != null) Fx.Burst(other.transform.position + Vector3.up * 0.4f, dustColor, 14, spawner.fxMaterial, 3f, 0.25f, 1f);
        // poleno pak tou želvou projede (aby ji netlačilo pořád dokola)
        foreach (Collider c in turtle.GetComponentsInChildren<Collider>())
            foreach (Collider m in myColliders) Physics.IgnoreCollision(c, m, true);
    }
}
