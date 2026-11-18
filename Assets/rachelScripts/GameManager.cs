using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public int targetScore = 3;
    public int startingAttempts = 3;

    public TMP_Text DeliveriesText;
    public TMP_Text AttemptsText;
    public TMP_Text StatusText;
    public TMP_Text NextText;

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;

    public DeliveryZone[] goalZones;

    private List<DeliveryZone> deliveryOrder = new List<DeliveryZone>();
    private int orderIndex = 0;

    public DeliveryZone CurrentTarget =>
        orderIndex < deliveryOrder.Count ? deliveryOrder[orderIndex] : null;

    void Start()
    {
        currentAttempts = startingAttempts;

        targetScore = goalZones.Length;

        deliveryOrder.AddRange(goalZones);
        Shuffle(deliveryOrder);

        foreach (DeliveryZone zone in deliveryOrder)
            Debug.Log("Order: " + zone.name);

        UpdateUI();

        StatusText.text = "";
    }

    void Shuffle(List<DeliveryZone> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            DeliveryZone temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    public bool TryDeliver(DeliveryZone zone)
    {
        if (!isPlaying) return false;
        if (zone != CurrentTarget) return false;

        orderIndex++;
        AddScore();
        return true;
    }

    public void AddScore()
    {
        if (!isPlaying)
            return;

        currentScore++;

        UpdateUI();

        if (currentScore >= targetScore)
        {
            WinGame();
        }
    }

    public void LoseAttempt()
    {
        if (!isPlaying)
            return;

        currentAttempts--;

        UpdateUI();

        if (currentAttempts <= 0)
        {
            LoseGame();
        }
    }

    void UpdateUI()
    {
        DeliveriesText.text =
            "Deliveries: " +
            currentScore +
            " / " +
            targetScore;

        AttemptsText.text =
             "Lives: " +
             currentAttempts;

        NextText.text = "Next Delivery: " + CurrentTarget;
    }

    void WinGame()
    {
        isPlaying = false;

        StatusText.text =
             "YOU WIN!";
    }

    void LoseGame()
    {
        isPlaying = false;

        StatusText.text =
             "GAME OVER";
    }
}