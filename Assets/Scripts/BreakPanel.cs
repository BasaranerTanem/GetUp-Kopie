using UnityEngine;
using TMPro;

public class BreakPanel : MonoBehaviour
// Simple UI panel that shows a countdown timer.
{
    [SerializeField] TMP_Text timerText;

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    public void SetTime(float secondsLeft)
    {
        secondsLeft = Mathf.Max(0f, secondsLeft);
        int total = Mathf.CeilToInt(secondsLeft);
        int m = total / 60;
        int s = total % 60;

        if (timerText != null)
            timerText.text = $"{m:00}:{s:00}";
    }
}