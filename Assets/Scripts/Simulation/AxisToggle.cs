
using UnityEngine;
using TMPro;

[RequireComponent(typeof(LineRenderer))]
public class AxisToggle : MonoBehaviour
{
    [Header("References")]
    public Transform earth;
    public Transform satellite;
    public Transform satelliteCamera;
    public OrbitCamera orbitCamera;

    [Header("Button Labels")]
    public TMP_Text buttonText;
    public TMP_Text earthButtonText;
    public TMP_Text satelliteButtonText;

    [Header("Earth Axis Settings")]
    public bool locatorEnabled = false;
    public float lineWidth = 0.25f;
    public float axisLength = 8f;

    [Range(-180f, 180f)]
    public float greenwichOffset = 0f;

    [Header("Satellite Axis Settings")]
    public bool satelliteAxisEnabled = false;
    public float satelliteLineWidth = 0.025f;
    public float satelliteAxisLength = 1.5f;

    [Header("Satellite Orientation")]
    public Vector3 localFlightDirection = Vector3.forward;
    public Vector3 localCameraDirection = Vector3.down;

    [Header("Rendering")]
    public Material axisMaterialOverride;

    private LineRenderer beamX;
    private LineRenderer beamY;
    private LineRenderer beamZ;

    private LineRenderer satelliteX;
    private LineRenderer satelliteY;
    private LineRenderer satelliteZ;

    private Material axisMaterial;
    private bool ownsMaterial;

    void Awake()
    {
        // Create shared material
        if (axisMaterialOverride != null)
        {
            axisMaterial = axisMaterialOverride;
        }
        else
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                axisMaterial = new Material(shader);
                ownsMaterial = true;
            }
        }

        // Earth axes
        beamX = GetComponent<LineRenderer>();
        ConfigureLine(beamX, Color.red);

        beamY = CreateLine("Earth Y Axis", Color.green);
        beamZ = CreateLine("Earth Z Axis", Color.blue);

        // Satellite axes
        satelliteX = CreateLine("Satellite X Axis", Color.red);
        satelliteY = CreateLine("Satellite Y Axis", Color.green);
        satelliteZ = CreateLine("Satellite Z Axis", Color.blue);
    }

    void Start()
    {
        UpdateButton();
    }

    void LateUpdate()
    {
        UpdateEarthAxes();
        UpdateSatelliteAxes();
    }

    private void UpdateEarthAxes()
    {
        bool visible = locatorEnabled && earth != null;

        beamX.enabled = visible;
        beamY.enabled = visible;
        beamZ.enabled = visible;

        if (!visible)
            return;

        Quaternion alignment = Quaternion.AngleAxis(
            greenwichOffset,
            Vector3.up
        );

        // Earth-fixed local directions
        Vector3 localX = alignment * Vector3.right;
        Vector3 localY = alignment * Vector3.forward;
        Vector3 localZ = Vector3.up;

        // Convert to world space
        Vector3 directionX = earth.TransformDirection(localX);
        Vector3 directionY = earth.TransformDirection(localY);
        Vector3 directionZ = earth.TransformDirection(localZ);

        Vector3 center = earth.position;

        DrawAxis(beamX, center, directionX,
            axisLength, lineWidth);

        DrawAxis(beamY, center, directionY,
            axisLength, lineWidth);

        DrawAxis(beamZ, center, directionZ,
            axisLength, lineWidth);
    }

    private void UpdateSatelliteAxes()
{
    bool visible = satelliteAxisEnabled && satellite != null;

    satelliteX.enabled = visible;
    satelliteY.enabled = visible;
    satelliteZ.enabled = visible;

    if (!visible)
        return;

    Vector3 center = satellite.position;

    // Z: Opposite the physical camera mounting direction
    Vector3 directionZ = satellite.TransformDirection(
        localCameraDirection
    ).normalized;

    // X: Satellite's nominal forward flight direction
    Vector3 directionX = satellite.TransformDirection(
        -localFlightDirection
    ).normalized;

    // Ensure X and Z are perpendicular
    directionX = Vector3.ProjectOnPlane(
        directionX, directionZ
    ).normalized;

    if (directionX.sqrMagnitude < 0.000001f ||
        directionZ.sqrMagnitude < 0.000001f)
    {
        HideSatelliteAxes();
        return;
    }

    // Y: Completes the right-handed physical triad
    // Accounting for Unity's left-handed coordinates
    Vector3 directionY = Vector3.Cross(
        directionX, directionZ
    ).normalized;

    DrawAxis(satelliteX, center, directionX,
        satelliteAxisLength, satelliteLineWidth);

    DrawAxis(satelliteY, center, directionY,
        satelliteAxisLength, satelliteLineWidth);

    DrawAxis(satelliteZ, center, directionZ,
        satelliteAxisLength, satelliteLineWidth);
}

    private void HideSatelliteAxes()
    {
        satelliteX.enabled = false;
        satelliteY.enabled = false;
        satelliteZ.enabled = false;
    }

    private LineRenderer CreateLine(string objectName, Color color)
    {
        GameObject lineObject = new GameObject(objectName);

        lineObject.transform.SetParent(transform, false);
        lineObject.layer = gameObject.layer;

        LineRenderer line =
            lineObject.AddComponent<LineRenderer>();

        ConfigureLine(line, color);

        return line;
    }

    private void ConfigureLine(LineRenderer line, Color color)
    {
        line.positionCount = 2;
        line.useWorldSpace = true;

        // Line faces whichever camera is rendering it
        line.alignment = LineAlignment.View;

        line.startColor = color;
        line.endColor = color;

        line.numCapVertices = 4;

        line.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        line.receiveShadows = false;

        if (axisMaterial != null)
        {
            line.sharedMaterial = axisMaterial;
        }

        line.enabled = false;
    }

    private void DrawAxis(
        LineRenderer line,
        Vector3 center,
        Vector3 direction,
        float length,
        float width)
    {
        line.startWidth = width;
        line.endWidth = width;

        line.SetPosition(0, center);

        line.SetPosition(
            1,
            center + direction.normalized * length
        );
    }

    // Toggle both coordinate systems
    public void ToggleAxis()
    {
        bool enableBoth = !(locatorEnabled && satelliteAxisEnabled);

        locatorEnabled = enableBoth;
        satelliteAxisEnabled = enableBoth;

        UpdateButton();
    }

    // Toggle Earth axes independently
    public void ToggleEarthAxis()
    {
        locatorEnabled = !locatorEnabled;
        UpdateButton();
    }

    // Toggle satellite axes independently
    public void ToggleSatelliteAxis()
    {
        satelliteAxisEnabled = !satelliteAxisEnabled;
        UpdateButton();
    }

    private void UpdateButton()
    {
        if (buttonText != null)
        {
            if (locatorEnabled && satelliteAxisEnabled)
                buttonText.text = "AXIS: ON";

            else if (locatorEnabled || satelliteAxisEnabled)
                buttonText.text = "AXIS: PARTIAL";

            else
                buttonText.text = "AXIS: OFF";
        }

        if (earthButtonText != null)
        {
            earthButtonText.text = locatorEnabled
                ? "AXIS: ON"
                : "AXIS: OFF";
        }

        if (satelliteButtonText != null)
        {
            satelliteButtonText.text = satelliteAxisEnabled
                ? "AXIS: ON"
                : "AXIS: OFF";
        }
    }

    void OnDestroy()
    {
        if (ownsMaterial && axisMaterial != null)
        {
            Destroy(axisMaterial);
        }
    }
}
