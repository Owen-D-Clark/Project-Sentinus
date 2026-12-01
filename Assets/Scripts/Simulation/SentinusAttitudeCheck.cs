using UnityEngine;
using TMPro;

// Verifies rendered body +Z (Unity local +Y) against the Earth direction.
// The source also reports earth.dir_body which should be close to body +Z
// during a nominal nadir-pointing phase.
public class SentinusAttitudeCheck : MonoBehaviour
{
    public TelemetryController telemetry;
    public TMP_Text attitudeText;  // optional
    public bool drawBodyAxes;
    public float axisLength = 0.18f;
    public float nadirToleranceDeg = 5f;
    public bool logLargeErrors = false;
    private int lastLoggedSecond = -1;

    void LateUpdate()
    {
        if (telemetry == null || telemetry.CurrentState == null ||
            telemetry.satellite == null || telemetry.earth == null) return;

        Vector3 toEarth = telemetry.earth.position - telemetry.satellite.position;
        if (toEarth.sqrMagnitude < .0000001f) return;
        toEarth.Normalize();
        // Body +X -> Unity +X; +Y -> Unity +Z; +Z -> Unity +Y.
        Vector3 renderedNadir = telemetry.satellite.up;
        float error = Vector3.Angle(renderedNadir, toEarth);

        TelemetryFrame frame = telemetry.CurrentState.telemetry;
        string mode = frame != null && frame.attitude != null ? frame.attitude.aocs_mode : "UNKNOWN";
        string label = frame != null && frame.attitude != null ? frame.attitude.pointing : "UNKNOWN";
        bool shouldTrackNadir = mode == "NOMINAL" && label == "NADIR";
        bool pass = error <= nadirToleranceDeg;
        if (attitudeText != null)
            attitudeText.text = "AOCS: " + mode + " | POINTING: " + label + "\n" +
                "+Z to Earth: " + error.ToString("F2") + " deg " +
                (shouldTrackNadir ? (pass ? "[OK]" : "[CHECK]") : "[non-nadir/transition]");

        if (drawBodyAxes)
        {
            Vector3 p = telemetry.satellite.position;
            Debug.DrawRay(p, telemetry.satellite.right * axisLength, Color.red);
            Debug.DrawRay(p, telemetry.satellite.forward * axisLength, Color.green);
            Debug.DrawRay(p, telemetry.satellite.up * axisLength, Color.blue);
        }
        if (logLargeErrors && shouldTrackNadir && !pass)
        {
            int second = Mathf.FloorToInt(telemetry.CurrentState.missionElapsedTime);
            if (second != lastLoggedSecond && second % 30 == 0)
            {
                lastLoggedSecond = second;
                Debug.LogWarning("[SENTINUS] Nadir alignment test FAIL at MET " + second + ": " + error.ToString("F2") + " deg. Inspect body axes / mesh orientation.");
            }
        }
    }
}
