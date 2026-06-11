using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class BootUIController : MonoBehaviour
{

    [SerializeField] Slider slider; 
    [SerializeField] TMP_Text label; // text to show the current value of the slider
    [SerializeField] Toggle useShortBreakToggle; // toggle to enable/disable short break mode

    void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();

        // initialize slider with current saved value
        // ensure slider range is 1-45
        if (slider != null)
        {
            slider.minValue = 1f;
            slider.maxValue = 45f;
        }

        // initialize slider with current saved value (default to 1 if unset)
        if (GameSettings.BreakMinutes <= 0)
            GameSettings.BreakMinutes = 1;
        slider.value = Mathf.Clamp(GameSettings.BreakMinutes, 1, 45);

        // set initial toggle state
        if (useShortBreakToggle != null)
            useShortBreakToggle.isOn = GameSettings.UseShortBreak;

        slider.onValueChanged.AddListener(OnSliderChanged);
        if (useShortBreakToggle != null)
            useShortBreakToggle.onValueChanged.AddListener(OnShortBreakToggleChanged);

        OnSliderChanged(slider.value); // update label + settings immediately
    }

    void OnDestroy()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnSliderChanged);
        if (useShortBreakToggle != null)
            useShortBreakToggle.onValueChanged.RemoveListener(OnShortBreakToggleChanged);
    }

    void OnSliderChanged(float v)
    {
        int minutes = Mathf.Clamp(Mathf.RoundToInt(v), 1, 45);
        GameSettings.BreakMinutes = minutes;
        // make sure slider respects the clamped value
        if (slider != null && slider.value != minutes)
            slider.value = minutes;

        if (label != null)
            label.text = $"Minutes Between Exercise Sessions: {minutes} min";
    }
    public void OnShortBreakToggleChanged(bool isOn)
    {
        GameSettings.UseShortBreak = isOn;
    }
}

