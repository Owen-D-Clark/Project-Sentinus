
using UnityEngine;

public class SatelliteDeploymentController : MonoBehaviour
{
    [Header("Telemetry")]
    public TelemetryController telemetryController;

    [Header("Satellite Parts")]
    public GameObject solarWingPY;
    public GameObject solarWingMY;
    public GameObject antenna;

    [Header("Testing Only")]
    public bool manualPreview = false;
    public bool previewWingPY = false;
    public bool previewWingMY = false;
    public bool previewAntenna = false;

    private bool lastPY;
    private bool lastMY;
    private bool lastAntenna;
    private bool initialized = false;

    void LateUpdate()
    {
        if (manualPreview)
        {
            ApplyDeployment(
                previewWingPY,
                previewWingMY,
                previewAntenna
            );
            return;
        }

        if (telemetryController == null)
        {
            ApplyDeployment(false, false, false);
            return;
        }

        SpacecraftState state =
            telemetryController.CurrentState;

        if (state == null ||
            state.telemetry == null ||
            state.telemetry.deploy == null)
        {
            ApplyDeployment(false, false, false);
            return;
        }

        DeploymentData deploy = state.telemetry.deploy;

        // A positive deployment fraction means
        // the wing has begun deployment.
        bool wingPY = IsWingVisible(deploy.wing_py);
        bool wingMY = IsWingVisible(deploy.wing_my);

        bool antennaVisible =
            deploy.antenna != null &&
            (deploy.antenna.deployed ||
             deploy.antenna.state == "DEPLOYED");

        ApplyDeployment(
            wingPY,
            wingMY,
            antennaVisible
        );
    }

    private bool IsWingVisible(DeploymentPart wing)
    {
        if (wing == null)
            return false;

        return wing.fraction > 0f ||
            wing.state == "DEPLOYED";
    }

    private void ApplyDeployment(
        bool wingPY,
        bool wingMY,
        bool antennaVisible)
    {
        if (!initialized ||
            wingPY != lastPY ||
            wingMY != lastMY ||
            antennaVisible != lastAntenna)
        {
            if (solarWingPY != null)
                solarWingPY.SetActive(wingPY);

            if (solarWingMY != null)
                solarWingMY.SetActive(wingMY);

            if (antenna != null)
                antenna.SetActive(antennaVisible);

            lastPY = wingPY;
            lastMY = wingMY;
            lastAntenna = antennaVisible;

            initialized = true;
        }
    }
}
