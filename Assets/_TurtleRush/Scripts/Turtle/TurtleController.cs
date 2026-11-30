using UnityEngine;

/// <summary>
/// Arkádový pohyb želvy: plyn, brzda, zatáčení, skok, boost a reakce na povrch.
/// Skript nečte klávesnici sám – vstup mu posílá PlayerTurtleInput (hráč)
/// nebo AITurtleDriver (počítač). Díky tomu hráč i AI používají stejnou fyziku.
/// Psáno pro Unity 6 (Rigidbody.linearVelocity). V Unity 2022 nahraďte linearVelocity za velocity.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TurtleController : MonoBehaviour
{
    public TurtleStats stats;

    [Header("Detekce země")]
    public LayerMask groundLayers = ~0;
    [Tooltip("Jak daleko pod želvou ještě počítáme, že stojí na zemi.")]
    public float groundCheckDistance = 0.25f;

    [Header("Ve vzduchu")]
    [Tooltip("Násobek gravitace při pádu – skoky pak nepůsobí 'plovoucím' dojmem.")]
    public float extraGravity = 1.5f;
    [Tooltip("Kolik kontroly nad rychlostí má želva ve vzduchu (0–1).")]
    [Range(0f, 1f)] public float airControl = 0.3f;

    [HideInInspector] public bool controlsEnabled = true;

    public float CurrentSpeed => currentSpeed;
    public float ActualSpeed => rb != null ? rb.linearVelocity.magnitude : 0f;
    public bool IsGrounded => isGrounded;
    public bool IsBoosting => boostTimer > 0f;
    public Vector3 GroundNormal => groundNormal;

    Rigidbody rb;
    Collider col;
    readonly RaycastHit[] hits = new RaycastHit[8];

    float throttleInput, steerInput;
    bool jumpRequested;
    float pendingLaunch;

    float currentSpeed;
    bool isGrounded;
    Vector3 groundNormal = Vector3.up;
    float groundIgnoreTimer;
    float surfaceMultiplier = 1f;
    float boostMultiplier = 1f;
    float boostTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        // Želva se nesmí převrátit – necháváme jen otáčení kolem osy Y.
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (stats == null) Debug.LogError($"{name}: chybí TurtleStats asset!", this);
        if (col == null) Debug.LogError($"{name}: TurtleController potřebuje Collider na stejném objektu.", this);
    }

    /// <summary>Vstup od hráče nebo AI. throttle -1..1, steer -1..1.</summary>
    public void SetInput(float throttle, float steer, bool jump)
    {
        throttleInput = Mathf.Clamp(throttle, -1f, 1f);
        steerInput = Mathf.Clamp(steer, -1f, 1f);
        if (jump) jumpRequested = true;
    }

    void FixedUpdate()
    {
        if (stats == null || col == null) return;
        float dt = Time.fixedDeltaTime;

        CheckGround(dt);

        if (boostTimer > 0f)
        {
            boostTimer -= dt;
            if (boostTimer <= 0f) boostMultiplier = 1f;
        }

        float throttle = controlsEnabled ? throttleInput : 0f;
        float steer = controlsEnabled ? steerInput : 0f;

        // --- Rychlost vpřed/vzad ---
        float maxSpeed = stats.maxSpeed * surfaceMultiplier * boostMultiplier;
        float targetSpeed = throttle >= 0f ? throttle * maxSpeed : throttle * stats.reverseSpeed;

        float rate;
        if (Mathf.Abs(throttle) < 0.01f) rate = stats.deceleration;
        else if (Mathf.Abs(currentSpeed) > 0.5f && Mathf.Sign(throttle) != Mathf.Sign(currentSpeed)) rate = stats.brakeForce;
        else rate = stats.acceleration;
        if (!isGrounded) rate *= airControl;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * dt);

        // --- Zatáčení (čím pomaleji, tím méně; vzad obráceně jako u auta) ---
        float speedFactor = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, stats.maxSpeed * 0.3f));
        float turn = steer * stats.handling * speedFactor * Mathf.Sign(currentSpeed) * dt;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turn, 0f));

        // --- Výsledná rychlost ---
        Vector3 forward = transform.forward;
        if (isGrounded) forward = Vector3.ProjectOnPlane(forward, groundNormal).normalized; // jízda po svahu

        Vector3 planar = forward * currentSpeed;
        Vector3 velocity = rb.linearVelocity;
        velocity = isGrounded ? planar : new Vector3(planar.x, velocity.y, planar.z);

        // --- Skok ---
        if (jumpRequested && isGrounded && controlsEnabled)
        {
            velocity.y = stats.jumpForce;
            LeaveGround();
        }
        jumpRequested = false;

        // --- Vystřelení z JumpPadu ---
        if (pendingLaunch > 0f)
        {
            velocity.y = pendingLaunch;
            pendingLaunch = 0f;
            LeaveGround();
        }

        rb.linearVelocity = velocity;

        if (!isGrounded && rb.linearVelocity.y < 0f)
            rb.AddForce(Physics.gravity * extraGravity, ForceMode.Acceleration);
    }

    void LeaveGround()
    {
        isGrounded = false;
        groundIgnoreTimer = 0.2f; // chvíli ignorujeme zemi, aby skok hned nezrušila
    }

    void CheckGround(float dt)
    {
        if (groundIgnoreTimer > 0f)
        {
            groundIgnoreTimer -= dt;
            isGrounded = false;
            groundNormal = Vector3.up;
            return;
        }

        Bounds b = col.bounds;
        float radius = Mathf.Min(b.extents.x, b.extents.z) * 0.5f;
        float distance = b.extents.y - radius + groundCheckDistance;

        int count = Physics.SphereCastNonAlloc(b.center, radius, Vector3.down, hits, distance,
                                               groundLayers, QueryTriggerInteraction.Ignore);
        bool found = false;
        RaycastHit best = default;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.attachedRigidbody == rb) continue; // vlastní collider
            if (!found || hits[i].distance < best.distance) { best = hits[i]; found = true; }
        }

        isGrounded = found;
        groundNormal = found ? best.normal : Vector3.up;
        if (found)
        {
            Surface surface = best.collider.GetComponentInParent<Surface>();
            surfaceMultiplier = surface != null ? surface.speedMultiplier : 1f;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (stats == null || collision.contactCount == 0) return;
        Vector3 normal = collision.GetContact(0).normal;
        if (normal.y > 0.5f) return; // náraz do země, ne do zdi

        // Čelní náraz (do zdi, překážky, jiné želvy) = odraz. Stabilita určuje, jak moc.
        float headOn = Vector3.Dot(transform.forward * Mathf.Sign(currentSpeed), -normal);
        if (headOn > 0.5f && Mathf.Abs(currentSpeed) > 3f)
        {
            float bounce = Mathf.Lerp(0.4f, 0.1f, stats.stability);
            currentSpeed = -currentSpeed * bounce;
        }
    }

    /// <summary>Krátkodobé zrychlení (BoostPad, později třeba power-up).</summary>
    public void ApplyBoost(float multiplier, float duration)
    {
        if (stats == null) return;
        boostMultiplier = multiplier;
        boostTimer = duration;
        currentSpeed = Mathf.Max(currentSpeed, stats.maxSpeed * multiplier);
    }

    /// <summary>Vystřelí želvu nahoru (JumpPad).</summary>
    public void Launch(float upVelocity) => pendingLaunch = upVelocity;

    /// <summary>Přesun na pozici (respawn po pádu z trati, uvíznutí AI...).</summary>
    public void Respawn(Vector3 position, Quaternion rotation)
    {
        currentSpeed = 0f;
        boostTimer = 0f;
        boostMultiplier = 1f;
        pendingLaunch = 0f;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = position;
        rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
    }
}
