
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(LineRenderer))]
public class OrbitTrailController : MonoBehaviour
{
    [Header("References")]
    public TelemetryController telemetryController;
    public OrbitCamera orbitCamera;
    public TMP_Text buttonText;

    [Header("Trail Settings")]
    public bool trailEnabled = false;
    public bool hideInSatelliteView = true;
    public int maxPoints = 1200;
    public float trailWidth = 0.018f;
    public Color trailColor = Color.cyan;

    private LineRenderer trail;

    private readonly List<Vector3> points =
        new List<Vector3>();

    private float previousTime = float.NaN;

    void Awake()
    {
        trail = GetComponent<LineRenderer>();

        trail.useWorldSpace = true;
        trail.loop = false;
        trail.startWidth = trailWidth;
        trail.endWidth = trailWidth;

        trail.startColor = trailColor;
        trail.endColor = trailColor;

        trail.positionCount = 0;
        trail.enabled = false;
    }

    void Start()
    {
        UpdateButtonText();
    }

    void LateUpdate()
    {
        if (telemetryController == null ||
            telemetryController.CurrentState == null)
        {
            trail.enabled = false;
            return;
        }

        bool satelliteView =
            orbitCamera != null &&
            orbitCamera.IsFollowingSatellite();

        bool visible = trailEnabled &&
            !(hideInSatelliteView && satelliteView);

        trail.enabled = visible;

        if (!visible)
            return;

        float currentTime =
            telemetryController.CurrentState.missionElapsedTime;

        // Rebuild only when mission time changes.
        if (currentTime != previousTime)
        {
            previousTime = currentTime;

            telemetryController.GetOrbitTrailPositions(
                points,
                maxPoints
            );

            trail.positionCount = points.Count;

            if (points.Count > 0)
                trail.SetPositions(points.ToArray());
        }
    }

    public void ToggleTrail()
    {
        trailEnabled = !trailEnabled;
        UpdateButtonText();
    }

    private void UpdateButtonText()
    {
        if (buttonText != null)
        {
            buttonText.text = trailEnabled
                ? "ORBIT TRAIL: ON"
                : "ORBIT TRAIL: OFF";
        }
    }
}
