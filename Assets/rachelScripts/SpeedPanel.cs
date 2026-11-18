using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Speed boost panel for PlayerController.
/// Put this on a GameObject with a trigger collider. When the player drives over it,
/// their top speed is raised for a few seconds and they get an instant kick of speed.
///
/// PlayerController sets the Rigidbody velocity directly every physics step, so this
/// pad talks to PlayerController instead of adding physics forces (which would be overwritten).
/// </summary>
[RequireComponent(typeof(Collider))]
public class SpeedBoostPad : MonoBehaviour
{
    [Header("Boost")]
    [Tooltip("Top speed multiplier while boosted (1.5 = 50% faster).")]
    [SerializeField] private float speedMultiplier = 1.6f;

    [Tooltip("How long the raised top speed lasts, in seconds.")]
    [SerializeField] private float duration = 2f;

    [Tooltip("Speed added instantly on contact (units/sec). Capped at the boosted top speed.")]
    [SerializeField] private float instantKick = 10f;

    [Header("Cooldown")]
    [Tooltip("Seconds before the same player can be boosted by this pad again.")]
    [SerializeField] private float cooldown = 0.5f;

    private readonly Dictionary<PlayerController, float> lastBoostTime = new Dictionary<PlayerController, float>();

    private void Reset()
    {
        // Runs when the script is first added: make the collider a trigger.
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // The collider that touched us might be a child (body, wheels), so search upward.
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // Several child colliders can enter on the same frame; only boost once.
        if (lastBoostTime.TryGetValue(player, out float last) && Time.time - last < cooldown) return;
        lastBoostTime[player] = Time.time;

        // Raise the cap first so the instant kick isn't clipped by the normal top speed.
        player.ApplySpeedBoost(speedMultiplier, duration);
        player.AddInstantSpeed(instantKick);
    }
}
