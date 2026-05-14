using UnityEngine;
using UnityEngine.InputSystem;

public class VRMuteInput : MonoBehaviour
{
    public InputActionProperty muteAction;
    private bool muted;

    void OnEnable()
    {
        muteAction.action.Enable();
    }

    void OnDisable()
    {
        muteAction.action.Disable();
    }

    void Update()
    {
        if (muteAction.action.WasPressedThisFrame())
        {
            muted = !muted;
            AudioListener.volume = muted ? 0f : 1f;
        }
    }
}