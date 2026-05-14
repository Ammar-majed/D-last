using TMPro;
using UnityEngine;

public class CircleScoreUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text percentageText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text attemptsText;

    [Header("Score Colors")]
    [SerializeField] private Color lowScoreColor = Color.red;
    [SerializeField] private Color highScoreColor = Color.green;

    public void SetScore(float score)
    {
        score = Mathf.Clamp(score, 0f, 100f);

        Color scoreColor = GetScoreColor(score);

        if (percentageText != null)
        {
            percentageText.text = score.ToString("F1") + "%";
            percentageText.color = scoreColor;
        }

        if (feedbackText != null)
        {
            feedbackText.text = GetFeedbackText(score);
            feedbackText.color = scoreColor;
        }
    }

    public void SetAttempts(int attempts)
    {
        if (attemptsText != null)
        {
            attemptsText.text = "Attempts: " + attempts;
        }
    }

    public void ResetScore()
    {
        if (percentageText != null)
        {
            percentageText.text = "--.-%";
            percentageText.color = lowScoreColor;
        }

        if (feedbackText != null)
        {
            feedbackText.text = "";
            feedbackText.color = lowScoreColor;
        }
    }

    private Color GetScoreColor(float score)
    {
        float t = Mathf.InverseLerp(0f, 100f, score);
        return Color.Lerp(lowScoreColor, highScoreColor, t);
    }

    private string GetFeedbackText(float score)
    {
        if (score >= 95f) return "Perfect";
        if (score >= 85f) return "Excellent";
        if (score >= 75f) return "Great";
        if (score >= 65f) return "Good";
        if (score >= 50f) return "Fair";
        if (score >= 35f) return "Poor";
        if (score >= 15f) return "Bad";
        return "Very Bad";
    }
}