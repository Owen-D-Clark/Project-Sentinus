
using UnityEngine;
using UnityEngine.XR;

[DefaultExecutionOrder(-100)]
public class VRControllerInput : MonoBehaviour
{
    public static VRControllerInput Instance;

    [Header("Controller Settings")]
    public float deadzone = 0.15f;

    public Vector2 rotationInput;
    public float zoomInput;

    private InputDevice leftController;
    private InputDevice rightController;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        rotationInput = Vector2.zero;
        zoomInput = 0f;

        if (!leftController.isValid)
        {
            leftController = InputDevices.GetDeviceAtXRNode(
                XRNode.LeftHand);
        }

        if (!rightController.isValid)
        {
            rightController = InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand);
        }

        // Right joystick - camera rotation
        if (rightController.TryGetFeatureValue(
            CommonUsages.primary2DAxis,
            out Vector2 rightStick))
        {
            rotationInput = ApplyDeadzone(rightStick);
        }

        // Left joystick - camera zoom
        if (leftController.TryGetFeatureValue(
            CommonUsages.primary2DAxis,
            out Vector2 leftStick))
        {
            zoomInput = ApplyDeadzone(leftStick).y;
        }
    }

    private Vector2 ApplyDeadzone(Vector2 input)
    {
        if (input.magnitude < deadzone)
            return Vector2.zero;

        return input;
    }

    void OnDisable()
    {
        rotationInput = Vector2.zero;
        zoomInput = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
