
using UnityEngine;
using UnityEngine.EventSystems;

public class SatelliteSelector : MonoBehaviour
{
    public Camera mainCamera;
    public OrbitCamera orbitCamera;
    public Transform satelliteRoot;

    void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        // Ignore clicks on UI controls.
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = mainCamera.ScreenPointToRay(
            Input.mousePosition
        );

        if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
        {
            if (hit.transform == satelliteRoot ||
                hit.transform.IsChildOf(satelliteRoot))
            {
                orbitCamera.SetSatelliteView();
            }
        }
    }
}
