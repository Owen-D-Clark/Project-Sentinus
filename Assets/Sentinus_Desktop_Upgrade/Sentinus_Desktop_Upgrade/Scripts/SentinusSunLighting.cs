using UnityEngine;
using TMPro;

// Attach to an empty root GameObject. Light's source direction comes from
// telemetry sun.dir_eci. This is a directional light, not a point light.
public class SentinusSunLighting : MonoBehaviour
{
    public TelemetryController telemetry;
    public Light sunLight;
    public TMP_Text sunlightText; // optional existing/new TMP label
    [Min(0)] public float fullSunIntensity = 1.25f;
    [Min(0)] public float eclipseIntensity = 0f;
    public bool useSunFraction = true;
    public bool showDebugRays = false;

    void LateUpdate()
    {
        if (telemetry == null || telemetry.CurrentState == null ||
            telemetry.CurrentState.telemetry == null ||
            telemetry.CurrentState.telemetry.sun == null) return;
        SunData sun = telemetry.CurrentState.telemetry.sun;
        if (sun.dir_eci == null || sun.dir_eci.Length != 3) return;
        Vector3 toSun = TelemetryCoordinates.EciVectorToUnity(sun.dir_eci);
        if (toSun.sqrMagnitude < 0.00001f) return;
        toSun.Normalize();
        // Unity directional light emits along transform.forward, toward Earth.
        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.LookRotation(-toSun, Vector3.up);
            float fraction = useSunFraction ? Mathf.Clamp01(sun.sun_fraction) :
                (sun.in_eclipse ? 0f : 1f);
            sunLight.intensity = Mathf.Lerp(eclipseIntensity, fullSunIntensity, fraction);
        }
        if (sunlightText != null)
        {
            sunlightText.text = sun.in_eclipse
                ? "SUN: ECLIPSE"
                : "SUN: LIT (" + Mathf.RoundToInt(Mathf.Clamp01(sun.sun_fraction) * 100f) + "%)";
        }
        if (showDebugRays && telemetry.satellite != null)
            Debug.DrawRay(telemetry.satellite.position, toSun * 1.5f, Color.yellow);
    }
}
