using System.Collections.Generic;
using UnityEngine;

public class CircleTarget : MonoBehaviour
{
    [Header("Circle Shape")]
    [SerializeField] private float radius = 0.25f;
    [SerializeField] private int sampleCount = 120;

    [Header("Visual")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private bool drawOnStart = true;

    private List<Vector3> circlePoints = new List<Vector3>();
    [SerializeField] private AudioSource audioSource;
    public IReadOnlyList<Vector3> CirclePoints => circlePoints;
    public float Radius => radius;
    public Vector3 Center => transform.position;

    private void Start()
    {
        audioSource.Play();
        if (drawOnStart)
        {
            GenerateCircle();
            DrawCircle();
        }
    }

    public void GenerateCircle()
    {
        circlePoints.Clear();

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float angle = t * Mathf.PI * 2f;

            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;

            Vector3 worldPoint = transform.TransformPoint(new Vector3(x, y, 0f));
            circlePoints.Add(worldPoint);
        }
    }

    public void DrawCircle()
    {
        if (lineRenderer == null)
        {
            Debug.LogWarning("CircleTarget: LineRenderer is missing.");
            return;
        }

        if (circlePoints.Count == 0)
        {
            GenerateCircle();
        }

        lineRenderer.positionCount = circlePoints.Count + 1;

        for (int i = 0; i < circlePoints.Count; i++)
        {
            lineRenderer.SetPosition(i, circlePoints[i]);
        }

        lineRenderer.SetPosition(circlePoints.Count, circlePoints[0]);
    }

    private void OnValidate()
    {
        if (sampleCount < 8)
            sampleCount = 8;

        if (radius < 0.01f)
            radius = 0.01f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        if (circlePoints == null || circlePoints.Count == 0)
        {
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float angle = t * Mathf.PI * 2f;

                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;

                Vector3 worldPoint = transform.TransformPoint(new Vector3(x, y, 0f));
                Gizmos.DrawSphere(worldPoint, 0.003f);
            }
        }
        else
        {
            foreach (var p in circlePoints)
            {
                Gizmos.DrawSphere(p, 0.003f);
            }
        }
    }
}