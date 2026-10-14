using UnityEngine;
 
/// <summary>
/// Pizza pickup spot. Attach to an object with a Collider set to "Is Trigger".
/// When the player drives into it (and has no pizza), a pizza box drops from above the player.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PizzaSpawner : MonoBehaviour
{
    [Tooltip("Optional. Leave empty and a simple box will be created for you.")]
    public GameObject pizzaPrefab;
 
    [Header("Drop")]
    public float dropHeight = 3f;                       // fallback if the car has no PizzaAttractor
    public Vector3 pizzaSize = new Vector3(1f, 0.2f, 1f); // only used without a prefab
    public float pizzaMass = 0.5f;
    public Color pizzaColor = new Color(0.82f, 0.6f, 0.35f); // cardboard
 
    void Reset()
    {
        // Make sure the collider is a trigger when you first add the script
        GetComponent<Collider>().isTrigger = true;
    }
 
    void OnTriggerEnter(Collider other)
    {
        // Find the PlayerController on whatever entered (works if a child collider hit us)
        PlayerController playerCtrl = other.GetComponentInParent<PlayerController>();
        if (playerCtrl == null) return;
 
        // Only one pizza at a time
        if (PizzaBox.Current != null) return;
 
        SpawnPizza(playerCtrl.transform);
    }
 
    void SpawnPizza(Transform player)
    {
        // Use the car's PizzaAttractor if it has one, otherwise drop above the car's center
        PizzaAttractor attractor = player.GetComponentInChildren<PizzaAttractor>();
        Vector3 pos = attractor != null
            ? attractor.DropPoint
            : player.position + Vector3.up * dropHeight;
        Transform aim = attractor != null ? attractor.transform : player;
        Quaternion rot = Quaternion.Euler(0f, aim.eulerAngles.y, 0f);
 
        GameObject pizza;
        if (pizzaPrefab != null)
        {
            pizza = Instantiate(pizzaPrefab, pos, rot);
        }
        else
        {
            pizza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pizza.name = "PizzaBox";
            pizza.transform.SetPositionAndRotation(pos, rot);
            pizza.transform.localScale = pizzaSize;
            SetColor(pizza.GetComponent<Renderer>(), pizzaColor);
        }
 
        // Physics setup
        Rigidbody rb = pizza.GetComponent<Rigidbody>();
        if (rb == null) rb = pizza.AddComponent<Rigidbody>();
        rb.mass = pizzaMass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // stops it clipping through the car
 
        PizzaBox box = pizza.GetComponent<PizzaBox>();
        if (box == null) box = pizza.AddComponent<PizzaBox>();
        box.player = player;
        box.attractor = attractor;
    }
 
    static void SetColor(Renderer r, Color c)
    {
        if (r == null) return;
        Material m = r.material;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); // URP
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);         // Built-in
    }
}
 
