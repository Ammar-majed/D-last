using System.Collections.Generic;
using UnityEngine;

public class MultiMarkerCircleTraceRoundController : MonoBehaviour
{
    [Header("Markers")]
    [SerializeField] private CircleMarkerParticipant[] markerParticipants;

    [Header("Shared Systems")]
    [SerializeField] private CircleTraceScorer scorer;
    [SerializeField] private CircleScoreUI scoreUI;

    [Header("Debug")]
    [SerializeField] private bool logRoundEvents = true;
    [Header("Attempts")]
    [SerializeField] private float minimumScoreToCountAttempt = 15f;
    [SerializeField] private int attemptCount = 0;
    private CircleMarkerParticipant activeParticipant;

    private readonly Dictionary<MarkerPathRecorder, System.Action> startHandlers = new();
    private readonly Dictionary<MarkerPathRecorder, System.Action> endHandlers = new();

    private void Start()
    {
        if (scoreUI != null)
        {
            scoreUI.SetAttempts(attemptCount);
        }
    }
    private void OnEnable()
    {
        if (markerParticipants == null)
            return;

        for (int i = 0; i < markerParticipants.Length; i++)
        {
            var participant = markerParticipants[i];
            if (participant == null || participant.Recorder == null)
                continue;

            var localParticipant = participant;

            System.Action startAction = () => HandleBoardTouchStart(localParticipant);
            System.Action endAction = () => HandleBoardTouchEnd(localParticipant);

            startHandlers[participant.Recorder] = startAction;
            endHandlers[participant.Recorder] = endAction;

            participant.Recorder.OnBoardTouchStart += startAction;
            participant.Recorder.OnBoardTouchEnd += endAction;
        }
    }

    private void OnDisable()
    {
        if (markerParticipants == null)
            return;

        for (int i = 0; i < markerParticipants.Length; i++)
        {
            var participant = markerParticipants[i];
            if (participant == null || participant.Recorder == null)
                continue;

            if (startHandlers.TryGetValue(participant.Recorder, out var startAction))
            {
                participant.Recorder.OnBoardTouchStart -= startAction;
            }

            if (endHandlers.TryGetValue(participant.Recorder, out var endAction))
            {
                participant.Recorder.OnBoardTouchEnd -= endAction;
            }
        }

        startHandlers.Clear();
        endHandlers.Clear();
    }

    private void HandleBoardTouchStart(CircleMarkerParticipant participant)
    {
        if (participant == null)
            return;

        if (activeParticipant != null && activeParticipant != participant)
        {
            activeParticipant.Recorder.StopRecording();
        }

        activeParticipant = participant;

        if (participant.Marker != null)
        {
            participant.Marker.ClearDrawing();
        }

        participant.Recorder.ClearPoints();
        participant.Recorder.BeginRecording();

        if (scoreUI != null)
        {
            scoreUI.ResetScore();
        }

        if (logRoundEvents)
        {
            Debug.Log("Circle round started by marker: " + participant.name);
        }
    }

    private void HandleBoardTouchEnd(CircleMarkerParticipant participant)
    {
        if (participant == null || participant != activeParticipant)
            return;

        float score = scorer.CalculateScoreForPoints(participant.Recorder.DrawnPoints);

        if (score >= minimumScoreToCountAttempt)
        {
            attemptCount++;
        }

        if (scoreUI != null)
        {
            scoreUI.SetScore(score);
            scoreUI.SetAttempts(attemptCount);
        }

        if (logRoundEvents)
        {
            Debug.Log("Circle round ended by marker: " + participant.name + " | Score = " + score.ToString("F1") + "%");
        }

        activeParticipant = null;
    }
}