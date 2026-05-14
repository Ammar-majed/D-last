using UnityEngine;

public class HeadFollower : MonoBehaviour
{
    public Transform headTarget;
    public Transform headBone;

    public Vector3 positionOffset;
    public Vector3 rotationOffset;

    void LateUpdate()
    {
        if (headTarget == null || headBone == null) return;

        headBone.position = headTarget.position + headTarget.TransformVector(positionOffset);
        headBone.rotation = headTarget.rotation * Quaternion.Euler(rotationOffset);
    }
}