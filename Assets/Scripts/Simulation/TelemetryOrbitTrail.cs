using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(LineRenderer))]
public class TelemetryOrbitTrail : MonoBehaviour
{
    [Header("References")]
    public TelemetryController telemetry;
    public TMP_Text buttonText;

    [Header("Trail Settings")]
    public bool visible = true;
    [Min(2)] public int maxPoints = 1200;

    private LineRenderer line;

    private readonly List<Vector3> points =
        new List<Vector3>();

    void Awake()
    {
        line = GetComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.loop = false;

        UpdateButtonText();
    }

    void LateUpdate()
    {
        if (line == null)
            return;

        line.enabled = visible && telemetry != null;

        if (!line.enabled)
            return;

        telemetry.GetOrbitTrailPositions(
            points, Mathf.Max(2, maxPoints));

        line.positionCount =
            points.Count >= 2 ? points.Count : 0;

        for (int i = 0; i < line.positionCount; i++)
        {
            line.SetPosition(i, points[i]);
        }
    }

    public void ToggleTrail()
    {
        SetVisible(!visible);
    }

    public void SetVisible(bool value)
    {
        visible = value;

        UpdateButtonText();
    }

    private void UpdateButtonText()
    {
        if (buttonText == null)
            return;

        buttonText.text = visible
            ? "Orbit Trail: ON"
            : "Orbit Trail: OFF";
    }

    void OnDisable()
    {
        if (line != null)
            line.enabled = false;
    }
}