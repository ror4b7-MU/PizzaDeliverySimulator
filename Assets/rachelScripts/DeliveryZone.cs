using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    public GameManager gameManager;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("DeliveryObject"))
        {
            Debug.Log("Successful Delivery!");

            gameManager.AddScore();

            DeliveryObject delivery =
                 other.GetComponent<DeliveryObject>();

            if (delivery != null)
            {
                delivery.ResetDelivery();
            }
        }
    }
}