using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
 
/// <summary>
/// Arcade-style player movement for the pizza delivery game.
/// Attach to the Player GameObject (needs a Rigidbody + Collider).
/// W/S or Up/Down = drive, A/D or Left/Right = steer, Space = brake.
/// Works for a "truck" (carSteering = true) or a "robot box" (carSteering = false).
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
 
    // Powerups (call ApplySpeedBoost from a powerup script)
    private float speedMultiplier = 1f;
    private float boostTimer = 0f;
 
    private Rigidbody rb;
    private float throttleInput;
    private float steerInput;
    private bool braking;
    private float currentSpeed; // signed: + forward, - reverse
 
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Keep the player upright so it doesn't tip over on bumps
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate; // smoother camera follow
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
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnAmount, 0f));
 
        // --- Apply velocity (keep gravity's Y so we still fall/land) ---
        Vector3 vel = transform.forward * currentSpeed;
        vel.y = GetVelocity().y;
        SetVelocity(vel);
    }
 
    void ReadInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        throttleInput = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                      - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        steerInput    = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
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
 
