using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StartButtonDisable : MonoBehaviour
{
    // Reference to the button that should be disabled if no character is selected
    [SerializeField] private Button startButton;
    
    // Reference to a Text element to display the toast notification
    [SerializeField] private TMPro.TextMeshProUGUI toastText;
    
    // Duration the toast should stay visible (in seconds)
    [SerializeField] private float toastDuration = 2f;

    // Coroutine reference to allow canceling previous toasts
    private Coroutine toastCoroutine;

    // Initialize and validate character selection on start
    void Start()
    {
        // Validate character and update button state
        ValidateCharacterSelection();

        // Subscribe to the button click event
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
        }
    }

    // Check if a character exists and disable/enable the button accordingly
    private void ValidateCharacterSelection()
    {
        var character = SidekickCharacterManager.Instance?.CurrentCharacter;
        
        if (character == null)
        {
            // No character selected - disable the button and grey it out
            if (startButton != null)
            {
                startButton.interactable = false;
            }
            // Show text field when button is not interactable
            if (toastText != null)
            {
                toastText.text = "You must create/choose a character before starting";
                toastText.gameObject.SetActive(true);
            }
        }
        else
        {
            // Character exists - enable the button
            if (startButton != null)
            {
                startButton.interactable = true;
            }
            // Hide text field when button is interactable
            if (toastText != null)
            {
                toastText.gameObject.SetActive(false);
            }
        }
    }

    // Handle the start button click
    private void OnStartButtonClicked()
    {
        var character = SidekickCharacterManager.Instance?.CurrentCharacter;

        if (character == null)
        {
            // Character not set - show toast notification
            ShowToast("You must create/choose a character before starting");
        }
        // If character exists, button click continues normally (handled elsewhere)
    }

    // Display a toast notification that auto-dismisses after the specified duration
    private void ShowToast(string message)
    {
        // Cancel any existing toast coroutine
        if (toastCoroutine != null)
        {
            StopCoroutine(toastCoroutine);
        }

        // Show the toast and start the dismiss timer
        if (toastText != null)
        {
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastCoroutine = StartCoroutine(DismissToastAfterDelay());
        }
    }

    // Hide the toast notification after a delay
    private IEnumerator DismissToastAfterDelay()
    {
        // Wait for the specified duration
        yield return new WaitForSeconds(toastDuration);

        // Hide the toast
        if (toastText != null)
        {
            toastText.gameObject.SetActive(false);
        }

        toastCoroutine = null;
    }

    // Clean up event subscription when script is destroyed
    private void OnDestroy()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartButtonClicked);
        }
    }
}