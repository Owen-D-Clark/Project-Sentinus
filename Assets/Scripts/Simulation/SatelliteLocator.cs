
using UnityEngine;
using TMPro;

[RequireComponent(typeof(LineRenderer))]
public class SatelliteLocator : MonoBehaviour
{
    [Header("References")]
    public Transform earth;
    public Transform satellite;
    public OrbitCamera orbitCamera;

    [Header("Button Label")]
    public TMP_Text buttonText;

    [Header("Settings")]
    public float earthRadius = 5f;
    public bool locatorEnabled = false;

    private LineRenderer beam;

    
void Awake()
{
    beam = GetComponent<LineRenderer>();

    beam.positionCount = 2;
    beam.useWorldSpace = true;

    // Configure beam appearance.
    beam.startWidth = 0.3f;
    beam.endWidth = 0.15f;

    beam.startColor = Color.cyan;
    beam.endColor = Color.cyan;
}


    void Start()
    {
        UpdateButton();
    }

    void LateUpdate()
    {
        if (earth == null || satellite == null)
        {
            beam.enabled = false;
            return;
        }

        // Only show locator in Earth View.
        bool earthView = orbitCamera == null ||
            !orbitCamera.IsFollowingSatellite();

        beam.enabled = locatorEnabled && earthView;

        if (!beam.enabled)
            return;

        Vector3 direction =
            (satellite.position - earth.position).normalized;

        // Start beam at Earth's surface.
        Vector3 surfacePoint =
            earth.position + direction * earthRadius;

        // End beam at the actual satellite position.
        Vector3 satellitePoint = satellite.position;

        beam.SetPosition(0, surfacePoint);
        beam.SetPosition(1, satellitePoint);
    }

    public void ToggleLocator()
    {
        locatorEnabled = !locatorEnabled;
        UpdateButton();
    }

    private void UpdateButton()
    {
        if (buttonText != null)
        {
            buttonText.text = locatorEnabled
                ? "LOCATOR: ON"
                : "LOCATOR: OFF";
        }
    }
}
