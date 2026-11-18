using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    public GameManager gameManager;

    void OnTriggerEnter(Collider other)
    {
        if (!gameManager.isPlaying) return;

        PizzaBox pizza = other.GetComponentInParent<PizzaBox>();
        if (pizza == null) return;

        if (gameManager.TryDeliver(this))
        {
            Debug.Log("Successful Delivery!");
            pizza.Deliver();
        }
    }
}