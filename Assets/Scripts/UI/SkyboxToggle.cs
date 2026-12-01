using UnityEngine;
using TMPro;

public class SkyboxToggle : MonoBehaviour
{
    [Header("Skybox Materials")]
    public Material starsSkybox;
    public Material noStarsSkybox;

    [Header("UI")]
    public TMP_Text buttonText;

    [Header("Settings")]
    public bool starsVisible = true;

    void Start()
    {
        ApplySkybox();
    }

    public void ToggleSkybox()
    {
        starsVisible = !starsVisible;
        ApplySkybox();
    }

    private void ApplySkybox()
    {
        Material selectedSkybox = starsVisible
            ? starsSkybox
            : noStarsSkybox;

        if (selectedSkybox == null)
        {
            Debug.LogWarning("Skybox material is not assigned!");
            return;
        }

        RenderSettings.skybox = selectedSkybox;

        if (buttonText != null)
        {
            buttonText.text = starsVisible
                ? "Stars: ON"
                : "Stars: OFF";
        }
    }
}