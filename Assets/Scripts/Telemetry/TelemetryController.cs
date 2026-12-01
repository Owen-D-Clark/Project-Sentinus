using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class TelemetryController : MonoBehaviour
{
    [Header("Scene Objects")]
    public Transform satellite;
    public Transform earth;

    [Header("Satellite Model Alignment")]
    public Transform satelliteModel;
    public Vector3 modelPositionOffset = Vector3.zero;
    public Vector3 modelRotationOffset = Vector3.zero;

    [Header("File Source")]
    public string fileName = "sample_vr_frames.ndjson";

    [Header("Live Source")]
    public string serverHost = "127.0.0.1";
    public int serverPort = 8100;
    public string teamName = "SENTINUS";
    public bool startLive;
    public bool sendStatus;
    public Camera renderCamera;

    private SocketTelemetrySource liveSource;

    private readonly List<Vector3> liveTrail =
        new List<Vector3>();

    private TelemetryFrame lastTrailFrame;

    [Min(2)]
    public int liveTrailCapacity = 12000;

    public int LiveTrailPointCount
    {
        get { return IsLive ? liveSource.FrameCount : 0; }
    }

    public bool FollowingLive =>
        IsLive && liveSource.FollowingLive;

    public float LiveBehindSeconds =>
        IsLive ? liveSource.BehindLive : 0;

    public bool IsLive
    {
        get { return liveSource != null; }
    }

    public string ConnectionStatus
    {
        get
        {
            return IsLive
                ? liveSource.Connection
                : "Recorded";
        }
    }

    public double LiveDataAge
    {
        get
        {
            return IsLive
                ? liveSource.DataAge
                : double.PositiveInfinity;
        }
    }

    public int LiveReceived
    {
        get { return IsLive ? liveSource.Received : 0; }
    }

    public int LiveRejected
    {
        get { return IsLive ? liveSource.Rejected : 0; }
    }

    [Header("Playback")]
    public float playbackSpeed = 1f;
    public bool paused;

    [Header("Earth")]
    public float earthMeshYawOffset;

    [Header("Debug")]
    public bool showDebugMessages;

    public SpacecraftState CurrentState
    {
        get;
        private set;
    }

    public event Action<SpacecraftState> StateUpdated;

    private ITelemetrySource source;
    private FileTelemetrySource fileSource;
    private int lastLoggedSecond = -1;

    public bool FileLoaded
    {
        get { return fileSource != null; }
    }

    public bool FileParsedCleanly
    {
        get
        {
            return fileSource != null &&
                   fileSource.RejectedLines == 0;
        }
    }

    public int InvalidLineCount
    {
        get
        {
            return fileSource == null
                ? 0
                : fileSource.RejectedLines;
        }
    }

    public float FirstTime
    {
        get
        {
            return IsLive
                ? liveSource.FirstTime
                : fileSource == null
                    ? 0
                    : fileSource.FirstTime;
        }
    }

    public float LastTime
    {
        get
        {
            return IsLive
                ? liveSource.LastTime
                : fileSource == null
                    ? 0
                    : fileSource.LastTime;
        }
    }

    public int FrameCount
    {
        get
        {
            return IsLive
                ? liveSource.FrameCount
                : fileSource == null
                    ? 0
                    : fileSource.FrameCount;
        }
    }

    void Start()
    {
        if (satellite == null || earth == null)
        {
            Debug.LogError(
                "[SENTINUS] Assign Earth and Satellite " +
                "to TelemetryManager."
            );

            return;
        }

        if (satelliteModel != null &&
            satelliteModel.parent != satellite)
        {
            Debug.LogWarning(
                "[SENTINUS] SatelliteModel should be " +
                "a direct child of SatelliteRoot."
            );
        }

        ApplyModelOffset();

        if (startLive)
            ConnectLive();
        else
            UseRecorded();
    }

    private void StopActive()
    {
        if (source != null)
        {
            source.StateReceived -= ApplyState;
            source.StopSource();
        }

        source = null;
        liveSource = null;
        CurrentState = null;

        liveTrail.Clear();

        lastTrailFrame = null;
        lastLoggedSecond = -1;
    }

    public void SetServerHost(string value)
    {
        serverHost = value.Trim();
    }

    public void SetServerPort(string value)
    {
        int n;

        if (int.TryParse(value, out n) &&
            n > 0 && n <= 65535)
        {
            serverPort = n;
        }
    }

    public void ConnectLive()
    {
        if (satellite == null ||
            earth == null ||
            string.IsNullOrWhiteSpace(serverHost) ||
            serverPort < 1 ||
            serverPort > 65535)
        {
            return;
        }

        StopActive();

        paused = false;
        playbackSpeed = 1f;

        liveSource = new SocketTelemetrySource(
            serverHost,
            serverPort,
            teamName ?? "SENTINUS",
            sendStatus
        );

        source = liveSource;

        source.StateReceived += ApplyState;
        source.StartSource();
    }

    public void UseRecorded()
    {
        StopActive();

        paused = false;
        playbackSpeed = 1f;

        try
        {
            if (fileSource == null)
            {
                fileSource = new FileTelemetrySource(
                    Path.Combine(
                        Application.streamingAssetsPath,
                        fileName
                    )
                );
            }

            source = fileSource;

            source.StateReceived += ApplyState;
            source.StartSource();
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[SENTINUS] Unable to load file: " + e
            );
        }
    }

    public void DisconnectLive()
    {
        if (IsLive)
            StopActive();
    }

    void Update()
    {
        // Desktop keyboard controls using
        // Unity's New Input System.
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                TogglePause();

            if (Keyboard.current.rKey.wasPressedThisFrame)
                RestartPlayback();
        }

        if (IsLive)
        {
            liveSource.TickPlayback(
                Time.unscaledDeltaTime,
                playbackSpeed,
                paused
            );

            if (liveSource.FollowingLive)
                playbackSpeed = 1f;

            liveSource.UpdateStatus(
                1f / Mathf.Max(
                    .0001f,
                    Time.smoothDeltaTime
                ),
                renderCamera != null &&
                renderCamera.isActiveAndEnabled &&
                CurrentState != null,
                paused
            );
        }
        else if (!paused && source != null)
        {
            source.Tick(
                Time.deltaTime * playbackSpeed
            );
        }
    }

    void LateUpdate()
    {
        // Allows model alignment to be adjusted
        // while playing or paused.
        ApplyModelOffset();
    }

    // ==========================================
    // SATELLITE MODEL ALIGNMENT
    // ==========================================

    private void ApplyModelOffset()
    {
        if (satelliteModel == null ||
            satelliteModel == satellite ||
            satelliteModel.parent != satellite)
        {
            return;
        }

        // Move the visual model relative to the
        // telemetry-controlled satellite origin.
        satelliteModel.localPosition =
            modelPositionOffset;

        satelliteModel.localRotation =
            Quaternion.Euler(modelRotationOffset);
    }

    [ContextMenu("Capture Current Model Offset")]
    public void CaptureCurrentModelOffset()
    {
        if (satelliteModel == null ||
            satelliteModel == satellite ||
            satelliteModel.parent != satellite)
        {
            return;
        }

        modelPositionOffset =
            satelliteModel.localPosition;

        modelRotationOffset =
            satelliteModel.localEulerAngles;
    }

    [ContextMenu("Reset Model Offset")]
    public void ResetModelOffset()
    {
        modelPositionOffset = Vector3.zero;
        modelRotationOffset = Vector3.zero;

        ApplyModelOffset();
    }

    // ==========================================
    // TELEMETRY STATE APPLICATION
    // ==========================================

    private void ApplyState(SpacecraftState state)
    {
        if (state == null ||
            satellite == null ||
            earth == null)
        {
            return;
        }

        CurrentState = state;

        // Apply telemetry to SatelliteRoot.
        // This remains the true coordinate origin.
        satellite.SetPositionAndRotation(
            state.position,
            state.attitude
        );

        // Apply the separate visual model offset.
        ApplyModelOffset();

        // Existing Earth rotation.
        earth.rotation =
            TelemetryCoordinates.EarthRotationToUnity(
                state.earthRotationDeg
            ) *
            Quaternion.Euler(
                0f,
                earthMeshYawOffset,
                0f
            );

        StateUpdated?.Invoke(state);

        if (showDebugMessages)
        {
            int sec = Mathf.FloorToInt(
                state.missionElapsedTime
            );

            if (sec != lastLoggedSecond &&
                sec % 30 == 0)
            {
                lastLoggedSecond = sec;

                Debug.Log(
                    "[SENTINUS] MET " +
                    sec + " s | " +
                    playbackSpeed + "x"
                );
            }
        }
    }

    // ==========================================
    // PLAYBACK CONTROLS
    // ==========================================

    public void TogglePause()
    {
        if (paused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        if (IsLive)
            liveSource.EnterReplay();

        paused = true;
    }

    public void Resume()
    {
        paused = false;
    }

    public void SpeedUp()
    {
        if (IsLive)
            liveSource.EnterReplay();

        float sign =
            playbackSpeed < 0 ? -1 : 1;

        playbackSpeed =
            sign * Mathf.Clamp(
                Mathf.Abs(playbackSpeed) * 2f,
                .25f,
                64f
            );
    }

    public void SlowDown()
    {
        if (IsLive)
            liveSource.EnterReplay();

        float sign =
            playbackSpeed < 0 ? -1 : 1;

        playbackSpeed =
            sign * Mathf.Clamp(
                Mathf.Abs(playbackSpeed) / 2f,
                .25f,
                64f
            );
    }

    public void ReverseTime()
    {
        if (IsLive)
            liveSource.EnterReplay();

        playbackSpeed =
            Mathf.Abs(playbackSpeed) < .001f
                ? -1
                : -playbackSpeed;
    }

    public void NormalSpeed()
    {
        if (IsLive)
            liveSource.EnterReplay();

        playbackSpeed = 1f;
    }

    public void RestartPlayback()
    {
        if (IsLive)
        {
            liveSource.Seek(FirstTime);

            playbackSpeed = 1f;
            paused = false;

            return;
        }

        if (source != fileSource ||
            fileSource == null)
        {
            return;
        }

        fileSource.Restart();

        playbackSpeed = 1f;
        paused = false;
        lastLoggedSecond = -1;
    }

    public void GoLive()
    {
        if (IsLive)
        {
            liveSource.FollowLive();

            playbackSpeed = 1f;
            paused = false;
        }
    }

    public void JumpToEnd()
    {
        if (IsLive)
        {
            GoLive();
            return;
        }

        if (source == fileSource &&
            fileSource != null)
        {
            fileSource.JumpToEnd();
        }
    }

    public void Seek(float met)
    {
        if (IsLive)
        {
            liveSource.Seek(met);
            return;
        }

        if (source == fileSource &&
            fileSource != null)
        {
            fileSource.Seek(met);
        }
    }

    public void SeekNormalized(float value)
    {
        Seek(
            Mathf.Lerp(
                FirstTime,
                LastTime,
                Mathf.Clamp01(value)
            )
        );
    }

    // ==========================================
    // DEPLOYMENT TELEMETRY
    // ==========================================

    public bool TryGetDeployment(
        out DeploymentSnapshot deployment)
    {
        deployment = new DeploymentSnapshot();

        if (CurrentState == null)
            return false;

        if (IsLive)
        {
            deployment = liveSource.Deployment;
            return true;
        }

        if (fileSource == null)
            return false;

        deployment =
            fileSource.GetDeploymentAtTime(
                CurrentState.missionElapsedTime
            );

        return true;
    }

    // ==========================================
    // ORBIT TRAIL
    // ==========================================

    public void GetOrbitTrailPositions(
        List<Vector3> result,
        int maxPoints = 1200)
    {
        if (result == null)
            return;

        result.Clear();

        if (IsLive)
        {
            liveSource.GetTrailPositions(
                result,
                maxPoints
            );

            return;
        }

        if (fileSource != null &&
            CurrentState != null)
        {
            fileSource.GetTrailPositions(
                CurrentState.missionElapsedTime,
                result,
                maxPoints
            );
        }
    }

    void OnDestroy()
    {
        StopActive();
    }
}