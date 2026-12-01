using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Replaces the existing FileTelemetrySource.cs; uses your existing
// ITelemetrySource, SpacecraftState, TelemetryFrame and TelemetryCoordinates.
public class FileTelemetrySource : ITelemetrySource
{
    [Serializable] private class Header { public string schema; public string type; }

    public event Action<SpacecraftState> StateReceived;
    public HelloMessage Hello { get; private set; }
    public int RejectedLines { get; private set; }
    public int FrameCount { get { return frames.Count; } }
    public float FirstTime { get; private set; }
    public float LastTime { get; private set; }
    public float CurrentTime { get; private set; }

    private readonly List<TelemetryFrame> frames = new List<TelemetryFrame>();
    private readonly List<Vector3> positions = new List<Vector3>();
    private readonly List<Quaternion> attitudes = new List<Quaternion>();

    public FileTelemetrySource(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Telemetry not found", path);
        int lineNumber = 0;
        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                Header h = JsonUtility.FromJson<Header>(line);
                if (h == null || h.schema != "smo-vr/1") throw new FormatException("Invalid schema");
                if (h.type == "hello")
                {
                    Hello = JsonUtility.FromJson<HelloMessage>(line);
                }
                else if (h.type == "state")
                {
                    TelemetryFrame f = JsonUtility.FromJson<TelemetryFrame>(line);
                    if (!Valid(f)) throw new FormatException("Incomplete/invalid state");
                    if (frames.Count > 0 && f.met_s <= frames[frames.Count - 1].met_s)
                        throw new FormatException("Out-of-order/duplicate MET");
                    Vector3 p = TelemetryCoordinates.PositionToUnity(f.orbit.pos_eci_km, f.earth.radius_km);
                    Quaternion q = TelemetryCoordinates.AttitudeToUnity(f.attitude.q_body_to_eci);
                    if (!Finite(p) || !Finite(q)) throw new FormatException("Non-finite conversion");
                    frames.Add(f);
                    positions.Add(p);
                    attitudes.Add(q);
                }
                // Ignore unknown message types and additional fields.
            }
            catch (Exception ex)
            {
                RejectedLines++;
                Debug.LogWarning("[SENTINUS] Skipping telemetry line " + lineNumber + ": " + ex.Message);
            }
        }
        if (Hello == null) Debug.LogWarning("[SENTINUS] No hello message found; using state data only.");
        if (frames.Count == 0) throw new InvalidDataException("No valid telemetry states in file.");
        FirstTime = frames[0].met_s;
        LastTime = frames[frames.Count - 1].met_s;
        CurrentTime = FirstTime;
        Debug.Log("[SENTINUS] Loaded " + FrameCount + " valid frames (MET " + FirstTime + "–" + LastTime + " s); rejected " + RejectedLines + " lines.");
    }

    private static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }
    private static bool Finite(Vector3 v) { return Finite(v.x) && Finite(v.y) && Finite(v.z); }
    private static bool Finite(Quaternion q) { return Finite(q.x) && Finite(q.y) && Finite(q.z) && Finite(q.w); }
    private static bool Valid(TelemetryFrame f)
    {
        if (f == null || !Finite(f.met_s) || f.orbit == null || f.attitude == null || f.earth == null || f.sun == null || f.deploy == null ||
            f.orbit.pos_eci_km == null || f.orbit.pos_eci_km.Length != 3 ||
            f.attitude.q_body_to_eci == null || f.attitude.q_body_to_eci.Length != 4 ||
            !Finite(f.earth.radius_km) || f.earth.radius_km <= 0 || !Finite(f.earth.gmst_deg)) return false;
        foreach (float x in f.orbit.pos_eci_km) if (!Finite(x)) return false;
        float n = 0;
        foreach (float x in f.attitude.q_body_to_eci) { if (!Finite(x)) return false; n += x * x; }
        return n > 0.000001f;
    }

    public void StartSource() { Seek(FirstTime); }
    public void StopSource() { }
    public void Tick(float deltaTime)
    {
        if (Mathf.Approximately(deltaTime, 0f)) return;
        Seek(CurrentTime + deltaTime);
    }
    public void Seek(float met) { CurrentTime = Mathf.Clamp(met, FirstTime, LastTime); Publish(); }
    public void Restart() { Seek(FirstTime); }
    public void JumpToEnd() { Seek(LastTime); }

    private int FindIndex(float met)
    {
        int lo = 0, hi = frames.Count - 1;
        while (lo < hi)
        {
            int mid = lo + (hi - lo + 1) / 2;
            if (frames[mid].met_s <= met) lo = mid;
            else hi = mid - 1;
        }
        return lo;
    }
    private float Blend(int a, int b, float met)
    {
        float duration = frames[b].met_s - frames[a].met_s;
        return duration <= 0 ? 0 : Mathf.Clamp01((met - frames[a].met_s) / duration);
    }
    private void Publish()
    {
        int a = FindIndex(CurrentTime), b = Mathf.Min(a + 1, frames.Count - 1);
        float t = Blend(a, b, CurrentTime);
        SpacecraftState state = new SpacecraftState(CurrentTime,
            Vector3.Lerp(positions[a], positions[b], t),
            Quaternion.Slerp(attitudes[a], attitudes[b], t),
            Mathf.LerpAngle(frames[a].earth.gmst_deg, frames[b].earth.gmst_deg, t),
            frames[a]); // Discrete mission labels are held until the actual next timestamp.
        StateReceived?.Invoke(state);
    }

    public Vector3 GetPositionAtTime(float met)
    {
        met = Mathf.Clamp(met, FirstTime, LastTime);
        int a = FindIndex(met), b = Mathf.Min(a + 1, frames.Count - 1);
        return Vector3.Lerp(positions[a], positions[b], Blend(a, b, met));
    }
    public void GetTrailPositions(float met, List<Vector3> output, int maxPoints = 1200)
    {
        if (output == null) return;
        output.Clear();
        met = Mathf.Clamp(met, FirstTime, LastTime);
        int last = FindIndex(met);
        int budget = Mathf.Max(2, maxPoints) - 1;
        int step = Mathf.Max(1, Mathf.CeilToInt((last + 1f) / budget));
        output.Add(positions[0]);
        for (int i = step; i <= last; i += step) output.Add(positions[i]);
        if (last > 0 && last % step != 0 && output.Count < maxPoints)
            output.Add(positions[last]);
        Vector3 endpoint = GetPositionAtTime(met);
        if ((output[output.Count - 1] - endpoint).sqrMagnitude > 1e-10f)
        {
            if (output.Count >= maxPoints) output.RemoveAt(output.Count - 1);
            output.Add(endpoint);
        }
    }

    // Evaluate smooth fractions between recorded samples, without interpolating
    // discrete labels such as DEPLOYED, JAMMED, or mission mode.
    public DeploymentSnapshot GetDeploymentAtTime(float met)
    {
        met = Mathf.Clamp(met, FirstTime, LastTime);
        int a = FindIndex(met), b = Mathf.Min(a + 1, frames.Count - 1);
        float t = Blend(a, b, met);
        DeploymentData d0 = frames[a].deploy, d1 = frames[b].deploy;
        DeploymentSnapshot s = new DeploymentSnapshot();
        s.wingPYState = d0.wing_py != null ? d0.wing_py.state : "UNKNOWN";
        s.wingMYState = d0.wing_my != null ? d0.wing_my.state : "UNKNOWN";
        s.antennaState = d0.antenna != null ? d0.antenna.state : "UNKNOWN";
        s.antennaDeployed = d0.antenna != null && d0.antenna.deployed;
        s.wingPYFraction = Mathf.Lerp(d0.wing_py != null ? d0.wing_py.fraction : 0,
            d1.wing_py != null ? d1.wing_py.fraction : 0, t);
        s.wingMYFraction = Mathf.Lerp(d0.wing_my != null ? d0.wing_my.fraction : 0,
            d1.wing_my != null ? d1.wing_my.fraction : 0, t);
        s.sadaAngleDeg = Mathf.LerpAngle(d0.sada_angle_deg, d1.sada_angle_deg, t);
        return s;
    }
}

public struct DeploymentSnapshot
{
    public string wingPYState, wingMYState, antennaState;
    public bool antennaDeployed;
    public float wingPYFraction, wingMYFraction, sadaAngleDeg;
}
