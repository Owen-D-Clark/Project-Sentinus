
using UnityEngine;

public class DemoOrbit : MonoBehaviour
{
    [Header("Demo Orbit")]
    public float orbitRadius = 12f;
    public float orbitSpeed = 10f;
    public float orbitInclination = 30f;

    [Header("Orbit Visualization")]
    public LineRenderer orbitLine;
    public int orbitSegments = 180;

    private float angle = 0f;
    private bool paused = false;

    void Start()
    {
        DrawOrbit();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            paused = !paused;
        }

        if (paused) return;

        angle += orbitSpeed * Time.deltaTime;
        angle %= 360f;

        transform.position = GetOrbitPosition(angle);
    }

    Vector3 GetOrbitPosition(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;

        Vector3 position = new Vector3(
            Mathf.Cos(radians) * orbitRadius,
            Mathf.Sin(radians) * orbitRadius,
            0f
        );

        Quaternion inclination =
            Quaternion.AngleAxis(
                orbitInclination,
                Vector3.right
            );

        return inclination * position;
    }

    void DrawOrbit()
    {
        if (orbitLine == null) return;

        int segments = Mathf.Max(3, orbitSegments);

        orbitLine.useWorldSpace = true;
        orbitLine.loop = true;
        orbitLine.positionCount = segments;
        orbitLine.startWidth = 0.025f;
        orbitLine.endWidth = 0.025f;

        for (int i = 0; i < segments; i++)
        {
            float degrees = (float)i / segments * 360f;
            orbitLine.SetPosition(
                i, GetOrbitPosition(degrees)
            );
        }
    }
}
