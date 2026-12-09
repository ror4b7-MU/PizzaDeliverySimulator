using System;
using UnityEngine;

/// <summary>
/// Goes on the pizza box (added automatically by PizzaSpawner if you don't use a prefab).
/// - Turns along with the car while it's touching the car/holder, so it doesn't slide out on turns.
/// - Destroys itself if it touches anything that isn't the player (e.g. the road).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PizzaBox : MonoBehaviour
{
    // The pizza currently in play (null if none). Handy for other scripts.
    public static PizzaBox Current { get; private set; }

    // Events teammates can listen to (e.g. GameManager, UI)
    public static event Action<PizzaBox> OnPizzaSpawned;
    public static event Action OnPizzaDropped;    // fell off and was destroyed
    public static event Action OnPizzaDelivered;  // reached a delivery spot

    [Header("Destroy rules")]
    [Tooltip("If set, only objects with this tag count as 'the floor'. Leave empty = anything that isn't the player counts.")]
    public string groundTag = "";
    [Tooltip("Safety net: destroy if the pizza falls below this height (e.g. off the map).")]
    public float killHeight = -10f;

    [Header("Holder grip")]
    [Tooltip("1 = pizza turns exactly with the car while touching it. 0 = pure physics (slides easily).")]
    [Range(0f, 1f)] public float turnCarry = 1f;
    [Tooltip("Friction against the holder. Higher = less sliding when speeding up / braking.")]
    public float gripFriction = 1f;

    [Tooltip("Lock the pizza to the holder once the magnet drop finishes, so it can't fall out.")]
    public bool lockWhenSettled = true;

    private bool locked;

    [HideInInspector] public Transform player;
    [HideInInspector] public PizzaAttractor attractor; // set by the spawner

    private bool magnetActive;
    private float magnetTimer;
    private Rigidbody rb;
    private Rigidbody playerRb;
    private Quaternion lastPlayerRot;
    private bool touchingPlayer;
    private bool finished;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        Current = this;

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody>();
            if (playerRb != null) lastPlayerRot = playerRb.rotation;
        }

        magnetActive = attractor != null; // magnet only exists for the first drop

        AddGripMaterial();
        OnPizzaSpawned?.Invoke(this);
    }

    void Update()
    {
        if (transform.position.y < killHeight) Drop();
    }

    void FixedUpdate()
    {
        if (locked) return;
        if (playerRb == null) return;

        // How much did the car turn since last physics step?
        Quaternion delta = playerRb.rotation * Quaternion.Inverse(lastPlayerRot);
        lastPlayerRot = playerRb.rotation;

        bool touching = touchingPlayer;
        touchingPlayer = false; // refreshed every step by OnCollisionStay

        // While the magnet is on, it controls the pizza instead of the turn-carry
        if (magnetActive)
        {
            ApplyMagnet(touching);
            return;
        }

        bool carry = touching && turnCarry > 0f;
        if (!carry) return;

        // Spin the pizza around the car's center by the same amount the car turned
        delta = Quaternion.Slerp(Quaternion.identity, delta, turnCarry);
        Vector3 pivot = playerRb.position;
        rb.position = pivot + delta * (rb.position - pivot);
        rb.rotation = delta * rb.rotation;
        SetVelocity(delta * GetVelocity()); // keep its momentum pointing the right way
    }

    void OnCollisionEnter(Collision collision)
    {
        if (finished) return;

        if (IsPlayer(collision.transform))
        {
            touchingPlayer = true;
            return;
        }

        bool hitFloor = string.IsNullOrEmpty(groundTag) || collision.gameObject.CompareTag(groundTag);
        if (hitFloor) Drop();
    }

    void OnCollisionStay(Collision collision)
    {
        if (IsPlayer(collision.transform)) touchingPlayer = true;
    }

    bool IsPlayer(Transform t) => player != null && t.IsChildOf(player);

    /// <summary>Pizza fell off: destroy it and tell everyone.</summary>
    public void Drop()
    {
        if (finished) return;
        finished = true;
        OnPizzaDropped?.Invoke();
        Destroy(gameObject);
        Debug.Log("Pizza dropped");
    }

    /// <summary>Call this from the delivery spot when the pizza arrives.</summary>
    public void Deliver()
    {
        if (finished) return;
        finished = true;
        OnPizzaDelivered?.Invoke();
        Destroy(gameObject);
    }

    void Lock()
    {
        locked = true;
        rb.interpolation = RigidbodyInterpolation.None; // avoids jitter while parented
        rb.isKinematic = true;
        transform.SetParent(attractor.transform, true);
        SetIgnoreCar(true);
    }

    public void Release()
    {
        locked = false;
        transform.SetParent(null, true);
        rb.isKinematic = false;
        SetIgnoreCar(false);
    }

    void SetIgnoreCar(bool ignore)
    {
        Collider pizzaCol = GetComponent<Collider>();
        if (pizzaCol == null || player == null) return;

        foreach (Collider carCol in player.GetComponentsInChildren<Collider>())
        {
            if (carCol != pizzaCol)
                Physics.IgnoreCollision(pizzaCol, carCol, ignore);
        }
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    /// <summary>
    /// Pulls the falling pizza sideways onto the attractor point and lines it up.
    /// Gravity still handles the falling. Turns itself off for good once settled.
    /// </summary>
    void ApplyMagnet(bool touching)
    {
        if (attractor == null) { magnetActive = false; return; }

        float dt = Time.fixedDeltaTime;
        magnetTimer += dt;

        Vector3 toTarget = attractor.transform.position - rb.position;
        toTarget.y = 0f;

        // Match the car's movement + steer toward the spot (so it works while driving)
        Vector3 carVel = Vector3.zero;
        if (playerRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            carVel = playerRb.linearVelocity;
#else
            carVel = playerRb.velocity;
#endif
            carVel.y = 0f;
        }
        Vector3 desired = carVel + toTarget * attractor.pullStrength;
        Vector3 v = GetVelocity();
        v.x = desired.x;
        v.z = desired.z;
        SetVelocity(v);

        // Line up with the holder, no tumbling
        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, attractor.transform.rotation, attractor.rotateSpeed * dt));

        // Done: landed in place, or took too long
        bool settled = touching && toTarget.magnitude < attractor.settleRadius;
        if (settled || magnetTimer > attractor.maxMagnetTime)
        {
            magnetActive = false;
            if (lockWhenSettled && touching) Lock();
        }
    }

        // ---------- helpers ----------

        void AddGripMaterial()
        {
            Collider col = GetComponent<Collider>();
            if (col == null || col.sharedMaterial != null) return; // respect a material you set yourself

#if UNITY_6000_0_OR_NEWER
            var mat = new PhysicsMaterial("PizzaGrip");
            mat.frictionCombine = PhysicsMaterialCombine.Maximum;
#else
        var mat = new PhysicMaterial("PizzaGrip");
        mat.frictionCombine = PhysicMaterialCombine.Maximum;
#endif
            mat.staticFriction = gripFriction;
            mat.dynamicFriction = gripFriction;
            col.material = mat;
        }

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
 
