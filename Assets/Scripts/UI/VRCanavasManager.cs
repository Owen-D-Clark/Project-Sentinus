
using UnityEngine;

[DefaultExecutionOrder(2000)]
public class VRCanvasManager : MonoBehaviour
{
    [Header("References")]
    public Canvas mainCanvas;
    public Camera vrCamera;

    [Header("HUD Position")]
    public float horizontalOffset = -0.4f;
    public float verticalOffset = -0.3f;
    public float distance = 1f;

    [Header("HUD Size")]
    public float canvasScale = 0.0004f;

    private RectTransform rect;

    void Start()
    {
        if (mainCanvas == null || vrCamera == null)
        {
            Debug.LogError("Missing VR HUD references.");
            enabled = false;
            return;
        }

        rect = mainCanvas.GetComponent<RectTransform>();

        // Remove dependency on any parent transform.
        rect.SetParent(null, true);

        mainCanvas.renderMode = RenderMode.WorldSpace;
        mainCanvas.worldCamera = vrCamera;
        mainCanvas.sortingOrder = 100;

        rect.localScale = Vector3.one * canvasScale;

        UpdateHUD();
    }

    void OnEnable()
    {
        Application.onBeforeRender += UpdateHUD;
    }

    void OnDisable()
    {
        Application.onBeforeRender -= UpdateHUD;
    }

    void LateUpdate()
    {
        UpdateHUD();
    }

    private void UpdateHUD()
    {
        if (rect == null || vrCamera == null)
            return;

        Transform cam = vrCamera.transform;

        Vector3 targetPosition =
            cam.position
            + cam.forward * distance
            + cam.right * horizontalOffset
            + cam.up * verticalOffset;

        rect.SetPositionAndRotation(
            targetPosition,
            cam.rotation
        );

        rect.localScale = Vector3.one * canvasScale;
    }
}
