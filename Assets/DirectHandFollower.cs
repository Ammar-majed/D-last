using UnityEngine;

public class DirectHandFollower : MonoBehaviour
{
    [Header("Targets")]
    public Transform leftHandTarget;
    public Transform rightHandTarget;

    [Header("Avatar Bones")]
    public Transform leftHandBone;
    public Transform rightHandBone;

    [Header("Offsets")]
    public Vector3 leftPositionOffset;
    public Vector3 rightPositionOffset;
    public Vector3 leftRotationOffset;
    public Vector3 rightRotationOffset;

    void LateUpdate()
    {
        if (leftHandTarget != null && leftHandBone != null)
        {
            leftHandBone.position = leftHandTarget.position + leftHandTarget.TransformVector(leftPositionOffset);
            leftHandBone.rotation = leftHandTarget.rotation * Quaternion.Euler(leftRotationOffset);
        }

        if (rightHandTarget != null && rightHandBone != null)
        {
            rightHandBone.position = rightHandTarget.position + rightHandTarget.TransformVector(rightPositionOffset);
            rightHandBone.rotation = rightHandTarget.rotation * Quaternion.Euler(rightRotationOffset);
        }
    }
}