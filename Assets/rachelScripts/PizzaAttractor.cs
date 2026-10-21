using UnityEngine;
 
/// <summary>
/// Marks where the pizza should sit on the car.
/// Put this on an empty child of the Player, placed on the floor of the holder.
/// The PizzaSpawner drops the pizza above this point, and the pizza is "magnetically"
/// guided onto it ONLY while it's falling in for the first time.
/// </summary>
public class PizzaAttractor : MonoBehaviour
{
    [Header("Spawn")]
    [Tooltip("How far above this point the pizza appears.")]
    public float dropHeight = 3f;
 
    [Header("Magnet (first drop only)")]
    [Tooltip("How hard the pizza is pulled sideways toward this point while falling.")]
    public float pullStrength = 8f;
    [Tooltip("How fast the pizza turns to line up with the holder while falling.")]
    public float rotateSpeed = 10f;
    [Tooltip("Magnet turns off once the pizza is touching the car AND within this distance of the point.")]
    public float settleRadius = 0.3f;
    [Tooltip("Magnet turns off after this many seconds no matter what.")]
    public float maxMagnetTime = 2f;
 
    public Vector3 DropPoint => transform.position + Vector3.up * dropHeight;
 
    // Shows the target spot and drop point in the Scene view
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, 0.05f, 1f));
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawLine(transform.position, DropPoint);
        Gizmos.DrawWireSphere(DropPoint, 0.15f);
    }
}
