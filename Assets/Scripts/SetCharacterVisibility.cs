using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class SetCharacterVisibility : MonoBehaviour
{
    // List of scene names where the character should be visible
    [SerializeField] private List<string> visibleInScenes = new List<string>();
    
    // Initialize the script and set up scene change detection
    void Start()
    {
        // Preserve this GameObject across scene transitions
        DontDestroyOnLoad(gameObject);
        // Check character visibility for the current scene
        UpdateCharacterVisibility();
        // Subscribe to scene load events to update character visibility when scenes change
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    // Callback triggered when a new scene is loaded
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Update character visibility based on the new scene
        UpdateCharacterVisibility();
    }
    
    // Update the character's visibility based on the current scene
    private void UpdateCharacterVisibility()
    {
        // Get reference to the current character
        var character = SidekickCharacterManager.Instance?.CurrentCharacter;
        if (character != null)
        {
            // Get the name of the currently active scene
            string currentSceneName = SceneManager.GetActiveScene().name;
            // Check if this scene is in the visible scenes list
            bool shouldBeVisible = visibleInScenes.Contains(currentSceneName);
            // Apply the visibility setting
            character.SetActive(shouldBeVisible);
            Debug.Log($"Character visibility set to {shouldBeVisible} for scene '{currentSceneName}'.");
        }
        else
        {
            Debug.LogWarning("No character found to set visibility.");
        }
    }
    
    // Clean up event subscriptions when the script is destroyed
    private void OnDestroy()
    {
        // Unsubscribe from scene load events to prevent memory leaks
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
