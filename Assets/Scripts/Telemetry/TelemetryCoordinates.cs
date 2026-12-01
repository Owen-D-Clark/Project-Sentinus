
using UnityEngine;

public static class TelemetryCoordinates
{
    // Our scene uses Earth radius = 5 Unity units.
    public const float EarthRadiusUnity = 5f;

    // Convert a 3-element ECI array into Unity axes.
    public static Vector3 EciVectorToUnity(float[] v)
    {
        return new Vector3(v[0], v[2], v[1]);
    }

    // Convert ECI km into Unity scene coordinates.
    public static Vector3 PositionToUnity(
        float[] eciKm,
        float earthRadiusKm)
    {
        float scale = EarthRadiusUnity / earthRadiusKm;

        return EciVectorToUnity(eciKm) * scale;
    }

    // Hamilton quaternion [x,y,z,w], body -> ECI.
    // Basis conversion: Unity = (ECI X, ECI Z, ECI Y).
    // The basis reflection reverses the vector part.
    public static Quaternion AttitudeToUnity(float[] q)
    {
        Quaternion result = new Quaternion(
            -q[0],
            -q[2],
            -q[1],
             q[3]
        );

        return Quaternion.Normalize(result);
    }

    // The protocol specifies ECEF-from-ECI as
    // positive GMST rotation around ECI +Z.
    // Earth-fixed-to-ECI is its inverse.
    // After our basis conversion this becomes
    // positive rotation around Unity +Y.
    public static Quaternion EarthRotationToUnity(
        float gmstDeg)
    {
        return Quaternion.Euler(0f, gmstDeg, 0f);
    }
}
