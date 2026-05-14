using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// RehabDashboardManager
/// Plug-and-play dashboard that hooks into the existing CircleTrace rehabilitation system.
/// Attach this script to a World Space Canvas GameObject in your VR scene.
///
/// WHAT IT TRACKS:
///   - Every attempt's full score breakdown (Radial, Coverage, Sweep, Direction, Consistency, Continuity, Final)
///   - Best score, average score, total valid attempts
///   - Session duration
///   - Per-attempt history for a scrollable log
///   - Live "active drawing" feedback
///
/// HOW IT CONNECTS:
///   Just assign the MultiMarkerCircleTraceRoundController and CircleTraceScorer
///   references in the Inspector — no changes to your existing scripts needed.
/// </summary>
public class RehabDashboardManager : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    //  INSPECTOR REFERENCES  (drag-and-drop in Unity Inspector)
    // ─────────────────────────────────────────────────────────────

    [Header("── Core System References ──────────────────────")]
    [Tooltip("Drag your MultiMarkerCircleTraceRoundController GameObject here")]
    [SerializeField] private MultiMarkerCircleTraceRoundController roundController;

    [Tooltip("Drag your CircleTraceScorer GameObject here")]
    [SerializeField] private CircleTraceScorer scorer;

    [Header("── Session Info UI ──────────────────────────────")]
    [Tooltip("Shows patient name or session ID")]
    [SerializeField] private TMP_Text patientNameText;

    [Tooltip("HH:MM:SS live timer")]
    [SerializeField] private TMP_Text sessionTimerText;

    [Tooltip("Total valid attempts this session")]
    [SerializeField] private TMP_Text totalAttemptsText;

    [Tooltip("Date and time session started")]
    [SerializeField] private TMP_Text sessionDateText;

    [Header("── Score Summary Cards ─────────────────────────")]
    [Tooltip("The most recent Final score (big number)")]
    [SerializeField] private TMP_Text lastScoreText;

    [Tooltip("Feedback label: Perfect / Excellent / Good etc.")]
    [SerializeField] private TMP_Text lastFeedbackText;

    [Tooltip("Highest final score achieved this session")]
    [SerializeField] private TMP_Text bestScoreText;

    [Tooltip("Mean final score of all valid attempts")]
    [SerializeField] private TMP_Text averageScoreText;

    [Tooltip("Trend arrow label (+X.X% / -X.X%)")]
    [SerializeField] private TMP_Text trendText;

    [Header("── Sub-Score Breakdown UI ────────────────────────")]
    [Tooltip("Individual score bars — assign one per metric (Radial, Coverage, Sweep, Direction, Consistency, Continuity)")]
    [SerializeField] private SubScoreBar[] subScoreBars;

    [Header("── Progress Bars (Image fill-amount) ─────────────")]
    [Tooltip("Last final score bar fill (Image component, fill method = Horizontal)")]
    [SerializeField] private Image lastScoreFillBar;

    [Tooltip("Best score bar fill")]
    [SerializeField] private Image bestScoreFillBar;

    [Tooltip("Average score bar fill")]
    [SerializeField] private Image averageScoreFillBar;

    [Header("── Attempt History Log ────────────────────────────")]
    [Tooltip("Parent RectTransform inside a ScrollView Content object")]
    [SerializeField] private Transform attemptHistoryParent;

    [Tooltip("Prefab for one history row (see README below)")]
    [SerializeField] private GameObject attemptRowPrefab;

    [Tooltip("Max rows to show (older ones are removed)")]
    [SerializeField] private int maxHistoryRows = 10;

    [Header("── Live Recording Indicator ──────────────────────")]
    [Tooltip("Panel that pulses while the patient is actively drawing")]
    [SerializeField] private GameObject recordingIndicator;

    [Tooltip("Text shown during active drawing")]
    [SerializeField] private TMP_Text recordingStatusText;

    [Header("── Color Settings ───────────────────────────────")]
    [SerializeField] private Color colorVeryBad   = new Color(0.85f, 0.15f, 0.15f);
    [SerializeField] private Color colorBad       = new Color(0.90f, 0.35f, 0.15f);
    [SerializeField] private Color colorPoor      = new Color(0.95f, 0.55f, 0.10f);
    [SerializeField] private Color colorFair      = new Color(0.95f, 0.80f, 0.10f);
    [SerializeField] private Color colorGood      = new Color(0.70f, 0.90f, 0.20f);
    [SerializeField] private Color colorGreat     = new Color(0.30f, 0.85f, 0.30f);
    [SerializeField] private Color colorExcellent = new Color(0.10f, 0.80f, 0.50f);
    [SerializeField] private Color colorPerfect   = new Color(0.10f, 0.75f, 0.95f);

    [Header("── Patient Info ────────────────────────────────")]
    [SerializeField] private string patientName = "Patient";

    // ─────────────────────────────────────────────────────────────
    //  PRIVATE STATE
    // ─────────────────────────────────────────────────────────────

    private float sessionStartTime;
    private int   totalAttempts;
    private float bestScore;
    private float runningScoreSum;
    private float lastScore = -1f;
    private float previousScore = -1f;

    private bool  isRecording;
    private float recordingPulseTimer;

    private readonly List<GameObject> historyRows = new List<GameObject>();

    // We use reflection-free event hooking via a proxy component (see bottom)
    private DashboardEventProxy eventProxy;

    // ─────────────────────────────────────────────────────────────
    //  UNITY LIFECYCLE
    // ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        sessionStartTime = Time.time;

        // Install proxy on the round controller so we get callbacks
        // without modifying your original scripts
        if (roundController != null)
        {
            eventProxy = roundController.gameObject.AddComponent<DashboardEventProxy>();
            eventProxy.OnAttemptCompleted += HandleAttemptCompleted;
            eventProxy.OnRecordingStarted += HandleRecordingStarted;
            eventProxy.OnRecordingStopped += HandleRecordingStopped;
            eventProxy.TargetScorer = scorer;
        }
        else
        {
            Debug.LogWarning("[RehabDashboard] roundController is not assigned! Dashboard won't receive events.");
        }
    }

    private void Start()
    {
        if (sessionDateText != null)
            sessionDateText.text = DateTime.Now.ToString("MMM dd, yyyy  HH:mm");

        if (patientNameText != null)
            patientNameText.text = patientName;

        RefreshSummaryCards(0f, false);
        SetRecordingIndicator(false);
    }

    private void Update()
    {
        // Live session timer
        if (sessionTimerText != null)
        {
            float elapsed = Time.time - sessionStartTime;
            int h = (int)(elapsed / 3600);
            int m = (int)(elapsed % 3600 / 60);
            int s = (int)(elapsed % 60);
            sessionTimerText.text = string.Format("{0:00}:{1:00}:{2:00}", h, m, s);
        }

        // Pulse the recording indicator
        if (isRecording && recordingIndicator != null)
        {
            recordingPulseTimer += Time.deltaTime * 2f;
            float alpha = Mathf.Abs(Mathf.Sin(recordingPulseTimer));
            var img = recordingIndicator.GetComponent<Image>();
            if (img != null)
            {
                var c = img.color;
                c.a = Mathf.Lerp(0.4f, 1f, alpha);
                img.color = c;
            }
        }
    }

    private void OnDestroy()
    {
        if (eventProxy != null)
        {
            eventProxy.OnAttemptCompleted -= HandleAttemptCompleted;
            eventProxy.OnRecordingStarted -= HandleRecordingStarted;
            eventProxy.OnRecordingStopped -= HandleRecordingStopped;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  EVENT HANDLERS
    // ─────────────────────────────────────────────────────────────

    private void HandleRecordingStarted()
    {
        isRecording = true;
        recordingPulseTimer = 0f;
        SetRecordingIndicator(true);
    }

    private void HandleRecordingStopped()
    {
        isRecording = false;
        SetRecordingIndicator(false);
    }

    private void HandleAttemptCompleted(float finalScore)
    {
        totalAttempts++;

        previousScore = lastScore;
        lastScore     = finalScore;

        if (finalScore > bestScore) bestScore = finalScore;
        runningScoreSum += finalScore;

        RefreshSummaryCards(finalScore, true);
        UpdateSubScoreBars();
        AddHistoryRow(totalAttempts, finalScore);

        if (totalAttemptsText != null)
            totalAttemptsText.text = totalAttempts.ToString();
    }

    // ─────────────────────────────────────────────────────────────
    //  UI UPDATE HELPERS
    // ─────────────────────────────────────────────────────────────

    private void RefreshSummaryCards(float score, bool hasData)
    {
        float average = totalAttempts > 0 ? runningScoreSum / totalAttempts : 0f;

        // Last score
        if (lastScoreText != null)
            lastScoreText.text = hasData ? score.ToString("F1") + "%" : "--.-% ";

        if (lastFeedbackText != null)
        {
            lastFeedbackText.text  = hasData ? GetFeedbackLabel(score) : "—";
            lastFeedbackText.color = hasData ? GetScoreColor(score) : Color.gray;
        }

        if (lastScoreText != null && hasData)
            lastScoreText.color = GetScoreColor(score);

        if (lastScoreFillBar != null)
            lastScoreFillBar.fillAmount = hasData ? score / 100f : 0f;

        // Best score
        if (bestScoreText != null)
            bestScoreText.text = hasData ? bestScore.ToString("F1") + "%" : "--.-% ";

        if (bestScoreFillBar != null)
            bestScoreFillBar.fillAmount = hasData ? bestScore / 100f : 0f;

        // Average score
        if (averageScoreText != null)
            averageScoreText.text = hasData ? average.ToString("F1") + "%" : "--.-% ";

        if (averageScoreFillBar != null)
            averageScoreFillBar.fillAmount = hasData ? average / 100f : 0f;

        // Trend (vs previous attempt)
        if (trendText != null && hasData && previousScore >= 0f)
        {
            float diff = score - previousScore;
            if (Mathf.Abs(diff) < 0.05f)
            {
                trendText.text  = "→ No change";
                trendText.color = Color.gray;
            }
            else if (diff > 0)
            {
                trendText.text  = "▲ +" + diff.ToString("F1") + "%";
                trendText.color = colorGood;
            }
            else
            {
                trendText.text  = "▼ " + diff.ToString("F1") + "%";
                trendText.color = colorPoor;
            }
        }
        else if (trendText != null)
        {
            trendText.text  = "—";
            trendText.color = Color.gray;
        }
    }

    private void UpdateSubScoreBars()
    {
        if (scorer == null || subScoreBars == null) return;

        // Map sub-score bars by index:
        // 0=Radial  1=Coverage  2=Sweep  3=Direction  4=Consistency  5=Continuity
        float[] values =
        {
            scorer.LastRadialScore,
            scorer.LastCoverageScore,
            scorer.LastSweepScore,
            scorer.LastDirectionScore,
            scorer.LastConsistencyScore,
            scorer.LastContinuityScore
        };

        for (int i = 0; i < subScoreBars.Length && i < values.Length; i++)
        {
            if (subScoreBars[i] != null)
                subScoreBars[i].SetValue(values[i], GetScoreColor(values[i]));
        }
    }

    private void AddHistoryRow(int attemptNumber, float score)
    {
        if (attemptHistoryParent == null || attemptRowPrefab == null) return;

        // Remove oldest if over limit
        if (historyRows.Count >= maxHistoryRows)
        {
            Destroy(historyRows[0]);
            historyRows.RemoveAt(0);
        }

        GameObject row = Instantiate(attemptRowPrefab, attemptHistoryParent);
        historyRows.Add(row);

        // Expect the prefab to have a component called AttemptHistoryRow
        var rowComp = row.GetComponent<AttemptHistoryRow>();
        if (rowComp != null)
        {
            rowComp.SetData(
                attemptNumber,
                score,
                scorer != null ? scorer.LastRadialScore      : 0f,
                scorer != null ? scorer.LastCoverageScore    : 0f,
                scorer != null ? scorer.LastSweepScore       : 0f,
                scorer != null ? scorer.LastDirectionScore   : 0f,
                scorer != null ? scorer.LastConsistencyScore : 0f,
                scorer != null ? scorer.LastContinuityScore  : 0f,
                GetFeedbackLabel(score),
                GetScoreColor(score)
            );
        }
    }

    private void SetRecordingIndicator(bool active)
    {
        if (recordingIndicator != null)
            recordingIndicator.SetActive(active);

        if (recordingStatusText != null)
            recordingStatusText.text = active ? "● Recording..." : "Waiting for touch";
    }

    // ─────────────────────────────────────────────────────────────
    //  SCORE → COLOR / LABEL
    // ─────────────────────────────────────────────────────────────

    private Color GetScoreColor(float score)
    {
        if (score >= 95f) return colorPerfect;
        if (score >= 85f) return colorExcellent;
        if (score >= 75f) return colorGreat;
        if (score >= 65f) return colorGood;
        if (score >= 50f) return colorFair;
        if (score >= 35f) return colorPoor;
        if (score >= 15f) return colorBad;
        return colorVeryBad;
    }

    private string GetFeedbackLabel(float score)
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

    // ─────────────────────────────────────────────────────────────
    //  PUBLIC API  (call from buttons, session-end logic, etc.)
    // ─────────────────────────────────────────────────────────────

    /// <summary>Resets the whole dashboard for a new session.</summary>
    public void ResetSession()
    {
        totalAttempts   = 0;
        bestScore       = 0f;
        runningScoreSum = 0f;
        lastScore       = -1f;
        previousScore   = -1f;
        sessionStartTime = Time.time;

        foreach (var row in historyRows)
            Destroy(row);
        historyRows.Clear();

        RefreshSummaryCards(0f, false);
        SetRecordingIndicator(false);

        if (totalAttemptsText != null) totalAttemptsText.text = "0";
        if (sessionDateText != null) sessionDateText.text = DateTime.Now.ToString("MMM dd, yyyy  HH:mm");
    }

    /// <summary>Returns a SessionSummary struct for saving to file or sending to server.</summary>
    public SessionSummary GetSessionSummary()
    {
        float elapsed = Time.time - sessionStartTime;
        return new SessionSummary
        {
            PatientName     = patientName,
            Date            = DateTime.Now,
            DurationSeconds = elapsed,
            TotalAttempts   = totalAttempts,
            BestScore       = bestScore,
            AverageScore    = totalAttempts > 0 ? runningScoreSum / totalAttempts : 0f,
            LastScore       = lastScore < 0 ? 0f : lastScore
        };
    }
}

// ─────────────────────────────────────────────────────────────────────────
//  SESSION SUMMARY DATA CLASS
// ─────────────────────────────────────────────────────────────────────────

[Serializable]
public class SessionSummary
{
    public string   PatientName;
    public DateTime Date;
    public float    DurationSeconds;
    public int      TotalAttempts;
    public float    BestScore;
    public float    AverageScore;
    public float    LastScore;

    public override string ToString()
    {
        return $"[Session] Patient: {PatientName} | Date: {Date:g} | " +
               $"Attempts: {TotalAttempts} | Best: {BestScore:F1}% | " +
               $"Avg: {AverageScore:F1}% | Duration: {DurationSeconds:F0}s";
    }
}

// ─────────────────────────────────────────────────────────────────────────
//  SUB-SCORE BAR  (assign one per metric in Inspector)
//  Expected hierarchy: [GameObject] > Image (fill bar) + TMP_Text (label + value)
// ─────────────────────────────────────────────────────────────────────────

[Serializable]
public class SubScoreBar
{
    [Tooltip("The metric name (set in Inspector, e.g. 'Radial Accuracy')")]
    public string label;

    [Tooltip("Image with fill method = Horizontal")]
    public Image fillBar;

    [Tooltip("Shows the numeric value, e.g. '82.3%'")]
    public TMP_Text valueText;

    [Tooltip("Optional: label text object")]
    public TMP_Text labelText;

    public void SetValue(float score0to100, Color color)
    {
        score0to100 = Mathf.Clamp(score0to100, 0f, 100f);

        if (fillBar != null)
        {
            fillBar.fillAmount = score0to100 / 100f;
            fillBar.color      = color;
        }

        if (valueText != null)
        {
            valueText.text  = score0to100.ToString("F1") + "%";
            valueText.color = color;
        }

        if (labelText != null)
            labelText.text = label;
    }
}

// ─────────────────────────────────────────────────────────────────────────
//  ATTEMPT HISTORY ROW  (attach to each row prefab)
// ─────────────────────────────────────────────────────────────────────────

public class AttemptHistoryRow : MonoBehaviour
{
    [SerializeField] private TMP_Text attemptNumberText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text timestampText;
    [SerializeField] private TMP_Text detailText;        // optional compact sub-scores
    [SerializeField] private Image    rowHighlightImage; // tints the row background

    public void SetData(
        int   attemptNum,
        float finalScore,
        float radial,
        float coverage,
        float sweep,
        float direction,
        float consistency,
        float continuity,
        string feedbackLabel,
        Color  scoreColor)
    {
        if (attemptNumberText != null)
            attemptNumberText.text = "#" + attemptNum;

        if (finalScoreText != null)
        {
            finalScoreText.text  = finalScore.ToString("F1") + "%";
            finalScoreText.color = scoreColor;
        }

        if (feedbackText != null)
        {
            feedbackText.text  = feedbackLabel;
            feedbackText.color = scoreColor;
        }

        if (timestampText != null)
            timestampText.text = DateTime.Now.ToString("HH:mm:ss");

        if (detailText != null)
        {
            detailText.text =
                $"R:{radial:F0}  C:{coverage:F0}  S:{sweep:F0}  " +
                $"D:{direction:F0}  Cn:{consistency:F0}  Co:{continuity:F0}";
        }

        if (rowHighlightImage != null)
        {
            var c = scoreColor;
            c.a = 0.08f;
            rowHighlightImage.color = c;
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────
//  DASHBOARD EVENT PROXY
//  This component is added at runtime to the RoundController's GameObject.
//  It polls the scorer and fires clean dashboard events — zero changes to
//  your existing scripts.
// ─────────────────────────────────────────────────────────────────────────

public class DashboardEventProxy : MonoBehaviour
{
    public event Action<float> OnAttemptCompleted;
    public event Action        OnRecordingStarted;
    public event Action        OnRecordingStopped;

    [HideInInspector] public CircleTraceScorer TargetScorer;

    private MultiMarkerCircleTraceRoundController controller;
    private float lastKnownScore = -1f;

    // We read the public attemptCount field via reflection once per attempt
    // so we don't need to modify MultiMarkerCircleTraceRoundController.
    // Alternatively, expose attemptCount as a public property in your script.

    private int  lastAttemptCount = 0;
    private bool wasRecording     = false;

    private void Awake()
    {
        controller = GetComponent<MultiMarkerCircleTraceRoundController>();
    }

    private void Update()
    {
        if (TargetScorer == null || controller == null) return;

        // Detect recording state change via scorer's LastFinalScore changing
        float currentScore = TargetScorer.LastFinalScore;

        // Use reflection to read private attemptCount — works at runtime
        // If you make attemptCount public in MultiMarkerCircleTraceRoundController, replace this
        var field = typeof(MultiMarkerCircleTraceRoundController)
                        .GetField("attemptCount",
                            System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Instance);

        int currentAttemptCount = field != null ? (int)field.GetValue(controller) : 0;

        // Detect new completed attempt
        if (currentAttemptCount > lastAttemptCount)
        {
            lastAttemptCount = currentAttemptCount;
            OnAttemptCompleted?.Invoke(currentScore);
            OnRecordingStopped?.Invoke();
            wasRecording = false;
        }

        // Detect recording start (score resets to 0 between attempts when drawing starts)
        // A simple heuristic: if attemptCount hasn't changed but score dropped back to 0
        // we assume a new drawing started. You can also hook OnBoardTouchStart directly
        // by making it public in MarkerPathRecorder.
        if (!wasRecording && currentScore == 0f && currentAttemptCount == lastAttemptCount)
        {
            // Check via MarkerPathRecorder on any participant
            var recorders = GetComponentsInChildren<MarkerPathRecorder>();
            foreach (var r in recorders)
            {
                if (r.IsRecording)
                {
                    wasRecording = true;
                    OnRecordingStarted?.Invoke();
                    break;
                }
            }
        }
    }
}
