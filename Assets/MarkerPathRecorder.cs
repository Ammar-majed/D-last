using System;
using System.Collections.Generic;
using UnityEngine;

public class MarkerPathRecorder : MonoBehaviour
{
    [Header("Tracking")]
    [SerializeField] private Transform markerTip;
    [SerializeField] private LayerMask drawingLayers;
    [SerializeField] private float raycastLength = 0.01f;
    [SerializeField] private float minPointDistance = 0.01f;

    [Header("Debug")]
    [SerializeField] private bool drawDebugPoints = true;
    [SerializeField] private float debugPointRadius = 0.003f;

    private readonly List<Vector3> drawnPoints = new List<Vector3>();

    private bool isRecording = false;
    private bool isTouchingBoard = false;
    private Vector3 lastRecordedPoint;

    public IReadOnlyList<Vector3> DrawnPoints => drawnPoints;
    public bool IsRecording => isRecording;
    public bool IsTouchingBoard => isTouchingBoard;

    public event Action OnBoardTouchStart;
    public event Action OnBoardTouchEnd;

    private void Update()
    {
        if (markerTip == null)
            return;

        bool hitDetected = Physics.Raycast(
            markerTip.position,
            markerTip.up,
            out RaycastHit hit,
            raycastLength,
            drawingLayers,
            QueryTriggerInteraction.Ignore
        );

        if (hitDetected)
        {
            if (!isTouchingBoard)
            {
                isTouchingBoard = true;
                OnBoardTouchStart?.Invoke();
            }

            if (isRecording)
            {
                Vector3 point = hit.point;

                if (drawnPoints.Count == 0)
                {
                    drawnPoints.Add(point);
                    lastRecordedPoint = point;
                }
                else
                {
                    float dist = Vector3.Distance(lastRecordedPoint, point);
                    if (dist >= minPointDistance)
                    {
                        drawnPoints.Add(point);
                        lastRecordedPoint = point;
                    }
                }
            }
        }
        else
        {
            if (isTouchingBoard)
            {
                isTouchingBoard = false;

                if (isRecording)
                {
                    StopRecording();
                }

                OnBoardTouchEnd?.Invoke();
            }
        }
    }

    public void BeginRecording()
    {
        drawnPoints.Clear();
        isRecording = true;
    }

    public void StopRecording()
    {
        isRecording = false;
    }

    public void ClearPoints()
    {
        drawnPoints.Clear();
    }

    private void OnDrawGizmos()
    {
        if (!drawDebugPoints || drawnPoints == null)
            return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < drawnPoints.Count; i++)
        {
            Gizmos.DrawSphere(drawnPoints[i], debugPointRadius);

            if (i > 0)
            {
                Gizmos.DrawLine(drawnPoints[i - 1], drawnPoints[i]);
            }
        }
    }
}