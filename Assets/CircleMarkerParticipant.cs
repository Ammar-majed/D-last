using UnityEngine;
using BNG;

public class CircleMarkerParticipant : MonoBehaviour
{
    [SerializeField] private Marker marker;
    [SerializeField] private MarkerPathRecorder recorder;

    public Marker Marker => marker;
    public MarkerPathRecorder Recorder => recorder;

    private void Reset()
    {
        if (marker == null)
            marker = GetComponent<Marker>();

        if (recorder == null)
            recorder = GetComponent<MarkerPathRecorder>();
    }
}