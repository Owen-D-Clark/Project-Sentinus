using UnityEngine;
using TMPro;

public class SentinusAppendages : MonoBehaviour
{
    [Header("References")]
    public TelemetryController telemetry;
    public GameObject solarWingPY;
    public GameObject solarWingMY;
    public GameObject antenna;
    public TMP_Text deploymentText;

    [Header("Wing Deployment")]
    public bool fractionControlsWingExtension = true;
    public float deploymentAngle = 90f;

    // Rotation axes relative to each wing's parent.
    public Vector3 pyRotationAxis = Vector3.right;
    public Vector3 myRotationAxis = Vector3.right;

    public bool invertPYRotation = false;
    public bool invertMYRotation = true;

    [Header("Antenna Display")]
    public bool showJammedAntenna = true;
    public Color jammedColor = Color.red;

    // Original retracted transforms.
    private Quaternion pyDefaultRotation;
    private Quaternion myDefaultRotation;

    private Vector3 pyDefaultPosition;
    private Vector3 myDefaultPosition;

    private Vector3 pyDefaultScale;
    private Vector3 myDefaultScale;

    private Renderer antennaRenderer;
    private Material antennaMaterial;
    private Color antennaNormalColor;

    private bool cached;

    void Awake()
    {
        if (solarWingPY != null)
        {
            solarWingPY.SetActive(true);

            pyDefaultRotation =
                solarWingPY.transform.localRotation;

            pyDefaultPosition =
                solarWingPY.transform.localPosition;

            pyDefaultScale =
                solarWingPY.transform.localScale;
        }

        if (solarWingMY != null)
        {
            solarWingMY.SetActive(true);

            myDefaultRotation =
                solarWingMY.transform.localRotation;

            myDefaultPosition =
                solarWingMY.transform.localPosition;

            myDefaultScale =
                solarWingMY.transform.localScale;
        }

        if (antenna != null)
        {
            antennaRenderer =
                antenna.GetComponent<Renderer>();

            if (antennaRenderer != null)
            {
                antennaMaterial =
                    antennaRenderer.material;

                antennaNormalColor =
                    antennaMaterial.color;
            }
        }

        cached = true;
    }

    void LateUpdate()
    {
        if (!cached || telemetry == null)
            return;

        DeploymentSnapshot s;

        if (!telemetry.TryGetDeployment(out s))
            return;

        ApplyWing(
            solarWingPY,
            pyDefaultRotation,
            pyDefaultPosition,
            pyDefaultScale,
            pyRotationAxis,
            invertPYRotation,
            s.wingPYFraction,
            s.wingPYState
        );

        ApplyWing(
            solarWingMY,
            myDefaultRotation,
            myDefaultPosition,
            myDefaultScale,
            myRotationAxis,
            invertMYRotation,
            s.wingMYFraction,
            s.wingMYState
        );

        // Existing antenna behaviour.
        bool jammed = string.Equals(
            s.antennaState,
            "JAMMED",
            System.StringComparison.OrdinalIgnoreCase
        );

        if (antenna != null)
        {
            bool visible = jammed
                ? showJammedAntenna
                : s.antennaDeployed ||
                  s.antennaState == "DEPLOYED";

            if (antenna.activeSelf != visible)
                antenna.SetActive(visible);

            if (antennaMaterial != null)
            {
                antennaMaterial.color = jammed
                    ? jammedColor
                    : antennaNormalColor;
            }
        }

        // Existing telemetry text.
        if (deploymentText != null)
        {
            deploymentText.text =
                "+Y WING: " +
                s.wingPYState + " " +
                Mathf.RoundToInt(
                    s.wingPYFraction * 100f
                ) + "%\n" +

                "-Y WING: " +
                s.wingMYState + " " +
                Mathf.RoundToInt(
                    s.wingMYFraction * 100f
                ) + "%\n" +

                "ANTENNA: " +
                s.antennaState +
                (jammed ? "  ! JAMMED !" : "") +

                "\nSADA: " +
                s.sadaAngleDeg.ToString("F1") +
                " deg";
        }
    }

    void ApplyWing(
        GameObject wing,
        Quaternion defaultRotation,
        Vector3 defaultPosition,
        Vector3 defaultScale,
        Vector3 rotationAxis,
        bool invertRotation,
        float fraction,
        string label)
    {
        if (wing == null)
            return;

        // Wings are ALWAYS visible.
        if (!wing.activeSelf)
            wing.SetActive(true);

        fraction = Mathf.Clamp01(fraction);

        bool deployed = string.Equals(
            label,
            "DEPLOYED",
            System.StringComparison.OrdinalIgnoreCase
        );

        // Fully deployed state takes priority.
        if (deployed)
            fraction = 1f;

        // Optional binary deployment.
        if (!fractionControlsWingExtension)
            fraction = deployed ? 1f : 0f;

        float direction = invertRotation ? -1f : 1f;

        float angle =
            deploymentAngle * fraction * direction;

        Quaternion deploymentRotation =
            Quaternion.AngleAxis(
                angle,
                rotationAxis.normalized
            );

        // Preserve the original position and size.
        wing.transform.localPosition = defaultPosition;
        wing.transform.localScale = defaultScale;

        // Rotate relative to the original orientation.
        wing.transform.localRotation =
            deploymentRotation * defaultRotation;
    }

    void OnDestroy()
    {
        if (antennaMaterial != null)
            Destroy(antennaMaterial);
    }
}