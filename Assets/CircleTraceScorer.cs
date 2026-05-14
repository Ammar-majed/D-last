using System.Collections.Generic;
using UnityEngine;

public class CircleTraceScorer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CircleTarget circleTarget;

    [Header("Radial Accuracy")]
    [SerializeField] private float perfectRadiusError = 0.0025f;
    [SerializeField] private float maxRadiusError = 0.035f;

    [Header("Coverage")]
    [SerializeField] private int angleBuckets = 180;
    [SerializeField] private float coverageRadiusTolerance = 0.025f;

    [Header("Sweep / Direction")]
    [SerializeField] private float minProgressDegrees = 0.2f;
    [SerializeField] private float reversePenaltyStartDegrees = 6f;
    [SerializeField] private float largeJumpDegrees = 20f;

    [Header("Fragmentation")]
    [SerializeField] private float maxGapDegreesForContinuousStroke = 14f;

    [Header("Weights")]
    [Range(0f, 1f)][SerializeField] private float radialWeight = 0.35f;
    [Range(0f, 1f)][SerializeField] private float coverageWeight = 0.25f;
    [Range(0f, 1f)][SerializeField] private float sweepWeight = 0.15f;
    [Range(0f, 1f)][SerializeField] private float directionWeight = 0.10f;
    [Range(0f, 1f)][SerializeField] private float consistencyWeight = 0.10f;
    [Range(0f, 1f)][SerializeField] private float continuityWeight = 0.05f;

    [Header("Debug")]
    [SerializeField] private bool logDetailedResult = true;

    public float LastRadialScore { get; private set; }
    public float LastCoverageScore { get; private set; }
    public float LastSweepScore { get; private set; }
    public float LastDirectionScore { get; private set; }
    public float LastConsistencyScore { get; private set; }
    public float LastContinuityScore { get; private set; }
    public float LastFinalScore { get; private set; }

    public float CalculateScoreForPoints(IReadOnlyList<Vector3> drawnPoints)
    {
        if (circleTarget == null || drawnPoints == null || drawnPoints.Count < 2)
        {
            ResetScores();
            return 0f;
        }

        CircleFrame frame = BuildCircleFrame();
        List<PointData> points = BuildProjectedPoints(drawnPoints, frame);

        if (points.Count < 2)
        {
            ResetScores();
            return 0f;
        }

        float radial = CalculateRadialScore(points, frame.radius);
        float coverage = CalculateCoverageScore(points, frame.radius);
        float sweep = CalculateSweepScore(points);
        float direction = CalculateDirectionScore(points);
        float consistency = CalculateConsistencyScore(points, frame.radius);
        float continuity = CalculateContinuityScore(points);

        float totalWeight =
            radialWeight +
            coverageWeight +
            sweepWeight +
            directionWeight +
            consistencyWeight +
            continuityWeight;

        if (totalWeight <= 0f)
            totalWeight = 1f;

        float baseScore =
    (radial * radialWeight +
     coverage * coverageWeight +
     sweep * sweepWeight +
     direction * directionWeight +
     consistency * consistencyWeight +
     continuity * continuityWeight) / totalWeight;

        
        float completionFactor = CalculateCompletionFactor(coverage, sweep);

      
        float normalized = baseScore * completionFactor;

        LastRadialScore = radial * 100f;
        LastCoverageScore = coverage * 100f;
        LastSweepScore = sweep * 100f;
        LastDirectionScore = direction * 100f;
        LastConsistencyScore = consistency * 100f;
        LastContinuityScore = continuity * 100f;
        LastFinalScore = normalized * 100f;

        if (logDetailedResult)
        {
            Debug.Log(
                $"Circle score -> " +
                $"Radial: {LastRadialScore:F1}% | " +
                $"Coverage: {LastCoverageScore:F1}% | " +
                $"Sweep: {LastSweepScore:F1}% | " +
                $"Direction: {LastDirectionScore:F1}% | " +
                $"Consistency: {LastConsistencyScore:F1}% | " +
                $"Continuity: {LastContinuityScore:F1}% | " +
                $"Final: {LastFinalScore:F1}%"
            );
        }

        return LastFinalScore;
    }
    private float CalculateCompletionFactor(float coverage, float sweep)
    {
        

        float completion = Mathf.Min(coverage, sweep);

       
        if (completion < 0.25f)
            return 0f; // 

        if (completion < 0.5f)
            return Mathf.Pow(completion, 2.5f); 

        if (completion < 0.75f)
            return Mathf.Pow(completion, 1.5f); //

       
        return Mathf.Lerp(0.85f, 1f, (completion - 0.75f) / 0.25f);
    }
    private CircleFrame BuildCircleFrame()
    {
        return new CircleFrame(
            circleTarget.transform.position,
            circleTarget.transform.right.normalized,
            circleTarget.transform.up.normalized,
            circleTarget.Radius
        );
    }

    private List<PointData> BuildProjectedPoints(IReadOnlyList<Vector3> drawnPoints, CircleFrame frame)
    {
        List<PointData> result = new List<PointData>(drawnPoints.Count);

        for (int i = 0; i < drawnPoints.Count; i++)
        {
            Vector3 offset = drawnPoints[i] - frame.center;

            float x = Vector3.Dot(offset, frame.right);
            float y = Vector3.Dot(offset, frame.up);

            float radius = Mathf.Sqrt(x * x + y * y);
            if (radius <= 0.0001f)
                continue;

            float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            if (angle < 0f)
                angle += 360f;

            result.Add(new PointData(drawnPoints[i], x, y, radius, angle));
        }

        return result;
    }

    private float CalculateRadialScore(List<PointData> points, float targetRadius)
    {
        float total = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            float error = Mathf.Abs(points[i].radius - targetRadius);
            total += RadiusErrorToScore(error);
        }

        return total / points.Count;
    }

    private float CalculateCoverageScore(List<PointData> points, float targetRadius)
    {
        bool[] covered = new bool[angleBuckets];
        int coveredCount = 0;

        for (int i = 0; i < points.Count; i++)
        {
            float radialError = Mathf.Abs(points[i].radius - targetRadius);
            if (radialError > coverageRadiusTolerance)
                continue;

            int bucket = Mathf.Clamp(
                Mathf.FloorToInt(points[i].angle / 360f * angleBuckets),
                0,
                angleBuckets - 1
            );

            if (!covered[bucket])
            {
                covered[bucket] = true;
                coveredCount++;
            }
        }

        return (float)coveredCount / angleBuckets;
    }

    private float CalculateSweepScore(List<PointData> points)
    {
        float positiveSweep = 0f;
        float negativeSweep = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            float delta = Mathf.DeltaAngle(points[i - 1].angle, points[i].angle);

            if (Mathf.Abs(delta) < minProgressDegrees)
                continue;

            if (Mathf.Abs(delta) > largeJumpDegrees)
                continue;

            if (delta > 0f)
                positiveSweep += delta;
            else
                negativeSweep += -delta;
        }

        float bestSweep = Mathf.Max(positiveSweep, negativeSweep);
        return Mathf.Clamp01(bestSweep / 360f);
    }

    private float CalculateDirectionScore(List<PointData> points)
    {
        int forwardCount = 0;
        int reverseCount = 0;

        float signedProgress = GetDominantSignedProgress(points);

        if (Mathf.Approximately(signedProgress, 0f))
            return 0f;

        bool dominantPositive = signedProgress > 0f;

        for (int i = 1; i < points.Count; i++)
        {
            float delta = Mathf.DeltaAngle(points[i - 1].angle, points[i].angle);

            if (Mathf.Abs(delta) < minProgressDegrees)
                continue;

            if (Mathf.Abs(delta) > largeJumpDegrees)
                continue;

            if (dominantPositive)
            {
                if (delta > 0f)
                    forwardCount++;
                else if (Mathf.Abs(delta) >= reversePenaltyStartDegrees)
                    reverseCount++;
            }
            else
            {
                if (delta < 0f)
                    forwardCount++;
                else if (Mathf.Abs(delta) >= reversePenaltyStartDegrees)
                    reverseCount++;
            }
        }

        int total = forwardCount + reverseCount;
        if (total == 0)
            return 0f;

        float raw = (float)forwardCount / total;

        float overtracePenalty = CalculateOvertracePenalty(points);
        float final = raw * (1f - overtracePenalty);

        return Mathf.Clamp01(final);
    }

    private float CalculateConsistencyScore(List<PointData> points, float targetRadius)
    {
        if (points.Count < 2)
            return 0f;

        float sum = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            sum += Mathf.Abs(points[i].radius - targetRadius);
        }

        float mean = sum / points.Count;

        float variance = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            float error = Mathf.Abs(points[i].radius - targetRadius);
            float diff = error - mean;
            variance += diff * diff;
        }

        variance /= points.Count;
        float stdDev = Mathf.Sqrt(variance);

        float maxReasonableStdDev = maxRadiusError * 0.45f;
        if (maxReasonableStdDev <= 0.0001f)
            maxReasonableStdDev = 0.0001f;

        return 1f - Mathf.Clamp01(stdDev / maxReasonableStdDev);
    }

    private float CalculateContinuityScore(List<PointData> points)
    {
        if (points.Count < 2)
            return 0f;

        int good = 0;
        int total = 0;

        for (int i = 1; i < points.Count; i++)
        {
            float delta = Mathf.Abs(Mathf.DeltaAngle(points[i - 1].angle, points[i].angle));
            total++;

            if (delta <= maxGapDegreesForContinuousStroke)
                good++;
        }

        if (total == 0)
            return 0f;

        return (float)good / total;
    }

    private float CalculateOvertracePenalty(List<PointData> points)
    {
        int[] bucketHits = new int[angleBuckets];
        int validHits = 0;

        for (int i = 0; i < points.Count; i++)
        {
            int bucket = Mathf.Clamp(
                Mathf.FloorToInt(points[i].angle / 360f * angleBuckets),
                0,
                angleBuckets - 1
            );

            bucketHits[bucket]++;
            validHits++;
        }

        if (validHits == 0)
            return 0f;

        int repeatedHits = 0;
        for (int i = 0; i < bucketHits.Length; i++)
        {
            if (bucketHits[i] > 1)
                repeatedHits += bucketHits[i] - 1;
        }

        float repeatRatio = (float)repeatedHits / validHits;

        return Mathf.Clamp01(repeatRatio * 1.25f);
    }

    private float GetDominantSignedProgress(List<PointData> points)
    {
        float positive = 0f;
        float negative = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            float delta = Mathf.DeltaAngle(points[i - 1].angle, points[i].angle);

            if (Mathf.Abs(delta) < minProgressDegrees)
                continue;

            if (Mathf.Abs(delta) > largeJumpDegrees)
                continue;

            if (delta > 0f)
                positive += delta;
            else
                negative += -delta;
        }

        if (positive >= negative)
            return positive;

        return -negative;
    }

    private float RadiusErrorToScore(float error)
    {
        if (error <= perfectRadiusError)
            return 1f;

        if (error >= maxRadiusError)
            return 0f;

        return Mathf.InverseLerp(maxRadiusError, perfectRadiusError, error);
    }

    private void ResetScores()
    {
        LastRadialScore = 0f;
        LastCoverageScore = 0f;
        LastSweepScore = 0f;
        LastDirectionScore = 0f;
        LastConsistencyScore = 0f;
        LastContinuityScore = 0f;
        LastFinalScore = 0f;
    }

    private readonly struct CircleFrame
    {
        public readonly Vector3 center;
        public readonly Vector3 right;
        public readonly Vector3 up;
        public readonly float radius;

        public CircleFrame(Vector3 center, Vector3 right, Vector3 up, float radius)
        {
            this.center = center;
            this.right = right;
            this.up = up;
            this.radius = radius;
        }
    }

    private readonly struct PointData
    {
        public readonly Vector3 worldPoint;
        public readonly float x;
        public readonly float y;
        public readonly float radius;
        public readonly float angle;

        public PointData(Vector3 worldPoint, float x, float y, float radius, float angle)
        {
            this.worldPoint = worldPoint;
            this.x = x;
            this.y = y;
            this.radius = radius;
            this.angle = angle;
        }
    }
}