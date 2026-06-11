using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class SetCharacterVisibility : MonoBehaviour
{
    // List of objects - if any are active, the character will be hidden
    [SerializeField] private List<GameObject> hideWhenAnyActive = new List<GameObject>();

    // Poll interval to check the referenced object's active state (seconds)
    [SerializeField] private float pollInterval = 0.2f;

    private float _pollTimer;
    private bool _lastVisibility = true;

    // Initialize the script and set up scene change detection
    void Start()
    {
        // Preserve this GameObject across scene transitions
        DontDestroyOnLoad(gameObject);
        // Check character visibility for the current object(s)
        UpdateCharacterVisibility();
    }
    
    // Periodically check the referenced object's active state
    private void Update()
    {
        _pollTimer -= Time.deltaTime;
        if (_pollTimer <= 0f)
        {
            _pollTimer = pollInterval;
            UpdateCharacterVisibility();
        }
    }
    
    // Update the character's visibility based on the current scene
    private void UpdateCharacterVisibility()
    {
        // Get reference to the current character
        var character = SidekickCharacterManager.Instance?.CurrentCharacter;
        if (character != null)
        {
            // Determine desired visibility: hide if any object in `hideWhenAnyActive` is active
            bool shouldBeVisible = true;

            if (hideWhenAnyActive != null && hideWhenAnyActive.Count > 0)
            {
                bool anyActive = hideWhenAnyActive.Any(o => o != null && o.activeInHierarchy);
                if (anyActive)
                {
                    shouldBeVisible = false;
                }
            }

            // Only apply the change when it differs from the last applied state
            if (shouldBeVisible != _lastVisibility)
            {
                character.SetActive(shouldBeVisible);
                _lastVisibility = shouldBeVisible;
                Debug.Log($"Character visibility set to {shouldBeVisible} (hidden because an associated object is active: {(!shouldBeVisible)}).");
            }
        }
        else
        {
            Debug.LogWarning("No character found to set visibility.");
        }
    }
    
    // Clean up event subscriptions when the script is destroyed
    private void OnDestroy()
    {
        // Nothing to unsubscribe (no scene events used)
    }
}
