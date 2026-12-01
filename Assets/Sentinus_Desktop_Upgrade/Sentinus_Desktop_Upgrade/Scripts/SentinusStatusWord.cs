using UnityEngine;
using TMPro;

// OFFLINE PREVIEW. Do not transmit a healthy/live RX_OK or DATA_FRESH
// signal until a socket source actually exists.
public class SentinusStatusWord : MonoBehaviour
{
    public TelemetryController telemetry;
    public Camera renderingCamera;
    public TMP_Text statusText;
    public bool requireMinFps;
    public float minFps = 60f;
    private float smoothDt = .0167f;

    // Bits per slide 25: RX_OK=1, PARSE_OK=2, RENDERING=4,
    // DATA_FRESH=8, DEPLOY_SHOWN=16, FRAMERATE_OK=32.
    public int CurrentWord { get; private set; }

    void Update()
    {
        smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, .1f);
        bool hasFile = telemetry != null && telemetry.FileLoaded;
        bool rendering = renderingCamera != null && renderingCamera.isActiveAndEnabled;
        bool hasDeployment = telemetry != null && telemetry.CurrentState != null &&
                             telemetry.CurrentState.telemetry != null &&
                             telemetry.CurrentState.telemetry.deploy != null;
        bool fpsOk = smoothDt > 0 && 1f / smoothDt >= minFps;
        // In file playback, no actual network packets arrive: RX_OK=0,
        // DATA_FRESH=0. PARSE_OK reflects whether the file parsed cleanly.
        int word = 0;
        if (hasFile && telemetry.FileParsedCleanly) word |= 1 << 1;
        if (rendering) word |= 1 << 2;
        if (hasDeployment) word |= 1 << 4;
        if (requireMinFps && fpsOk) word |= 1 << 5;
        CurrentWord = word;
        if (statusText != null)
            statusText.text = "STATUS (FILE MODE): " + word + " / 0x" + word.ToString("X4") +
                "\nRX_OK: N/A   PARSE_OK: " + (hasFile && telemetry.FileParsedCleanly ? "YES" : "NO") +
                "\nRENDERING: " + (rendering ? "YES" : "NO") + "   DATA_FRESH: N/A";
    }
}
