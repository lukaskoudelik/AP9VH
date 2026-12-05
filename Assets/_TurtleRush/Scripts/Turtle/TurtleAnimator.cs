using UnityEngine;

/// <summary>
/// Procedurální animace želvy podle TurtleController: chůze (diagonální krok, rychlost kroků podle rychlosti),
/// houpání těla, náklon do zatáčky a podle terénu, pohyb hlavy, mrkání, ocásek, skok (nohy od těla),
/// dopad (zmáčknutí) a schování hlavy a nohou do krunýře po nárazu.
/// Patří na kořen želvy (vedle TurtleController). Model s TurtleRig najde sám mezi potomky.
/// </summary>
[RequireComponent(typeof(TurtleController))]
public class TurtleAnimator : MonoBehaviour
{
    public TurtleRig rig;

    [Header("Chůze")]
    [Tooltip("Kroky za sekundu při pomalé chůzi.")]
    public float walkStepRate = 0.9f;
    [Tooltip("Kolik kroků za sekundu přibude na každý m/s rychlosti.")]
    public float stepRateGain = 0.07f;
    [Tooltip("Nejvyšší počet kroků za sekundu – rychleji už želva dělá delší kroky, ne rychlejší.")]
    public float maxStepRate = 2.1f;
    [Tooltip("Rozkmit nohou dopředu/dozadu při pomalé chůzi (°).")]
    public float strideAngle = 32f;
    [Tooltip("Rozkmit nohou při plné rychlosti (°) – delší kroky.")]
    public float strideAngleFast = 50f;
    [Tooltip("Zvednutí nohy při kroku (°).")]
    public float stepLift = 26f;
    [Tooltip("Rychlost (m/s), od které jde animace chůze naplno.")]
    public float fullWalkSpeed = 3f;

    [Header("Tělo")]
    public float bodyBob = 0.018f;
    [Tooltip("Kolébání do stran při kroku (°).")]
    public float bodySway = 1.5f;
    [Tooltip("Náklon do zatáčky (° na °/s otáčení).")]
    public float turnLean = 0.04f;
    public float maxLean = 10f;
    public float groundAlignSpeed = 5f;

    [Header("Hlava")]
    public float headTurnFactor = 0.18f;
    public float maxHeadTurn = 35f;

    TurtleController ctrl;
    Rigidbody rb;
    Quaternion[] legRest = new Quaternion[4];
    Quaternion bodyRest, neckRest, headRest, tailRest;
    Vector3 bodyRestPos, neckRestPos, bodyRestScale;
    Vector3[] eyeRestScale = new Vector3[2];
    Vector3[] legRestScale = new Vector3[4];

    float phase, lastYaw, yawRate, lastSpeed, accel;
    float lean, pitch, headYaw, airBlend, squash, squashVel, retract, blinkTimer, blink;
    bool wasGrounded = true;
    float fallSpeed;
    Quaternion align = Quaternion.identity;

    void Awake()
    {
        ctrl = GetComponent<TurtleController>();
        rb = GetComponent<Rigidbody>();
        if (rig == null) rig = GetComponentInChildren<TurtleRig>();
        if (rig == null) { Debug.LogWarning($"{name}: TurtleAnimator nenašel TurtleRig.", this); enabled = false; return; }

        for (int i = 0; i < 4; i++)
            if (rig.legs[i] != null) { legRest[i] = rig.legs[i].localRotation; legRestScale[i] = rig.legs[i].localScale; }
        if (rig.body) { bodyRest = rig.body.localRotation; bodyRestPos = rig.body.localPosition; bodyRestScale = rig.body.localScale; }
        if (rig.neck) { neckRest = rig.neck.localRotation; neckRestPos = rig.neck.localPosition; }
        if (rig.head) headRest = rig.head.localRotation;
        if (rig.tail) tailRest = rig.tail.localRotation;
        for (int i = 0; i < 2; i++) if (rig.eyes[i]) eyeRestScale[i] = rig.eyes[i].localScale;
        lastYaw = transform.eulerAngles.y;
        blinkTimer = Random.Range(2f, 5f);
    }

    void OnEnable() { if (ctrl != null) ctrl.OnBump += HandleBump; }
    void OnDisable() { if (ctrl != null) ctrl.OnBump -= HandleBump; }

    static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                                       float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

    void HandleBump(float strength) => retract = Mathf.Max(retract, Mathf.Clamp01(strength));

