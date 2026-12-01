using UnityEngine;
using TMPro;

public class PlaybackStatusUI : MonoBehaviour
{
    public TelemetryController telemetryController;
    public TMP_Text statusText;

    void Update()
    {
        if (telemetryController == null ||
            statusText == null)
            return;

        SpacecraftState state =
            telemetryController.CurrentState;

        if (state == null)
        {
            statusText.text = "Waiting for telemetry...";
            return;
        }

        float speed = telemetryController.playbackSpeed;

        string direction =
            speed < 0f ? "REVERSE" : "FORWARD";

        string status =
            telemetryController.paused
                ? "PAUSED"
                : "PLAYING";

        string mode;

        if (telemetryController.IsLive)
        {
            if (telemetryController.FollowingLive)
            {
                mode = "<color=#4ADE80>LIVE</color>";
            }
            else
            {
                mode = "<color=#FBBF24>REPLAY (-" +
                    telemetryController.LiveBehindSeconds
                    .ToString("F1") + " s)</color>";
            }
        }
        else
        {
            mode = "<color=#60A5FA>RECORDED</color>";
        }

        statusText.text =
            mode + " | " +
            status + " | " +
            direction + " | " +
            Mathf.Abs(speed).ToString("0.##") + "x" +
            " | MET: " +
            state.missionElapsedTime.ToString("F1") + " s";
    }
}