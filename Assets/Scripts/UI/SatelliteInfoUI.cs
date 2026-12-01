
using UnityEngine;
using TMPro;

public class SatelliteInfoUI : MonoBehaviour
{
    public TelemetryController telemetryController;

    public TMP_Text telemetryText;
    public TMP_Text statusText;

    void Update()
    {
        if (telemetryController == null ||
            telemetryText == null)
            return;

        SpacecraftState state =
            telemetryController.CurrentState;

        if (state == null)
        {
            telemetryText.text = "Waiting for telemetry...";
            return;
        }

        TelemetryFrame frame = state.telemetry;

        Vector3 posKm =
            TelemetryCoordinates.EciVectorToUnity(
                frame.orbit.pos_eci_km);

        float alt = frame.orbit.alt_km;

        string eclipse =
            frame.sun.in_eclipse ? "YES" : "NO";

        string contact =
            frame.mission.in_contact ? "YES" : "NO";

        telemetryText.text =
            "MISSION TIME\n" +
            state.missionElapsedTime.ToString("F1") +
            " s\n\n" +

            "ALTITUDE\n" +
            alt.ToString("F2") + " km\n\n" +

            "LAT / LON\n" +
            frame.orbit.lat_deg.ToString("F3") +
            " / " +
            frame.orbit.lon_deg.ToString("F3") + "\n\n" +

            "SPACECRAFT MODE\n" +
            frame.mission.sc_mode + "\n\n" +

            "POINTING\n" +
            frame.attitude.pointing + "\n\n" +

            
            "SOLAR WINGS\n" +
            "+Y: " + frame.deploy.wing_py.state + "\n" +
            "-Y: " + frame.deploy.wing_my.state + "\n\n" +

            "ANTENNA\n" +
            "State: " + frame.deploy.antenna.state + "\n" +
            "Deployed: " +
            (frame.deploy.antenna.deployed ? "YES" : "NO") + "\n\n" +

            "ECLIPSE: " + eclipse + "\n" +
            "GROUND CONTACT: " + contact;


        if (statusText != null)
        {
            statusText.text =
                telemetryController.paused ?
                "SMO FILE: PAUSED" :
                "SMO FILE: ACTIVE";
        }
    }
}
