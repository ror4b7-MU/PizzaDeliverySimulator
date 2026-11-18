using UnityEngine;

public class TargetArrow : MonoBehaviour
{
    public GameManager gameManager;
    public Transform player;
    public GameObject visual;

    public Vector3 offset = new Vector3(0f, 4f, 0f);
    public float turnSpeed = 8f;

    void LateUpdate()
    {
        var target = gameManager.CurrentTarget;
        bool show = gameManager.isPlaying && target != null;

        visual.SetActive(show);
        if (!show) return;

        // Hover above the car
        transform.position = player.position + offset;

        // Point toward the next delivery zone, ignoring height
        Vector3 dir = target.transform.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion goal = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, goal, turnSpeed * Time.deltaTime);
        }
    }
}