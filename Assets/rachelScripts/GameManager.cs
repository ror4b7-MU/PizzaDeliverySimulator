using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public int targetScore = 3;
    public int startingAttempts = 3;

    public TMP_Text DeliveriesText;
    public TMP_Text AttemptsText;
    public TMP_Text StatusText;

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;

    void Start()
    {
        currentAttempts = startingAttempts;

        UpdateUI();

        StatusText.text = "";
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