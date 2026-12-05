using UnityEngine;

/// <summary>
/// Arkádový pohyb želvy: plyn, brzda, zatáčení, skok, boost a reakce na povrch.
/// Skript nečte klávesnici sám – vstup mu posílá PlayerTurtleInput (hráč)
/// nebo AITurtleDriver (počítač). Díky tomu hráč i AI používají stejnou fyziku.
/// Nárazy: čelní náraz = krátký odraz zpět, šikmý = sklouznutí podél překážky se ztrátou rychlosti.
/// Želva se fyzikou nikdy neroztočí – otáčí ji jen řízení.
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

    [Header("Zatáčení")]
    [Tooltip("Jak rychle se natáčí řízení (za sekundu). Menší = plynulejší, pomalejší náběh zatáčky.")]
    public float steerResponse = 2.2f;
    [Tooltip("Jak rychle se řízení vrací rovně po puštění klávesy.")]
    public float steerReturn = 5f;
    [Tooltip("Zatáčivost při plné rychlosti (násobek). Menší = širší oblouky v rychlosti.")]
    [Range(0.2f, 1f)] public float highSpeedTurnFactor = 0.55f;
    [Tooltip("Jak rychle se směr pohybu srovná se směrem želvy. Menší = víc 'klouže' do zatáčky.")]
    public float grip = 6f;

    [Header("Nárazy")]
    [Tooltip("Od jak přímého nárazu (0–1) se želva odrazí zpět. 1 = jen úplně kolmý náraz.")]
    [Range(0f, 1f)] public float headOnThreshold = 0.7f;
    [Tooltip("Kolik rychlosti se ztratí při šikmém nárazu / odření o překážku (0–1).")]
    [Range(0f, 1f)] public float scrapeSpeedLoss = 0.5f;
    [Tooltip("Minimální rychlost (m/s), při které se želva od překážky odrazí.")]
    public float minBounceSpeed = 3f;

    [HideInInspector] public bool controlsEnabled = true;
    [Tooltip("Násobek max. rychlosti (používá AI pro obtížnost a dotahování).")]
    [HideInInspector] public float speedScale = 1f;

    /// <summary>Čelní náraz do překážky (síla 0–1). Používá ho TurtleAnimator – schová hlavu do krunýře.</summary>
    public event System.Action<float> OnBump;

    public float CurrentSpeed => currentSpeed;
    public float ActualSpeed => rb != null ? rb.linearVelocity.magnitude : 0f;
    public bool IsGrounded => isGrounded;
    public bool IsBoosting => boostTimer > 0f;
    public bool IsSlowed => slowTimer > 0f;
    /// <summary>Kolik zbývá ze zrychlení (1 = právě sebráno, 0 = konec).</summary>
    public float BoostRemaining01 => boostTimer > 0f ? Mathf.Clamp01(boostTimer / Mathf.Max(0.01f, boostDuration)) : 0f;
    /// <summary>Kolik zbývá ze zpomalení.</summary>
    public float SlowRemaining01 => slowTimer > 0f ? Mathf.Clamp01(slowTimer / Mathf.Max(0.01f, slowDuration)) : 0f;
    public Vector3 GroundNormal => groundNormal;

    Rigidbody rb;
    Collider col;
    readonly RaycastHit[] hits = new RaycastHit[8];

    float throttleInput, steerInput;
    bool jumpRequested;
    float pendingLaunch;

    float currentSpeed;
    float yaw;
    float steerSmoothed;
    Vector3 moveDir;
    bool isGrounded;
    Vector3 groundNormal = Vector3.up;
    float groundIgnoreTimer;
    float surfaceMultiplier = 1f;
    float boostMultiplier = 1f;
    float boostTimer;
    float slowMultiplier = 1f;
    float slowTimer;
    float boostDuration = 1f, slowDuration = 1f;

    // kontakt s překážkami (sbírá se v OnCollisionStay, použije se v dalším FixedUpdate)
    Vector3 wallNormalSum;
    bool touchingWall;
    float bounceCooldown;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        // Náklon zakázaný; otáčení kolem Y řídí jen skript přes úhlovou rychlost
        // (fyzika ho tak správně vyhlazuje – žádné cukání obrazu při zatáčení).
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.maxAngularVelocity = 20f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        yaw = transform.eulerAngles.y;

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
        if (bounceCooldown > 0f) bounceCooldown -= dt;
        if (jumpCooldown > 0f && isGrounded) jumpCooldown -= dt;

        CheckGround(dt);

        if (boostTimer > 0f)
        {
            boostTimer -= dt;
            if (boostTimer <= 0f) boostMultiplier = 1f;
        }

        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            if (slowTimer <= 0f) slowMultiplier = 1f;
        }

        float throttle = controlsEnabled ? throttleInput : 0f;
        float steer = controlsEnabled ? steerInput : 0f;

        // --- Rychlost vpřed/vzad ---
        float maxSpeed = stats.maxSpeed * surfaceMultiplier * boostMultiplier * slowMultiplier * speedScale;
        float targetSpeed = throttle >= 0f ? throttle * maxSpeed : throttle * stats.reverseSpeed;

        float rate;
        if (Mathf.Abs(throttle) < 0.01f) rate = stats.deceleration;
        else if (Mathf.Abs(currentSpeed) > 0.5f && Mathf.Sign(throttle) != Mathf.Sign(currentSpeed)) rate = stats.brakeForce;
        else if (currentSpeed > maxSpeed) rate = stats.deceleration; // vjezd do trávy: plynulé zpomalení
        else rate = stats.acceleration;
        if (!isGrounded) rate *= airControl;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * dt);

        // --- Zatáčení: plynulý náběh i návrat řízení, v rychlosti širší oblouky ---
        bool sameWay = Mathf.Abs(steer) > 0.01f && (Mathf.Abs(steerSmoothed) < 0.01f || Mathf.Sign(steer) == Mathf.Sign(steerSmoothed));
        steerSmoothed = Mathf.MoveTowards(steerSmoothed, steer, (sameWay ? steerResponse : steerReturn) * dt);

        float speed01 = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, stats.maxSpeed));
        float speedFactor = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, stats.maxSpeed * 0.3f)); // na místě se skoro neotáčí
        float turnRate = stats.handling * speedFactor * Mathf.Lerp(1f, highSpeedTurnFactor, speed01);
        float yawStep = steerSmoothed * turnRate * Mathf.Sign(currentSpeed) * dt;  // vzad obráceně jako u auta
        yaw = rb.rotation.eulerAngles.y + yawStep;
        // otočení provede fyzika v tomto kroku (a s interpolací plynule vykreslí);
        // zároveň to přepíše jakékoli roztočení od nárazu
        rb.angularVelocity = new Vector3(0f, yawStep * Mathf.Deg2Rad / dt, 0f);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

        // --- Směr pohybu plynule sleduje natočení želvy (oblouk místo skoku do strany) ---
        Vector3 facing = rot * Vector3.forward;
        if (moveDir.sqrMagnitude < 0.5f) moveDir = facing;
        moveDir = Vector3.Slerp(moveDir, facing, 1f - Mathf.Exp(-grip * dt)).normalized;

        // --- Výsledná rychlost ---
        Vector3 forward = moveDir;
        if (isGrounded) forward = Vector3.ProjectOnPlane(forward, groundNormal).normalized; // jízda po svahu
        Vector3 planar = forward * currentSpeed;

        // --- Překážka: netlačit do ní, ale sklouznout podél ---
        if (touchingWall)
        {
            Vector3 n = wallNormalSum; n.y = 0f;
            if (n.sqrMagnitude > 0.0001f)
            {
                n.Normalize();
                float into = Vector3.Dot(planar, n);
                if (into < 0f)
                {
                    planar -= n * into;
                    float along = new Vector3(planar.x, 0f, planar.z).magnitude;
                    currentSpeed = Mathf.Sign(currentSpeed) * Mathf.Min(Mathf.Abs(currentSpeed), along);
                }
            }
        }
        touchingWall = false;
        wallNormalSum = Vector3.zero;

        Vector3 velocity = rb.linearVelocity;
        velocity = isGrounded ? planar : new Vector3(planar.x, velocity.y, planar.z);

        // --- Skok ---
        if (jumpRequested && isGrounded && controlsEnabled && jumpCooldown <= 0f)
        {
            velocity.y = stats.jumpForce;
            inJump = true;
            LeaveGround();
        }
        jumpRequested = false;

        // ve vzduchu po skoku: malá želva letí dopředu pomaleji (krátký poskok), rychlost si ale pamatuje
        if (inJump && !isGrounded && stats.jumpForwardFactor < 0.999f)
        {
            velocity.x *= stats.jumpForwardFactor;
            velocity.z *= stats.jumpForwardFactor;
        }

        // --- Vystřelení z JumpPadu ---
        if (pendingLaunch > 0f)
        {
            velocity.y = pendingLaunch;
            pendingLaunch = 0f;
            LeaveGround();
        }

        if (float.IsNaN(velocity.x) || float.IsNaN(velocity.y) || float.IsNaN(velocity.z)) { velocity = Vector3.zero; currentSpeed = 0f; }
        rb.linearVelocity = velocity;

        if (!isGrounded && rb.linearVelocity.y < 0f)
            rb.AddForce(Physics.gravity * extraGravity, ForceMode.Acceleration);
    }

    [Header("Skok")]
    [Tooltip("Ztráta rychlosti po dopadu ze skoku (0–1) – aby se nevyplatilo pořád skákat.")]
    [Range(0f, 0.3f)] public float landingSpeedLoss = 0.06f;
    [Tooltip("Pauza mezi skoky po dopadu (s).")]
    public float jumpCooldownTime = 0.3f;
    bool inJump;
    float jumpCooldown;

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
            if (hits[i].normal.y < 0.5f) continue;                   // stěna, ne zem
            if (!found || hits[i].distance < best.distance) { best = hits[i]; found = true; }
        }

        if (found && !isGrounded && inJump)
        {
            // dopad ze skoku
            inJump = false;
            currentSpeed *= 1f - landingSpeedLoss;
            jumpCooldown = jumpCooldownTime;
        }
        isGrounded = found;
        groundNormal = found ? best.normal : Vector3.up;
        if (found)
        {
            Surface surface = best.collider.GetComponentInParent<Surface>();
            surfaceMultiplier = surface != null ? surface.speedMultiplier : 1f;
        }
    }

    // Vrací průměrnou normálu "stěnových" kontaktů (strmých), nebo nulu, když jde jen o zem.
    static Vector3 WallNormal(Collision c)
    {
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < c.contactCount; i++)
        {
            Vector3 n = c.GetContact(i).normal;
            if (n.y < 0.5f) sum += n; // strmý kontakt = překážka
        }
        return sum;
    }

    bool TrySmash(Collision collision)
    {
        if (stats == null || !stats.smashLogs) return false;
        var smashable = collision.collider.GetComponentInParent<ISmashable>();
        if (smashable == null) return false;
        smashable.Smash(this);
        return true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (TrySmash(collision)) return;
        if (stats == null) return;
        Vector3 n = WallNormal(collision);
        n.y = 0f;
        if (n.sqrMagnitude < 0.0001f) return;
        n.Normalize();

        Vector3 moveDir = transform.forward * Mathf.Sign(currentSpeed);
        float headOn = Vector3.Dot(moveDir, -n); // 1 = kolmo do překážky

        if (headOn > headOnThreshold && Mathf.Abs(currentSpeed) > minBounceSpeed && bounceCooldown <= 0f)
        {
            // Čelní náraz: krátký odraz zpět. Stabilní želva se odrazí méně.
            float bounce = Mathf.Lerp(0.35f, 0.1f, stats.stability);
            currentSpeed = -currentSpeed * bounce;
            bounceCooldown = 0.3f;
            OnBump?.Invoke(Mathf.Clamp01(Mathf.Abs(currentSpeed / Mathf.Max(0.1f, bounce)) / stats.maxSpeed + 0.3f));
        }
        else if (headOn > 0f)
        {
            // Šikmý náraz: ztráta rychlosti podle úhlu, pak sklouznutí podél.
            currentSpeed *= 1f - headOn * scrapeSpeedLoss;
        }
    }

    void OnCollisionStay(Collision collision)
    {
        if (stats != null && stats.smashLogs && collision.collider.GetComponentInParent<ISmashable>() != null) return;
        Vector3 n = WallNormal(collision);
        if (n.sqrMagnitude < 0.0001f) return;
        wallNormalSum += n;
        touchingWall = true;
    }

    /// <summary>Krátkodobé zrychlení (BoostPad, později třeba power-up).</summary>
    public void ApplyBoost(float multiplier, float duration)
    {
        if (stats == null) return;
        duration *= stats.boostDurationMultiplier;
        boostMultiplier = multiplier;
        boostTimer = duration;
        boostDuration = duration;
        currentSpeed = Mathf.Max(currentSpeed, stats.maxSpeed * multiplier);
    }

    /// <summary>Zpomalení (bahno apod.). multiplier = násobek max. rychlosti, speedLoss = okamžitá ztráta rychlosti 0–1.</summary>
    public void ApplySlow(float multiplier, float duration, float speedLoss = 0f)
    {
        float k = stats != null ? stats.slowDurationMultiplier : 1f;
        if (k <= 0.001f) return;          // plně vylepšené efekty: bahno nepůsobí
        duration *= k;
        speedLoss *= Mathf.Min(1f, k);
        slowMultiplier = multiplier;
        slowTimer = Mathf.Max(slowTimer, duration);
        slowDuration = Mathf.Max(duration, 0.01f);
        if (speedLoss > 0f) currentSpeed *= 1f - speedLoss;
    }

    /// <summary>Okamžitá ztráta části rychlosti (0–1), např. při rozbití polena.</summary>
    public void LoseSpeed(float fraction) => currentSpeed *= 1f - Mathf.Clamp01(fraction);

    /// <summary>Odhození dozadu (náraz do kutálejícího se polena apod.).</summary>
    public void Knockback(float backSpeed, float hop)
    {
        currentSpeed = -Mathf.Abs(backSpeed);
        if (hop > 0f) pendingLaunch = hop;
        bounceCooldown = 0.5f;
        OnBump?.Invoke(1f);
    }

    /// <summary>Vystřelí želvu nahoru (JumpPad).</summary>
    public void Launch(float upVelocity) => pendingLaunch = upVelocity;

    /// <summary>Přesun na pozici (respawn po pádu z trati, uvíznutí AI...).</summary>
    public void Respawn(Vector3 position, Quaternion rotation)
    {
        currentSpeed = 0f;
        boostTimer = 0f;
        boostMultiplier = 1f;
        slowTimer = 0f;
        slowMultiplier = 1f;
        inJump = false;
        jumpCooldown = 0f;
        pendingLaunch = 0f;
        touchingWall = false;
        wallNormalSum = Vector3.zero;
        yaw = rotation.eulerAngles.y;
        steerSmoothed = 0f;
        moveDir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = position;
        rb.rotation = Quaternion.Euler(0f, yaw, 0f);
        transform.SetPositionAndRotation(position, rb.rotation);
    }
}

/// <summary>Překážka, kterou silná želva prorazí (poleno, v dalších tratích i jiné).</summary>
public interface ISmashable
{
    void Smash(TurtleController turtle);
}
