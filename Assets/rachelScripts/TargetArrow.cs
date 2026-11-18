using UnityEngine;

public class TargetArrow : MonoBehaviour
{
    public GameManager gameManager;
    public Transform player;
    public Transform pizzaSpawner;
    public GameObject visual;

    public Vector3 offset = new Vector3(0f, 4f, 0f);
    public float turnSpeed = 8f;

    void LateUpdate()
    {
        if (gameManager == null || player == null || visual == null)
        {
            Debug.LogWarning("TargetArrow: assign Game Manager, Player and Visual in the Inspector.", this);
            enabled = false;
            return;
        }

        // Carrying a pizza -> next delivery zone. Otherwise -> the pizza spawner.
        Transform goal = null;
        if (PizzaBox.Current != null)
        {
            var zone = gameManager.CurrentTarget;
            if (zone != null) goal = zone.transform;
        }
        else
        {
            goal = pizzaSpawner;
        }

        bool show = gameManager.isPlaying && goal != null;
        visual.SetActive(show);
        if (!show) return;

        // Hover above the car
        transform.position = player.position + offset;

        // Point at the goal, ignoring height
        Vector3 dir = goal.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, look, turnSpeed * Time.deltaTime);
        }
    }
}
