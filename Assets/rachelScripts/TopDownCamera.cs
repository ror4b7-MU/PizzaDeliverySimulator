using UnityEngine;
 
/// <summary>
/// Top-down follow camera. Attach to the Main Camera.
/// Drag the Player into "target", or leave it empty and tag the Player "Player".
/// </summary>
public class TopDownCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
 
    [Header("Position")]
    public float height = 25f;            // how high above the player
    public float smoothTime = 0.15f;      // lower = snappier follow
 
    [Tooltip("ON = camera turns with the player (player always faces up the screen). OFF = map stays fixed, north-up.")]
    public bool rotateWithPlayer = false;
    public float rotationSmoothing = 5f;
 
    [Header("Speed Zoom (optional)")]
    [Tooltip("Pulls the camera higher as the player goes faster, so you can see further ahead.")]
    public bool zoomWithSpeed = true;
    public float extraHeightAtTopSpeed = 10f;
    public float speedForMaxZoom = 15f;
 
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
            // Snap into place on the first frame instead of flying in from wherever the camera started
            transform.position = target.position + Vector3.up * height;
        }
    }
 
    void LateUpdate()
    {
        if (target == null) return;
 
        // --- Height (with optional speed zoom) ---
        float h = height;
        if (zoomWithSpeed && targetRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector3 flatVel = targetRb.linearVelocity;
#else
            Vector3 flatVel = targetRb.velocity;
#endif
            flatVel.y = 0f;
            float t = Mathf.Clamp01(flatVel.magnitude / speedForMaxZoom);
            h += extraHeightAtTopSpeed * t;
        }
 
        // --- Smooth follow ---
        Vector3 desiredPos = target.position + Vector3.up * h;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
 
        // --- Rotation: always look straight down ---
        if (rotateWithPlayer)
            currentYaw = Mathf.LerpAngle(currentYaw, target.eulerAngles.y, rotationSmoothing * Time.deltaTime);
        else
            currentYaw = 0f;
 
        transform.rotation = Quaternion.Euler(90f, currentYaw, 0f);
    }
}
 
