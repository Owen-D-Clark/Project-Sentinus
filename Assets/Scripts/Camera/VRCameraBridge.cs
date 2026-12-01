
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

[DefaultExecutionOrder(1000)]
public class VRCameraBridge : MonoBehaviour
{
    [Header("Camera References")]
    public Camera desktopCamera;
    public Camera vrCamera;
    public Transform xrOrigin;

    [Header("Audio")]
    public AudioListener desktopAudioListener;
    public AudioListener vrAudioListener;

    [Header("VR Settings")]
    public bool enableVR = true;
    public bool followPosition = true;
    public bool followRotation = true;

    private bool vrActive = false;

    void Start()
    {
        SetVRMode(enableVR);
    }

    void LateUpdate()
    {
        if (!vrActive)
            return;

        if (desktopCamera == null || xrOrigin == null)
            return;

        // Follow the existing camera's base position
        if (followPosition)
        {
            xrOrigin.position =
                desktopCamera.transform.position;
        }

        // Follow the existing camera's base orientation
        if (followRotation)
        {
            xrOrigin.rotation =
                desktopCamera.transform.rotation;
        }
    }

    public void SetVRMode(bool enabled)
    {
        if (desktopCamera == null ||
            vrCamera == null ||
            xrOrigin == null)
        {
            Debug.LogError(
                "VR Camera Bridge: Missing references."
            );

            return;
        }

        // Check whether an XR display is running
        bool xrAvailable = XRSettings.isDeviceActive;

        vrActive = enabled && xrAvailable;

        // Switch rendering cameras only.
        // Existing camera scripts remain active.
        desktopCamera.enabled = !vrActive;
        vrCamera.enabled = vrActive;

        if (desktopAudioListener != null)
            desktopAudioListener.enabled = !vrActive;

        if (vrAudioListener != null)
            vrAudioListener.enabled = vrActive;

        if (vrActive)
        {
            xrOrigin.SetPositionAndRotation(
                desktopCamera.transform.position,
                desktopCamera.transform.rotation
            );

            vrCamera.stereoTargetEye =
                StereoTargetEyeMask.Both;
        }

        Debug.Log(
            vrActive
                ? "Sentinus VR View Enabled"
                : "Sentinus Desktop View Enabled"
        );
    }

    public void ToggleVR()
    {
        SetVRMode(!vrActive);
    }

    public bool IsVRActive()
    {
        return vrActive;
    }

    public void SetReferenceCamera(Camera newCamera)
    {
        if (newCamera == null || newCamera == vrCamera)
            return;

        if (desktopCamera != null)
            desktopCamera.enabled = false;

        desktopCamera = newCamera;

        desktopAudioListener =
            newCamera.GetComponent<AudioListener>();

        SetVRMode(vrActive);
    }

    public void RecenterVR()
    {
        if (!vrActive)
            return;

        if (XRGeneralSettings.Instance == null ||
            XRGeneralSettings.Instance.Manager == null)
            return;

        var loader =
            XRGeneralSettings.Instance.Manager.activeLoader;

        if (loader == null)
            return;

        XRInputSubsystem inputSubsystem =
            loader.GetLoadedSubsystem<XRInputSubsystem>();

        if (inputSubsystem != null)
        {
            if (!inputSubsystem.TryRecenter())
            {
                Debug.LogWarning(
                    "XR runtime did not support recentering."
                );
            }
        }
    }
}
