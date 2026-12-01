using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LiveTelemetryUI : MonoBehaviour
{
    public TelemetryController telemetry;
    public TMP_InputField hostInput, portInput;
    public TMP_Text statusText;
    public Button connectButton, disconnectButton, recordedButton;
    public Selectable[] recordedOnlyControls;
    public Color freshColor = Color.green, warningColor = Color.yellow, offlineColor = Color.gray;
    private string inputError;
    private float nextRefresh;
    public void Connect()
    {
        if(telemetry==null) return;
        string host = hostInput == null ? telemetry.serverHost : hostInput.text.Trim();
        int port = telemetry.serverPort;
        if(string.IsNullOrWhiteSpace(host) || (portInput != null && !int.TryParse(portInput.text,out port)) || port<1 || port>65535)
        { inputError="Enter a valid host and port (1–65535)."; nextRefresh=0; return; }
        inputError=null;
        telemetry.SetServerHost(host); telemetry.serverPort=port; telemetry.ConnectLive(); nextRefresh=0;
    }
    public void Disconnect() { inputError=null; if(telemetry!=null) telemetry.DisconnectLive(); nextRefresh=0; }
    public void GoLive() { if(telemetry!=null) telemetry.GoLive(); }
    public void Recorded() { inputError=null; if(telemetry!=null) telemetry.UseRecorded(); nextRefresh=0; }
    void Start()
    {
        if(telemetry==null) return;
        if(hostInput!=null) hostInput.text=telemetry.serverHost;
        if(portInput!=null) portInput.text=telemetry.serverPort.ToString();
    }
    void Update()
    {
        if(telemetry==null || Time.unscaledTime < nextRefresh) return;
        nextRefresh=Time.unscaledTime+.2f;
        bool live=telemetry.IsLive;
        if(connectButton!=null) connectButton.interactable=!live;
        if(disconnectButton!=null) disconnectButton.interactable=live;
        if(recordedButton!=null) recordedButton.interactable=true;
        if(recordedOnlyControls!=null) foreach(var control in recordedOnlyControls) if(control!=null) control.interactable=telemetry.CurrentState!=null;
        if(statusText==null) return;
        if(inputError!=null) { statusText.color=warningColor; statusText.text=inputError; return; }
        if(!live) { statusText.color=offlineColor; statusText.text=telemetry.CurrentState==null?"Offline":"Recorded playback"; return; }
        double age=telemetry.LiveDataAge;
        bool fresh=age<2;
        string freshness=double.IsInfinity(age)?"Awaiting data":fresh?"FRESH":"STALE";
        statusText.color=fresh && !telemetry.paused?freshColor:warningColor;
        statusText.text=(telemetry.FollowingLive?"LIVE":"REPLAY | "+telemetry.LiveBehindSeconds.ToString("F1")+" sim s behind | "+telemetry.playbackSpeed.ToString("0.##")+"x")+"\n"+telemetry.ConnectionStatus+"\n"+freshness+" | Age: "+(double.IsInfinity(age)?"--":age.ToString("F2")+" s")+"\nFrames: "+telemetry.LiveReceived+" | Rejected: "+telemetry.LiveRejected+"\nTrail points: "+telemetry.LiveTrailPointCount+(telemetry.paused?" | VIEW PAUSED":"")+"\nTCP / Unencrypted";
    }
}
