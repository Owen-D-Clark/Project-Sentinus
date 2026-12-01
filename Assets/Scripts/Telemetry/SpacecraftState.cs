
using System;
using UnityEngine;

[Serializable]
public class HelloMessage
{
    public string type;
    public string schema;
    public string source;
    public float max_rate_hz;
    public FrameConventions frames;
    public SpacecraftDefinition spacecraft;
}

[Serializable]
public class FrameConventions
{
    public string eci;
    public string body;
    public string quaternion;
    public string ecef_from_eci;
}

[Serializable]
public class SpacecraftDefinition
{
    public string name;
    public float[] bus_size_m;
}

[Serializable]
public class OrbitData
{
    public float[] pos_eci_km;
    public float[] vel_eci_km_s;
    public float lat_deg;
    public float lon_deg;
    public float alt_km;
}

[Serializable]
public class AttitudeData
{
    public float[] q_body_to_eci;
    public float[] rate_body_deg_s;
    public string aocs_mode;
    public string pointing;
}

[Serializable]
public class SunData
{
    public float[] dir_eci;
    public float[] dir_body;
    public bool in_eclipse;
    public float sun_fraction;
}

[Serializable]
public class EarthData
{
    public float[] dir_body;
    public float gmst_deg;
    public float radius_km;
}

[Serializable]
public class DeploymentPart
{
    public string state;
    public float fraction;
}

[Serializable]
public class AntennaData
{
    public string state;
    public bool deployed;
    public string sensor;
}

[Serializable]
public class DeploymentData
{
    public DeploymentPart wing_py;
    public DeploymentPart wing_my;
    public float sada_angle_deg;
    public AntennaData antenna;
}

[Serializable]
public class MissionData
{
    public string sc_mode;
    public string phase;
    public bool in_contact;
    public string ground_station;
}

[Serializable]
public class TelemetryFrame
{
    public string type;
    public string schema;
    public int seq;

    public string sim_time;
    public float met_s;
    public int tick;
    public float speed;

    public OrbitData orbit;
    public AttitudeData attitude;
    public SunData sun;
    public EarthData earth;
    public DeploymentData deploy;
    public MissionData mission;
}

// State consumed by the visualization.
public class SpacecraftState
{
    public float missionElapsedTime;
    public Vector3 position;
    public Quaternion attitude;
    public float earthRotationDeg;

    public TelemetryFrame telemetry;

    public SpacecraftState(
        float time,
        Vector3 position,
        Quaternion attitude,
        float earthRotationDeg,
        TelemetryFrame telemetry)
    {
        missionElapsedTime = time;
        this.position = position;
        this.attitude = attitude;
        this.earthRotationDeg = earthRotationDeg;
        this.telemetry = telemetry;
    }
}
