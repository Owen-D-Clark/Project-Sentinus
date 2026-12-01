using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SentinusTimelineUI : MonoBehaviour
{
    public TelemetryController telemetry;
    public Slider slider;
    public TMP_Text timeLabel;
    private bool handlingSlider;

    void Start()
    {
        if (slider != null)
        {
            slider.minValue = 0; slider.maxValue = 1;
            slider.onValueChanged.AddListener(OnUserSeek);
        }
    }
    void LateUpdate()
    {
        if (telemetry == null || telemetry.CurrentState == null) return;
        if (slider != null && !handlingSlider)
        {
            float duration = telemetry.LastTime - telemetry.FirstTime;
            float n = duration > 0 ? (telemetry.CurrentState.missionElapsedTime - telemetry.FirstTime) / duration : 0;
            slider.SetValueWithoutNotify(Mathf.Clamp01(n));
        }
        if (timeLabel != null)
            timeLabel.text = "MET " + telemetry.CurrentState.missionElapsedTime.ToString("F0") +
                " / " + telemetry.LastTime.ToString("F0") + " s";
    }
    public void OnUserSeek(float normalizedValue)
    {
        if (telemetry == null) return;
        handlingSlider = true;
        telemetry.SeekNormalized(normalizedValue);
        handlingSlider = false;
    }
    void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnUserSeek);
    }
}