    [Header("Výkon")]
    [Tooltip("Dál než tato vzdálenost od kamery se želva animuje jen každý N-tý snímek.")]
    public float farDistance = 50f;
    public int farFrameSkip = 3;
    float accumulated;
    int frameOffset = -1;

    void LateUpdate()
    {
        if (frameOffset < 0) frameOffset = Random.Range(0, 1000);
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Camera cam = Camera.main;
        if (cam != null && farFrameSkip > 1 && (cam.transform.position - transform.position).sqrMagnitude > farDistance * farDistance)
        {
            accumulated += dt;
            if ((Time.frameCount + frameOffset) % farFrameSkip != 0) return;
            dt = accumulated;
        }
        accumulated = 0f;
        dt = Mathf.Min(dt, 0.1f);
        float speed = ctrl.CurrentSpeed, abs = Mathf.Abs(speed);
        bool grounded = ctrl.IsGrounded;

        // --- otáčení a zrychlení (vyhlazené) ---
        float yaw = transform.eulerAngles.y;
        yawRate = Mathf.Clamp(Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-5f * dt)), -720f, 720f);
        lastYaw = yaw;
        // rychlost se mění jen ve FixedUpdate – zrychlení počítáme z vyhlazené rychlosti, jinak by tělo cukalo
        float smoothSpeed = Mathf.Lerp(lastSpeed, abs, 1f - Mathf.Exp(-3f * dt));
        accel = Mathf.Clamp(Mathf.Lerp(accel, (smoothSpeed - lastSpeed) / dt, 1f - Mathf.Exp(-3f * dt)), -100f, 100f);
        lastSpeed = smoothSpeed;

        // --- fáze chůze ---
        float move = Mathf.Clamp01(abs / fullWalkSpeed);
        // i při otáčení na místě trochu "šlape"
        move = Mathf.Max(move, Mathf.Clamp01(Mathf.Abs(yawRate) / 90f) * 0.6f);
        float rate = Mathf.Min(walkStepRate + abs * stepRateGain, maxStepRate);
        float fast = Mathf.Clamp01((abs - fullWalkSpeed) / 12f);
        if (grounded) phase += rate * dt * (speed < -0.1f ? -1f : 1f);
        float p = phase * Mathf.PI * 2f;

        airBlend = Mathf.MoveTowards(airBlend, grounded ? 0f : 1f, dt * 5f);

        // --- dopad: zmáčknutí ---
        if (!grounded && rb != null) fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y);
        if (grounded && !wasGrounded)
        {
            squash = -Mathf.Clamp(fallSpeed / 10f, 0.05f, 0.3f);
            fallSpeed = 0f;
        }
        wasGrounded = grounded;
        // pružina zpět k nule – po malých krocích (velký časový krok by ji rozkmital do nekonečna)
        float left = Mathf.Min(dt, 0.25f);
        while (left > 0f)
        {
            float h = Mathf.Min(left, 0.008f);
            squashVel += (-squash * 180f - squashVel * 14f) * h;
            squash += squashVel * h;
            left -= h;
        }
        squash = Mathf.Clamp(squash, -0.35f, 0.35f);
        squashVel = Mathf.Clamp(squashVel, -12f, 12f);
        if (float.IsNaN(squash) || float.IsNaN(squashVel)) { squash = 0f; squashVel = 0f; }

        retract = Mathf.MoveTowards(retract, 0f, dt * 1.4f);
        float out1 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(retract * 1.6f)); // 0 = schovaná

        // --- nohy ---
        float[] offset = { 0f, 0.5f, 0.5f, 0f }; // diagonální krok: PL+ZP, PP+ZL
        for (int i = 0; i < 4; i++)
        {
            Transform leg = rig.legs[i];
            if (leg == null) continue;
            bool front = i < 2;
            float side = (i % 2 == 0) ? -1f : 1f;
            float lp = p + offset[i] * Mathf.PI * 2f;
            float swing = Mathf.Sin(lp) * Mathf.Lerp(strideAngle, strideAngleFast, fast) * (front ? 1f : 0.8f) * move;
            float lift = Mathf.Max(0f, Mathf.Cos(lp)) * stepLift * move;
            // ve vzduchu: nohy roztažené do stran a dozadu (jako plavání)
            float airSwing = (front ? -35f : 25f) + Mathf.Sin(Time.time * 4f + i) * 8f;
            float airSpread = 45f;
            float sx = Mathf.Lerp(swing, airSwing, airBlend);
            float sz = Mathf.Lerp(lift, airSpread, airBlend);
            leg.localRotation = legRest[i] * Quaternion.Euler(-sx, 0f, -side * sz);
            leg.localScale = legRestScale[i] * Mathf.Lerp(0.35f, 1f, out1);
        }

        // --- tělo ---
        if (rig.body)
        {
            float bob = Mathf.Sin(p * 2f) * bodyBob * move * (1f - airBlend);
            float sway = Mathf.Sin(p) * bodySway * move;
            lean = Mathf.Lerp(lean, Mathf.Clamp(-yawRate * turnLean * Mathf.Clamp01(abs / 4f), -maxLean, maxLean), 1f - Mathf.Exp(-4f * dt));
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-accel * 0.3f, -5f, 5f) + (grounded ? 0f : Mathf.Clamp(-(rb ? rb.linearVelocity.y : 0f) * 2f, -15f, 15f)), 1f - Mathf.Exp(-3f * dt));

            // natočení podle terénu (v lokálním prostoru želvy)
            Vector3 n = grounded ? transform.InverseTransformDirection(ctrl.GroundNormal) : Vector3.up;
            Quaternion target = Quaternion.FromToRotation(Vector3.up, n);
            align = Quaternion.Slerp(align, target, 1f - Mathf.Exp(-groundAlignSpeed * dt));

            float breathe = Mathf.Sin(Time.time * 2.2f) * 0.012f * (1f - move);
            rig.body.localPosition = bodyRestPos + Vector3.up * bob;
            rig.body.localRotation = align * bodyRest * Quaternion.Euler(pitch, 0f, lean + sway);
            float sq = squash;
            rig.body.localScale = new Vector3(bodyRestScale.x * (1f - sq * 0.6f), bodyRestScale.y * (1f + sq + breathe), bodyRestScale.z * (1f - sq * 0.6f));
            if (!Finite(rig.body.localScale) || !Finite(rig.body.localPosition))
            {
                rig.body.localScale = bodyRestScale; rig.body.localPosition = bodyRestPos; rig.body.localRotation = bodyRest;
                lean = pitch = 0f; align = Quaternion.identity;
            }
        }

        // --- krk a hlava ---
        float idleLook = (Mathf.PerlinNoise(Time.time * 0.25f, 3.1f) - 0.5f) * 60f * (1f - move);
        headYaw = Mathf.Lerp(headYaw, Mathf.Clamp(yawRate * headTurnFactor, -maxHeadTurn, maxHeadTurn) + idleLook, 1f - Mathf.Exp(-3f * dt));
        if (rig.neck)
        {
            float stretch = Mathf.Clamp01(abs / 15f) * 0.06f + (ctrl.IsBoosting ? 0.06f : 0f);
            rig.neck.localPosition = neckRestPos + new Vector3(0f, 0f, stretch - (1f - out1) * 0.32f);
            float nod = Mathf.Sin(p * 2f + 0.8f) * 2.5f * move;
            rig.neck.localRotation = neckRest * Quaternion.Euler(nod - airBlend * 10f, headYaw * 0.5f, 0f);
        }
        if (rig.head)
            rig.head.localRotation = headRest * Quaternion.Euler(-Mathf.Sin(p * 2f + 0.8f) * 1.5f * move, headYaw * 0.5f, 0f);

        // --- ocásek ---
        if (rig.tail)
            rig.tail.localRotation = tailRest * Quaternion.Euler(0f, Mathf.Sin(p) * 10f * move + Mathf.Sin(Time.time * 1.5f) * 4f, 0f);

        // --- mrkání ---
        blinkTimer -= dt;
        if (blinkTimer <= 0f) { blink = 1f; blinkTimer = Random.Range(2f, 5.5f); }
        blink = Mathf.MoveTowards(blink, 0f, dt * 7f);
        float lid = 1f - Mathf.Sin(blink * Mathf.PI) * 0.9f;
        if (retract > 0.3f) lid = 0.15f; // po nárazu přimhouří oči
        for (int i = 0; i < 2; i++)
            if (rig.eyes[i]) rig.eyes[i].localScale = new Vector3(eyeRestScale[i].x, eyeRestScale[i].y * lid, eyeRestScale[i].z);
    }
}
