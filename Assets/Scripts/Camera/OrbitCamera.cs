
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class OrbitCamera : MonoBehaviour
{
    [Header("Objects")]
    public Transform earth;
    public Transform satellite;
    public Transform satelliteModel;

    [Header("Camera Controls")]
    public float rotationSpeed = 4f;
    public float zoomSpeed = 5f;
    public float smoothness = 8f;

    [Header("VR Camera Controls")]
    public bool enableVRControls = true;
    public float vrRotationSpeed = 35f;
    public float vrZoomSpeed = 1.5f;
    public bool invertVRVertical = false;
    public bool invertVRHorizontal = false;
    public bool invertVRZoom = false;

    [Header("Earth View")]
    public float earthDistance = 20f;
    public float earthMinDistance = 7f;
    public float earthMaxDistance = 60f;

    [Header("Satellite View")]
    public float satelliteDistance = 0.30f;
    public float satelliteMinDistance = 0.14f;
    public float satelliteMaxDistance = 2.5f;

    private Camera cam;
    private Transform target;

    private float distance;
    private float yaw;
    private float pitch;

    private bool followingSatellite = false;
    private bool snapNextFrame = true;

    private float earthYaw = 30f;
    private float earthPitch = 20f;
    private float satelliteYaw = 0f;
    private float satellitePitch = 0f;

    // Continuous satellite camera reference frame.
    private Quaternion satelliteBaseRotation =
        Quaternion.identity;

    private Vector3 previousOutward;
    private bool satelliteFrameInitialized = false;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        SetEarthView();
    }

    void Update()
    {
        // Desktop camera switching
        if (Input.GetKeyDown(KeyCode.Alpha1))
            SetEarthView();

        if (Input.GetKeyDown(KeyCode.Alpha2))
            SetSatelliteView();

        HandleMouseInput();

        if (enableVRControls)
            HandleVRInput();

        // Apply limits after processing both input systems
        pitch = Mathf.Clamp(pitch, -85f, 85f);

        distance = followingSatellite
            ? Mathf.Clamp(
                distance,
                satelliteMinDistance,
                satelliteMaxDistance)
            : Mathf.Clamp(
                distance,
                earthMinDistance,
                earthMaxDistance);
    }

    private void HandleMouseInput()
    {
        // Existing right-click mouse rotation
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X")
                * rotationSpeed;

            pitch -= Input.GetAxis("Mouse Y")
                * rotationSpeed;
        }

        // Existing mouse scroll zoom
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (Mathf.Abs(scroll) > 0.0001f)
        {
            distance *= Mathf.Exp(
                -scroll * zoomSpeed
            );
        }
    }

    private void HandleVRInput()
    {
        if (VRControllerInput.Instance == null)
            return;

        // Unscaled time keeps camera controls functional
        // when simulation playback is paused.
        float dt = Time.unscaledDeltaTime;

        // RIGHT JOYSTICK: Camera rotation
        Vector2 stick =
            VRControllerInput.Instance.rotationInput;

        if (invertVRHorizontal)
            stick.x = -stick.x;

        if (invertVRVertical)
            stick.y = -stick.y;

        yaw += stick.x * vrRotationSpeed * dt;
        pitch -= stick.y * vrRotationSpeed * dt;

        // LEFT JOYSTICK: Camera zoom
        float zoom =
            VRControllerInput.Instance.zoomInput;

        if (invertVRZoom)
            zoom = -zoom;

        if (Mathf.Abs(zoom) > 0.0001f)
        {
            // Exponential zoom works at both Earth
            // and satellite distance scales.
            distance *= Mathf.Exp(
                -zoom * vrZoomSpeed * dt
            );
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Quaternion rotation;

        if (followingSatellite)
        {
            Vector3 outward =
                satellite.position - earth.position;

            if (outward.sqrMagnitude > 0.000001f)
            {
                outward.Normalize();

                if (!satelliteFrameInitialized)
                {
                    // Establish a stable reference once.
                    Vector3 referenceUp = Vector3.up;

                    if (Mathf.Abs(Vector3.Dot(
                        outward, referenceUp)) > 0.99f)
                    {
                        referenceUp = Vector3.forward;
                    }

                    satelliteBaseRotation =
                        Quaternion.LookRotation(
                            -outward, referenceUp);

                    previousOutward = outward;
                    satelliteFrameInitialized = true;
                }
                else
                {
                    // Carry the reference frame continuously
                    // instead of switching axes at the poles.
                    Quaternion delta =
                        Quaternion.FromToRotation(
                            previousOutward, outward);

                    satelliteBaseRotation =
                        delta * satelliteBaseRotation;

                    previousOutward = outward;
                }
            }

            // Apply mouse and joystick viewing angles
            rotation = satelliteBaseRotation *
                Quaternion.Euler(pitch, yaw, 0f);
        }
        else
        {
            rotation =
                Quaternion.Euler(pitch, yaw, 0f);
        }

        Vector3 desiredPosition =
            target.position -
            rotation * Vector3.forward * distance;

        if (followingSatellite || snapNextFrame)
        {
            // Exact position following in Satellite View
            transform.position = desiredPosition;
        }
        else
        {
            // Unscaled time keeps camera movement
            // independent of simulation playback speed.
            float factor = 1f -
                Mathf.Exp(
                    -smoothness * Time.unscaledDeltaTime
                );

            transform.position = Vector3.Lerp(
                transform.position,
                desiredPosition,
                factor
            );
        }

        snapNextFrame = false;

        transform.rotation = rotation;
    }

    public void SetEarthView()
    {
        if (earth == null)
            return;

        if (followingSatellite)
        {
            satelliteYaw = yaw;
            satellitePitch = pitch;
        }

        target = earth;
        followingSatellite = false;

        yaw = earthYaw;
        pitch = earthPitch;

        distance = earthDistance;
        snapNextFrame = true;

        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
    }

    public void SetSatelliteView()
    {
        if (satellite == null || earth == null)
            return;

        if (!followingSatellite)
        {
            earthYaw = yaw;
            earthPitch = pitch;
        }

        target = satellite;
        followingSatellite = true;

        yaw = satelliteYaw;
        pitch = satellitePitch;

        distance = satelliteDistance;
        snapNextFrame = true;

        // Rebuild the continuous orbital reference
        // when entering Satellite View.
        satelliteFrameInitialized = false;

        cam.nearClipPlane = 0.005f;
        cam.farClipPlane = 200f;
    }

    public bool IsFollowingSatellite()
    {
        return followingSatellite;
    }
}
