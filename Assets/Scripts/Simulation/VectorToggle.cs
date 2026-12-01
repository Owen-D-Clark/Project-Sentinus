
using UnityEngine;
using TMPro;

[RequireComponent(typeof(LineRenderer))]
public class LineProjectorTest : MonoBehaviour
{
    [Header("References")]
    public Transform earth;
    public Transform satellite;
    public OrbitCamera orbitCamera;
    public Transform sunPoint;

    [Header("Button Label")]
    public TMP_Text buttonText;

    [Header("Settings")]
    public float earthRadius = 5f;
    public bool locatorEnabled = false;
    public float lineWidth = 0.025f;

    private LineRenderer beam;
    private LineRenderer beam2;

    void Awake()
    {
        // Get the existing LineRenderer
        beam = GetComponent<LineRenderer>();

        // Create a child GameObject for the Sun vector
        GameObject secondVector = new GameObject("Sun Vector");
        secondVector.transform.SetParent(transform, false);

        // Add a second LineRenderer to the child
        beam2 = secondVector.AddComponent<LineRenderer>();

        // Set up the first vector (Earth to Satellite)
        ConfigureLine(beam, Color.magenta);

        // Set up the second vector (Satellite to Sun)
        ConfigureLine(beam2, Color.orange);
    }

    void Start()
    {
        UpdateButton();
    }

    void LateUpdate()
    {
        // Make sure all required objects exist
        if (earth == null || satellite == null || sunPoint == null)
        {
            beam.enabled = false;
            beam2.enabled = false;
            return;
        }

        // Enable or disable both vectors
        beam.enabled = locatorEnabled;
        beam2.enabled = locatorEnabled;

        if (!locatorEnabled)
        {
            return;
        }

        // =====================================
        // VECTOR 1: EARTH TO SATELLITE
        // =====================================

        beam.SetPosition(0, earth.position);
        beam.SetPosition(1, satellite.position);

        // =====================================
        // VECTOR 2: SATELLITE TO SUN
        // =====================================

        beam2.SetPosition(0, satellite.position);
        beam2.SetPosition(1, sunPoint.position);
    }
    // =====================================
    // LINE RENDERER CONFIGURATION
    // =====================================

    private void ConfigureLine(LineRenderer line, Color color)
    {
        line.positionCount = 2;
        line.useWorldSpace = true;

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.startColor = color;
        line.endColor = color;

        line.numCapVertices = 4;

        // Use a material that supports line colors
        Shader shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            line.material = new Material(shader);
        }

        line.enabled = locatorEnabled;
    }

    // =====================================
    // TOGGLE BUTTON
    // =====================================

    public void ToggleVector()
    {
        locatorEnabled = !locatorEnabled;
        UpdateButton();
    }

    // =====================================
    // UPDATE BUTTON TEXT
    // =====================================

    private void UpdateButton()
    {
        if (buttonText != null)
        {
            buttonText.text = locatorEnabled
                ? "VECTOR: ON"
                : "VECTOR: OFF";
        }
    }

    // =====================================
    // CLEANUP
    // =====================================

    void OnDestroy()
    {
        if (beam != null && beam.material != null)
        {
            Destroy(beam.material);
        }

        if (beam2 != null && beam2.material != null)
        {
            Destroy(beam2.material);
        }
    }
}
