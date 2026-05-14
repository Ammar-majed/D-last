using UnityEngine;

public class SimpleBodyFollower : MonoBehaviour
{
    public Transform rigRoot;
    public Transform head;

    public float yOffset = -1.7f; // adjust to match eye height

    void LateUpdate()
    {
        if (rigRoot == null || head == null) return;

        Vector3 p = head.position;

        transform.position = new Vector3(p.x, p.y + yOffset, p.z);

        Vector3 forward = head.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(forward.normalized);
        }
    }
}   