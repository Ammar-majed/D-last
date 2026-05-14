using UnityEngine;
using BNG;

public class CircleTraceRoundController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Marker marker;
    [SerializeField] private MarkerPathRecorder pathRecorder;
    [SerializeField] private CircleTraceScorer scorer;
    [SerializeField] private CircleScoreUI scoreUI;

    [Header("Debug")]
    [SerializeField] private bool logRoundEvents = true;

    private void OnEnable()
    {
        if (pathRecorder != null)
        {
            pathRecorder.OnBoardTouchStart += HandleBoardTouchStart;
            pathRecorder.OnBoardTouchEnd += HandleBoardTouchEnd;
        }
    }

    private void OnDisable()
    {
        if (pathRecorder != null)
        {
            pathRecorder.OnBoardTouchStart -= HandleBoardTouchStart;
            pathRecorder.OnBoardTouchEnd -= HandleBoardTouchEnd;
        }
    }

    private void HandleBoardTouchStart()
    {
        if (marker != null)
        {
            marker.ClearDrawing();
        }

        if (pathRecorder != null)
        {
            pathRecorder.ClearPoints();
            pathRecorder.BeginRecording();
        }

        if (scoreUI != null)
        {
            scoreUI.ResetScore();
        }

        if (logRoundEvents)
        {
            Debug.Log("Circle round started");
        }
    }

    private void HandleBoardTouchEnd()
    {
        //if (pathRecorder == null || scorer == null)
        //    return;

        //float score = scorer.CalculateScore();

        //if (scoreUI != null)
        //{
        //    scoreUI.SetScore(score);
        //}

        //if (logRoundEvents)
        //{
        //    Debug.Log("Circle round ended. Final score = " + score.ToString("F1") + "%");
        //}
    }
}