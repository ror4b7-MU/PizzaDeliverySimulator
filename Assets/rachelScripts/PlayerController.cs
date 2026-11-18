using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Arcade-style player movement for the pizza delivery game.
/// Attach to the Player GameObject (needs a Rigidbody + Collider).
/// W/S or Up/Down = drive, A/D or Left/Right = steer, Space = brake.
/// Works for a "truck" (carSteering = true) or a "robot box" (carSteering = false).
///
/// Bump handling: the car follows the ground surface (drives UP and OVER bumps
/// instead of ramming into them), can never tilt or spin from collisions, and
/// has capped vertical speed so it doesn't launch the pizza.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float maxSpeed = 15f;          // top forward speed (units/sec)
    public float maxReverseSpeed = 6f;    // top reverse speed
    public float acceleration = 20f;      // how fast we reach top speed
    public float deceleration = 25f;      // how fast we slow down with no input
    public float brakeForce = 40f;        // how fast Space stops us
    public float turnSpeed = 120f;        // degrees per second

    public GameManager gameManager;

    [Header("Style")]
    [Tooltip("ON = truck (can only turn while moving). OFF = robot box (can spin in place).")]
    public bool carSteering = true;

    [Header("Bump Smoothing")]
    [Tooltip("Layers the car can drive on. Put the pizza and other loose props on a layer that is unchecked here.")]
    public LayerMask groundMask = ~0;
    [Tooltip("How far below the car's bottom still counts as 'on the ground'. Keeps the car glued down over crests.")]
    public float groundSnapDistance = 0.4f;
    [Tooltip("Surfaces steeper than this are treated as walls, not ramps.")]
    public float maxSlopeAngle = 50f;
    [Tooltip("How quickly the car adapts to a new surface angle. Lower = smoother/floatier, higher = snappier.")]
    public float normalSmoothing = 20f;
    [Tooltip("Max upward speed when driving up a bump. Lower = gentler (and less pizza flinging).")]
    public float maxClimbSpeed = 5f;
    [Tooltip("Small downward push while grounded so the car hugs the surface over crests.")]
    public float groundStickSpeed = 1.5f;
    [Tooltip("Limits how hard physics shoves the car out of overlaps (prevents pops when clipping a bump).")]
    public float maxDepenetrationSpeed = 2f;

    // Powerups (call ApplySpeedBoost from a powerup script)
    private float speedMultiplier = 1f;
    private float boostTimer = 0f;

    private Rigidbody rb;
    private Collider col;
    private float throttleInput;
    private float steerInput;
    private bool braking;
    private float currentSpeed; // signed: + forward, - reverse

    private Vector3 smoothedNormal = Vector3.up;
    private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        if (col == null) col = GetComponentInChildren<Collider>();

        // We drive rotation ourselves (yaw only), so physics is never allowed to rotate us.
        // This stops bumps from spinning or tipping the car.
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate; // smoother camera follow

        // Stops the car tunneling into the ground/bumps at speed...
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // ...and if it does overlap something, it gets eased out instead of popped out.
        rb.maxDepenetrationVelocity = maxDepenetrationSpeed;
    }

    void Update()
    {
        ReadInput();

        if (gameManager != null && !gameManager.isPlaying)
        {
            throttleInput = 0f;
            steerInput = 0f;
            braking = true;
        }

        // Count down any active speed boost
        if (boostTimer > 0f)
        {
            boostTimer -= Time.deltaTime;
            if (boostTimer <= 0f) speedMultiplier = 1f;
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float top = maxSpeed * speedMultiplier;
        float topReverse = maxReverseSpeed * speedMultiplier;

        // --- Speed ---
        if (braking)
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, brakeForce * dt);
        }
        else if (Mathf.Abs(throttleInput) > 0.01f)
        {
            float target = throttleInput > 0 ? throttleInput * top : throttleInput * topReverse;
            currentSpeed = Mathf.MoveTowards(currentSpeed, target, acceleration * dt);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * dt);
        }

        // --- Turning ---
        float turnAmount = steerInput * turnSpeed * dt;
        if (carSteering)
        {
            // Truck: steering scales with speed, and flips when reversing (like a real car)
            float speedFactor = Mathf.Clamp01(Mathf.Abs(currentSpeed) / 3f);
            turnAmount *= speedFactor * Mathf.Sign(currentSpeed == 0 ? 1 : currentSpeed);
        }

        // Yaw only: the car can never end up tilted, no matter what it hits.
        Quaternion newRot = Quaternion.Euler(0f, rb.rotation.eulerAngles.y + turnAmount, 0f);
        rb.MoveRotation(newRot);

        // --- Find the ground and smooth its angle ---
        bool grounded = ProbeGround(out RaycastHit hit);
        if (grounded)
        {
            float t = 1f - Mathf.Exp(-normalSmoothing * dt);
            smoothedNormal = Vector3.Slerp(smoothedNormal, hit.normal, t).normalized;
        }
        else
        {
            smoothedNormal = Vector3.up;
        }

        // --- Apply velocity ---
        Vector3 forward = newRot * Vector3.forward;
        Vector3 vel;
        if (grounded)
        {
            // Drive ALONG the surface so bumps are climbed instead of rammed.
            Vector3 along = Vector3.ProjectOnPlane(forward, smoothedNormal).normalized;
            vel = along * currentSpeed;
            // Cap how fast we can shoot upward, and press down slightly so we
            // follow the surface over the top instead of launching off it.
            vel.y = Mathf.Min(vel.y, maxClimbSpeed) - groundStickSpeed;
        }
        else
        {
            // In the air: keep gravity's Y so we still fall/land
            vel = forward * currentSpeed;
            vel.y = GetVelocity().y;
        }
        SetVelocity(vel);
    }

    /// <summary>
    /// Casts a small sphere down from just ahead of the car's center (or behind it
    /// when reversing) so we see a bump before we hit it.
    /// </summary>
    bool ProbeGround(out RaycastHit best)
    {
        best = default;
        if (col == null) return false;

        Bounds b = col.bounds;
        float radius = Mathf.Min(b.extents.x, Mathf.Min(b.extents.y, b.extents.z)) * 0.5f;
        float reach = Mathf.Max(b.extents.x, b.extents.z);
        float lead = currentSpeed < -0.1f ? -1f : 1f;

        Vector3 origin = b.center + transform.forward * (lead * reach * 0.5f);
        float distance = (b.extents.y - radius) + groundSnapDistance;

        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, hitBuffer,
                                               distance, groundMask, QueryTriggerInteraction.Ignore);

        bool found = false;
        float bestDist = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.collider.transform.IsChildOf(transform)) continue;             // our own colliders
            if (h.rigidbody != null && !h.rigidbody.isKinematic) continue;       // pizza, loose props
            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h;
                found = true;
            }
        }

        // Too steep = it's a wall, let normal physics handle it
        return found && Vector3.Angle(best.normal, Vector3.up) <= maxSlopeAngle;
    }

    void ReadInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        throttleInput = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                      - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        steerInput = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                      - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        braking = kb.spaceKey.isPressed;
#else
        throttleInput = Input.GetAxisRaw("Vertical");
        steerInput    = Input.GetAxisRaw("Horizontal");
        braking       = Input.GetKey(KeyCode.Space);
#endif
    }

    // ---------- Public helpers for teammates ----------

    /// <summary>Call from a powerup: e.g. player.ApplySpeedBoost(1.5f, 5f)</summary>
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        speedMultiplier = multiplier;
        boostTimer = duration;
    }

    /// <summary>Instantly adds forward speed (e.g. a boost pad). Capped at the current boosted top speed.</summary>
    public void AddInstantSpeed(float amount)
    {
        float top = maxSpeed * speedMultiplier;
        currentSpeed = Mathf.Min(Mathf.Max(currentSpeed, 0f) + amount, top);
    }

    /// <summary>Current speed, handy for UI or for checking if the player is stopped.</summary>
    public float CurrentSpeed => currentSpeed;

    // Unity 6 renamed velocity -> linearVelocity; this keeps it working on both
    Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    void SetVelocity(Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}