using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    public GameManager gameManager;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Goal touched by: " + other.name);
        if (!gameManager.isPlaying) return;

        PizzaBox pizza = other.GetComponentInParent<PizzaBox>();
        if (pizza == null) return;

        Debug.Log("Successful Delivery!");
        gameManager.AddScore();
        pizza.Deliver();
    }
}