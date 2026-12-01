using System;
using System.IO;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using Clock = System.Diagnostics.Stopwatch;

// Network I/O and JSON decoding run on a worker. Unity transforms only update in Tick.
public sealed class SocketTelemetrySource : ITelemetrySource
{
    [Serializable] private class Header { public string type, schema; }
    [Serializable] private class Status { public string type = "status", team, state, text; public int status_word, seq_ack; public float fps; }
    private sealed class Sample { public TelemetryFrame frame; public double arrival; public int generation; }
    public event Action<SpacecraftState> StateReceived;
    private readonly string host, team;
    private readonly int port;
    private readonly object gate = new object();
    private readonly bool sendStatus;
    private readonly Clock clock = Clock.StartNew();
    private volatile bool running;
    private bool started;
    private Thread worker;
    private TcpClient client;
    private Sample newest, consumed;
    private readonly Queue<Sample> pendingSamples = new Queue<Sample>();
    public bool FollowingLive { get; private set; } = true;
    public float FirstTime => history.Count == 0 ? 0 : history[0].frame.met_s;
    public float LastTime => history.Count == 0 ? 0 : history[history.Count-1].frame.met_s;
    public int FrameCount => history.Count;
    public float BehindLive => Mathf.Max(0, LastTime - (float)renderMet);
    public void FollowLive() { FollowingLive = true; if(history.Count > 0) renderMet = LiveEdge(); }
    public void EnterReplay() { FollowingLive = false; }
    public void Seek(float met) { if(history.Count == 0) return; FollowingLive = false; renderMet = Mathf.Clamp(met, FirstTime, LastTime); Publish(); }
    private double LiveEdge() { if(history.Count == 0) return 0; var latest = history[history.Count-1]; double rate = Math.Max(0,latest.frame.speed); double delay = Math.Max(.15,Math.Min(1.35,interval*1.25)); return Math.Max(FirstTime, Math.Min(LastTime, LastTime + rate*(Math.Min(Math.Max(0,clock.Elapsed.TotalSeconds-latest.arrival),interval)-delay))); }
    private readonly List<Sample> history = new List<Sample>();
    private double renderMet, interval = 1.0;
    private bool timelineReady;
    private string connection = "Disconnected";
    private int received, rejected, generation;
    private bool parseOK;
    private string reply;
    private double lastApplied = -100, lastReceived = -100;
    private SpacecraftState displayed;
    private DeploymentSnapshot deployment;
    public string Connection { get { lock(gate) return connection; } }
    public int Received { get { lock(gate) return received; } }
    public int Rejected { get { lock(gate) return rejected; } }
    public double DataAge { get { lock(gate) return newest == null ? double.PositiveInfinity : clock.Elapsed.TotalSeconds - lastReceived; } }
    public bool TimelineReset { get; private set; }
    public DeploymentSnapshot Deployment { get { return deployment; } }
    public SocketTelemetrySource(string host, int port, string team, bool sendStatus)
    { this.host = host; this.port = port; this.team = team; this.sendStatus = sendStatus; }
    public void StartSource() { if(started) return; started = true; running = true; worker = new Thread(Run) { IsBackground = true }; worker.Start(); }
    public void StopSource() { running = false; lock(gate) { if(client != null) client.Close(); connection = "Disconnected"; } }
    private void Run()
    {
        while(running)
        {
            TcpClient tcp = new TcpClient();
            lock(gate) { if(!running) { tcp.Close(); return; } client = tcp; connection = "Connecting"; newest = null; reply = null; parseOK = false; generation++; }
            try
            {
                IAsyncResult pending = tcp.BeginConnect(host, port, null, null);
                using(var wait = pending.AsyncWaitHandle) { if(!wait.WaitOne(5000)) throw new IOException("Connect timeout"); }
                tcp.EndConnect(pending);
                tcp.NoDelay = true; tcp.SendTimeout = 1000;
                using(NetworkStream stream = tcp.GetStream())
                using(var line = new MemoryStream())
                {
                    bool hello = false, discard = false;
                    byte[] buffer = new byte[8192];
                    double lastByte = clock.Elapsed.TotalSeconds, nextReply = lastByte + 1;
                    lock(gate) connection = "Awaiting hello";
                    while(running)
                    {
                        double now = clock.Elapsed.TotalSeconds;
                        if(tcp.Client.Poll(100000, SelectMode.SelectRead))
                        {
                            int n = stream.Read(buffer, 0, buffer.Length);
                            if(n == 0) throw new IOException("Server closed connection");
                            lastByte = clock.Elapsed.TotalSeconds;
                            for(int i=0;i<n;i++)
                            {
                                byte b = buffer[i];
                                if(b == 10)
                                {
                                    if(!discard && line.Length > 0) Process(Encoding.UTF8.GetString(line.ToArray()), ref hello);
                                    line.SetLength(0); discard = false;
                                }
                                else if(!discard)
                                {
                                    if(line.Length >= 65536) { discard = true; Bad(); }
                                    else line.WriteByte(b);
                                }
                            }
                        }
                        if(now-lastByte > 8) throw new IOException("Receive timeout");
                        if(sendStatus && hello && now >= nextReply)
                        {
                            nextReply = now+1; string payload;
                            lock(gate) payload = reply;
                            if(payload != null) { byte[] bytes = Encoding.UTF8.GetBytes(payload+"\n"); stream.Write(bytes,0,bytes.Length); }
                        }
                    }
                }
            }
            catch(Exception e) { lock(gate) if(running) connection = "Retrying: " + e.Message; }
            finally { tcp.Close(); lock(gate) { client = null; newest = null; parseOK = false; } }
            for(int i=0;running && i<20;i++) Thread.Sleep(100);
        }
    }
    private void Bad() { lock(gate) { rejected++; parseOK = false; } }
    private void Process(string line, ref bool hello)
    {
        if(string.IsNullOrWhiteSpace(line)) return;
        Header h;
        try { h = JsonUtility.FromJson<Header>(line); if(h == null || string.IsNullOrEmpty(h.type)) { Bad(); return; } }
        catch { Bad(); return; }
        if(h.type == "hello")
        {
            if(h.schema != "smo-vr/1") throw new IOException("Unsupported schema: " + h.schema);
            hello = true; lock(gate) connection = "Connected"; return;
        }
        if(h.type != "state") return;
        try
        {
            if(!hello || h.schema != "smo-vr/1") { Bad(); return; }
            TelemetryFrame f = JsonUtility.FromJson<TelemetryFrame>(line);
            if(!Valid(f)) { Bad(); return; }
            lock(gate) {
                received++; parseOK = true; lastReceived = clock.Elapsed.TotalSeconds;
                // Keepalive repeats count as fresh reception, but never rewind motion.
                if(newest != null && f.seq <= newest.frame.seq) {
                    
                    return;
                }
                newest = new Sample { frame = f, arrival = clock.Elapsed.TotalSeconds, generation = generation };
                pendingSamples.Enqueue(newest);
            }
        }
        catch { Bad(); }
    }
    private static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }
    private static bool VectorOK(float[] a, int count) { if(a == null || a.Length != count) return false; foreach(float x in a) if(!Finite(x)) return false; return true; }
    private static bool Valid(TelemetryFrame f)
    {
        if(f == null || !Finite(f.met_s) || !Finite(f.speed) || f.orbit == null || f.attitude == null || f.earth == null || f.sun == null || f.deploy == null || f.mission == null || !VectorOK(f.orbit.pos_eci_km,3) || !VectorOK(f.attitude.q_body_to_eci,4) || !VectorOK(f.sun.dir_eci,3) || !Finite(f.earth.radius_km) || f.earth.radius_km <= 0 || !Finite(f.earth.gmst_deg) || f.deploy.wing_py == null || f.deploy.wing_my == null || f.deploy.antenna == null || !Finite(f.deploy.wing_py.fraction) || !Finite(f.deploy.wing_my.fraction) || !Finite(f.deploy.sada_angle_deg)) return false;
        float norm=0; foreach(float x in f.attitude.q_body_to_eci) norm+=x*x; return Finite(norm) && norm>0.000001f;
    }
    private static DeploymentSnapshot Snapshot(TelemetryFrame f)
    {
        var d=f.deploy; return new DeploymentSnapshot { wingPYState=d.wing_py.state, wingMYState=d.wing_my.state, antennaState=d.antenna.state, antennaDeployed=d.antenna.deployed, wingPYFraction=Mathf.Clamp01(d.wing_py.fraction), wingMYFraction=Mathf.Clamp01(d.wing_my.fraction), sadaAngleDeg=d.sada_angle_deg };
    }
    // Drain all accepted packets, including while the viewer is paused.
    public void Tick(float deltaTime) { TickPlayback(deltaTime, 1f, false); }
    public void TickPlayback(float deltaTime, float speed, bool paused)
    {
        TimelineReset = false;
        Sample[] batch;
        lock(gate) { batch = pendingSamples.ToArray(); pendingSamples.Clear(); }
        foreach(Sample s in batch)
        {
            Sample old = consumed; consumed = s;
            TelemetryFrame f = s.frame;
            bool reset = old == null;
            if(old != null)
            {
                double dm = f.met_s - old.frame.met_s;
                double dw = Math.Max(.001, s.arrival-old.arrival);
                reset = dm < -.001 || f.tick < old.frame.tick;
                if(dm > 0 && !reset && dw > .015 && dw < 1.6*interval)
                    interval = .85*interval+.15*Math.Max(.04,Math.Min(1.25,dw));
                else if(dm > 0 && !reset && dw < .5)
                    interval = .75*interval+.25*Math.Max(.04,dw);
            }
            if(reset)
            {
                history.Clear(); renderMet=f.met_s; timelineReady=false;
                interval=1; TimelineReset=true;
            }
            if(history.Count > 0 && f.met_s == LastTime) history[history.Count-1]=s;
            else history.Add(s);
        }
        if(history.Count == 0) return;
        Sample latest = history[history.Count-1];
        double dt = Math.Max(0, Math.Min(0.1, deltaTime));
        double rate = Math.Max(0, latest.frame.speed);
        double delay = Math.Max(0.15, Math.Min(1.35, interval * 1.25));
        if(history.Count >= 2) timelineReady = true;
        // Follow a delayed estimate of the simulator clock. Speed correction is
        // bounded, so recovery after a stall cannot teleport the spacecraft.
        if(paused) { if(displayed == null || TimelineReset) Publish(); return; }
        if(!FollowingLive)
        {
            double edge = LiveEdge();
            renderMet = Math.Max(FirstTime, Math.Min(LastTime, renderMet + dt * speed));
            if(speed > 0 && renderMet >= edge) { FollowingLive = true; }
        }
        else if(timelineReady)
        {
            double since = Math.Max(0, clock.Elapsed.TotalSeconds - latest.arrival);
            double desired = latest.frame.met_s + rate * (Math.Min(since, interval) - delay);
            double errorWall = (desired - renderMet) / Math.Max(0.001, rate);
            double factor = Math.Max(0.0, Math.Min(2.5, 1.0 + errorWall * 1.5));
            renderMet = Math.Min(latest.frame.met_s, renderMet + dt * rate * factor);
            // If the simulator is explicitly paused, finish settling to its last state.
            if(rate == 0 && renderMet < latest.frame.met_s)
                renderMet = Math.Min(latest.frame.met_s, renderMet + dt * Math.Max(1.0, (latest.frame.met_s-renderMet)*2));
        }
        renderMet = Math.Max(history[0].frame.met_s, renderMet);
        Publish();
    }
    private int IndexAt(double met)
    {
        int lo=0, hi=history.Count-1;
        while(lo<hi) { int mid=lo+(hi-lo+1)/2; if(history[mid].frame.met_s<=met) lo=mid; else hi=mid-1; }
        return lo;
    }
    public void GetTrailPositions(List<Vector3> output, int maxPoints)
    {
        output.Clear(); if(history.Count==0 || displayed==null || maxPoints<2) return;
        int last=IndexAt(renderMet), count=Math.Min(last+1,maxPoints-1);
        for(int i=0;i<count;i++) { int j=count==1?0:(int)((long)i*last/(count-1)); var f=history[j].frame; output.Add(TelemetryCoordinates.PositionToUnity(f.orbit.pos_eci_km,f.earth.radius_km)); }
        if(output.Count==0 || (output[output.Count-1]-displayed.position).sqrMagnitude>1e-12f) output.Add(displayed.position);
    }
    private void Publish()
    {
        if(history.Count==0) return;
        int i=IndexAt(renderMet);
        Sample a=history[i], b=history[Math.Min(i+1,history.Count-1)];
        double span = b.frame.met_s - a.frame.met_s;
        float t = span <= 0 ? 1f : Mathf.Clamp01((float)((renderMet - a.frame.met_s)/span));
        TelemetryFrame fa = a.frame, fb = b.frame;
        Vector3 pa = TelemetryCoordinates.PositionToUnity(fa.orbit.pos_eci_km,fa.earth.radius_km);
        Vector3 pb = TelemetryCoordinates.PositionToUnity(fb.orbit.pos_eci_km,fb.earth.radius_km);
        Vector3 position = Vector3.Lerp(pa,pb,t);
        // Cubic Hermite uses the simulator's actual velocity at each endpoint.
        // Limit use to reasonably close orbital samples; long arcs are ambiguous.
        if(span > 0 && span <= 300 && VectorOK(fa.orbit.vel_eci_km_s,3) && VectorOK(fb.orbit.vel_eci_km_s,3))
        {
            Vector3 va = TelemetryCoordinates.PositionToUnity(fa.orbit.vel_eci_km_s,fa.earth.radius_km);
            Vector3 vb = TelemetryCoordinates.PositionToUnity(fb.orbit.vel_eci_km_s,fb.earth.radius_km);
            float u2=t*t, u3=u2*t, h=(float)span;
            position=(2*u3-3*u2+1)*pa+(u3-2*u2+t)*h*va+(-2*u3+3*u2)*pb+(u3-u2)*h*vb;
        }
        else if(span > 300 && pa.sqrMagnitude > 0 && pb.sqrMagnitude > 0)
            position = Vector3.Slerp(pa.normalized,pb.normalized,t)*Mathf.Lerp(pa.magnitude,pb.magnitude,t);
        Quaternion qa=TelemetryCoordinates.AttitudeToUnity(fa.attitude.q_body_to_eci);
        Quaternion qb=TelemetryCoordinates.AttitudeToUnity(fb.attitude.q_body_to_eci);
        displayed=new SpacecraftState((float)renderMet,position,Quaternion.Slerp(qa,qb,t),Mathf.LerpAngle(fa.earth.gmst_deg,fb.earth.gmst_deg,t),t>=1?fb:fa);
        DeploymentSnapshot da=Snapshot(fa), db=Snapshot(fb);
        deployment=t>=1?db:da;
        deployment.wingPYFraction=Mathf.Lerp(da.wingPYFraction,db.wingPYFraction,t);
        deployment.wingMYFraction=Mathf.Lerp(da.wingMYFraction,db.wingMYFraction,t);
        deployment.sadaAngleDeg=Mathf.LerpAngle(da.sadaAngleDeg,db.sadaAngleDeg,t);
        StateReceived?.Invoke(displayed);
        lastApplied=clock.Elapsed.TotalSeconds;
    }
    // Called on the main thread; rendering evidence must be supplied by the scene.
    public void UpdateStatus(float fps, bool rendering, bool paused)
    {
        if(!sendStatus) return;
        int word=0; Sample s; bool parsed; double age; lock(gate) { s=newest; parsed=parseOK; age=s==null ? double.PositiveInfinity : clock.Elapsed.TotalSeconds-lastReceived; }
        if(age<5) word|=1; if(parsed) word|=2; if(rendering) word|=4; if(age<2) word|=8; if(rendering && fps>=60) word|=32;
        var status=new Status { team=team.Length>32?team.Substring(0,32):team, status_word=word, state=(word&15)==15 && !paused && FollowingLive && lastApplied>clock.Elapsed.TotalSeconds-2 ? "OK":"WARN", seq_ack=displayed==null?0:displayed.telemetry.seq, fps=fps, text=paused?"Viewer paused":FollowingLive?"SENTINUS":"Historical playback" };
        lock(gate) reply=JsonUtility.ToJson(status);
    }
}
