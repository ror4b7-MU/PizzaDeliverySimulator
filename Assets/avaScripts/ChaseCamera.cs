using UnityEngine;

/// <summary>
/// Chase camera. Attach to the Main Camera.
/// Drag the Player into "target", or leave it empty and tag the Player "Player".
/// </summary>
public class ChaseCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Position (behind the car)")]
    public float distance = 8f;           // how far behind the car
    public float height = 4f;             // how high above the car
    public float smoothTime = 0.12f;      // lower = snappier follow

    [Header("Look Ahead")]
    [Tooltip("Camera aims at a point this far in front of the car, so you see the road ahead.")]
    public float lookAheadDistance = 12f;
    public float lookHeight = 1f;         // height of the aim point
    public float rotationSmoothing = 6f;  // how quickly the camera turns with the car

    [Header("Speed Zoom (optional)")]
    public bool zoomWithSpeed = true;
    public float extraDistanceAtTopSpeed = 4f;
    public float extraHeightAtTopSpeed = 1.5f;
    public float extraLookAheadAtTopSpeed = 10f;
    public float speedForMaxZoom = 25f;

    private Vector3 velocity;
    private float currentYaw;
    private Rigidbody targetRb;

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target != null)
        {
            targetRb = target.GetComponent<Rigidbody>();
            currentYaw = target.eulerAngles.y;

            // Snap into place on the first frame
            transform.position = GetDesiredPosition(distance, height, currentYaw);
            transform.rotation = GetDesiredRotation(lookAheadDistance, currentYaw);
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // --- Speed-based adjustments ---
        float d = distance;
        float h = height;
        float look = lookAheadDistance;

        if (zoomWithSpeed && targetRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector3 flatVel = targetRb.linearVelocity;
#else
            Vector3 flatVel = targetRb.velocity;
#endif
            flatVel.y = 0f;
            float t = Mathf.Clamp01(flatVel.magnitude / speedForMaxZoom);
            d += extraDistanceAtTopSpeed * t;
            h += extraHeightAtTopSpeed * t;
            look += extraLookAheadAtTopSpeed * t;
        }

        // --- Smoothly follow the car's heading (yaw only, ignores pitch/roll) ---
        currentYaw = Mathf.LerpAngle(currentYaw, target.eulerAngles.y, rotationSmoothing * Time.deltaTime);

        // --- Position ---
        Vector3 desiredPos = GetDesiredPosition(d, h, currentYaw);
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);

        // --- Rotation: look at a point ahead of the car ---
        transform.rotation = GetDesiredRotation(look, currentYaw);
    }

    Vector3 GetDesiredPosition(float d, float h, float yaw)
    {
        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        return target.position + yawRot * new Vector3(0f, h, -d);
    }

    Quaternion GetDesiredRotation(float look, float yaw)
    {
        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 aimPoint = target.position + yawRot * new Vector3(0f, lookHeight, look);
        return Quaternion.LookRotation(aimPoint - transform.position, Vector3.up);
    }
}