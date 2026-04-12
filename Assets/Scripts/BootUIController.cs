using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class BootUIController : MonoBehaviour
{

    [SerializeField] Slider slider; 
    [SerializeField] TMP_Text label; // text to show the current value of the slider

    void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();

        // initialize slider with current saved value
        slider.value = GameSettings.BreakMinutes;

        slider.onValueChanged.AddListener(OnSliderChanged);
        OnSliderChanged(slider.value); // update label + settings immediately
    }

    void OnDestroy()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnSliderChanged);
    }

    void OnSliderChanged(float v)
    {
        int minutes = Mathf.RoundToInt(v);
        GameSettings.BreakMinutes = minutes;

        if (label != null)
            label.text = $"Minutes Between Exercise Sessions: {minutes} min";
    }
}

