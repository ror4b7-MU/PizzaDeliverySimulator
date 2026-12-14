using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public int targetScore = 3;
    public int startingAttempts = 3;

    public TMP_Text DeliveriesText;
    public TMP_Text AttemptsText;
    public TMP_Text StatusText;
    public TMP_Text NextText;

    public TMP_Text TimerText;

    public float GameTimer = 180.0f;

    public Color labelColor = new Color(0.8f, 0.8f, 0.85f);
    public Color highlightColor = new Color(1f, 0.8f, 0.2f);      
    public Color lifeColor = new Color(1f, 0.3f, 0.35f);        
    public Color lostLifeColor = new Color(0.3f, 0.3f, 0.33f); 
    public Color winColor = new Color(0.35f, 1f, 0.5f);
    public Color loseColor = new Color(1f, 0.25f, 0.25f);
    public string lifeSymbol = "\u2665"; 
    public float punchScale = 1.3f;
    public float punchDuration = 0.3f;

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;

    public DeliveryZone[] goalZones;

    private List<DeliveryZone> deliveryOrder = new List<DeliveryZone>();
    private int orderIndex = 0;

    private readonly Dictionary<Transform, Coroutine> punches = new Dictionary<Transform, Coroutine>();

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

        StatusText.text = "";
        UpdateUI();
    }

        void Update()
    {
        if (!isPlaying) return;

        GameTimer -= Time.deltaTime;

        if (GameTimer <= 0f)
        {
            GameTimer = 0f;
            UpdateTimerDisplay();
            LoseGame();
            return;
        }

        UpdateTimerDisplay();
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


    void UpdateTimerDisplay()
    {
        int totalSeconds = Mathf.CeilToInt(GameTimer);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        TimerText.text = $"{minutes}:{seconds:00}";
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
        Punch(DeliveriesText);
        Punch(NextText);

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
        Punch(AttemptsText);

        if (currentAttempts <= 0)
        {
            LoseGame();
        }
    }

    void UpdateUI()
    {
        string label = Hex(labelColor);
        string gold = Hex(highlightColor);

        DeliveriesText.text =
            $"<size=70%><color={label}>DELIVERIES</color></size>\n" +
            $"<b><color={gold}>{currentScore}</color></b>" +
            $"<color={label}> / {targetScore}</color>";

        AttemptsText.text =
            $"<size=70%><color={label}>LIVES</color></size>\n" + LivesString();

        string next = CurrentTarget != null ? CurrentTarget.name : "All delivered!";
        NextText.text =
            $"<size=70%><color={label}>NEXT DELIVERY</color></size>\n" +
            $"<b><color={gold}>{next}</color></b>";
    }

    string LivesString()
    {
        string full = Hex(lifeColor);
        string empty = Hex(lostLifeColor);
        string result = "";

        for (int i = 0; i < startingAttempts; i++)
        {
            string color = i < currentAttempts ? full : empty;
            result += $"<color={color}>{lifeSymbol}</color> ";
        }
        return result.TrimEnd();
    }

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    void WinGame()
    {
        isPlaying = false;
        DeliveriesText.text = "";
        AttemptsText.text = "";
        NextText.text = "";
        StartCoroutine(ShowStatus("YOU WIN!", winColor));

    }

    void LoseGame()
    {
        isPlaying = false;
        DeliveriesText.text = "";
        AttemptsText.text = "";
        NextText.text = "";
        StartCoroutine(ShowStatus("GAME OVER", loseColor));
    }

    IEnumerator ShowStatus(string message, Color color)
    {
        StatusText.text = $"<b>{message}</b>";
        StatusText.color = color;

        Transform t = StatusText.transform;
        float duration = 0.5f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(time / duration);
            StatusText.alpha = p;
            t.localScale = Vector3.one * EaseOutBack(p);
            yield return null;
        }

        StatusText.alpha = 1f;
        t.localScale = Vector3.one;
    }

    void Punch(TMP_Text text)
    {
        if (text == null) return;

        Transform t = text.transform;
        if (punches.TryGetValue(t, out Coroutine running) && running != null)
            StopCoroutine(running);

        t.localScale = Vector3.one;
        punches[t] = StartCoroutine(PunchRoutine(t));
    }

    IEnumerator PunchRoutine(Transform t)
    {
        float time = 0f;
        while (time < punchDuration)
        {
            time += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(time / punchDuration);
            float eased = 1f - Mathf.Pow(1f - p, 3f); // ease-out
            t.localScale = Vector3.one * Mathf.Lerp(punchScale, 1f, eased);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    static float EaseOutBack(float p)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
    }
}
