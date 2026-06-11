using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Synty.SidekickCharacters.Demo;

public class StartButtonDisable : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private TextMeshProUGUI toastText;
    [SerializeField] private float toastDuration = 2f;

    [Header("Saved Character")]
    [SerializeField] private string savedCharacterFileName = "SavedSidekickCharacter.json";

    private Coroutine toastCoroutine;
    private Coroutine waitForManager;
    private RuntimePresetDemo runtimePresetDemo;

    private string SavedCharacterPath =>
        Path.Combine(Application.persistentDataPath, savedCharacterFileName);

    private void OnEnable()
    {
        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonClicked);

        runtimePresetDemo = FindFirstObjectByType<RuntimePresetDemo>();
        AttachToCharacterManager();
        TryRestoreSavedCharacter();
        ValidateCharacterSelection();
    }

    private void OnDisable()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartButtonClicked);

        DetachFromCharacterManager();
    }

    private void AttachToCharacterManager()
    {
        if (SidekickCharacterManager.Instance != null)
        {
            SidekickCharacterManager.Instance.CurrentCharacterChanged += ValidateCharacterSelection;
            return;
        }

        if (waitForManager == null)
            waitForManager = StartCoroutine(WaitForCharacterManager());
    }

    private void DetachFromCharacterManager()
    {
        if (SidekickCharacterManager.Instance != null)
            SidekickCharacterManager.Instance.CurrentCharacterChanged -= ValidateCharacterSelection;

        if (waitForManager != null)
        {
            StopCoroutine(waitForManager);
            waitForManager = null;
        }
    }

    private IEnumerator WaitForCharacterManager()
    {
        yield return new WaitUntil(() => SidekickCharacterManager.Instance != null);

        waitForManager = null;

        SidekickCharacterManager.Instance.CurrentCharacterChanged += ValidateCharacterSelection;
        ValidateCharacterSelection();
    }

    public void ValidateCharacterSelection()
    {
        bool hasLiveCharacter = SidekickCharacterManager.Instance?.CurrentCharacter != null;
        bool hasSavedCharacter = File.Exists(SavedCharacterPath);

        Debug.Log("hasLiveCharacter: " + hasLiveCharacter);
        Debug.Log("hasSavedCharacter: " + hasSavedCharacter);

        bool canStart = hasLiveCharacter && hasSavedCharacter;

        if (startButton != null)
            startButton.interactable = canStart;

        if (toastText != null)
        {
            toastText.text = canStart ? string.Empty : "You must create a character before starting";
            toastText.gameObject.SetActive(!canStart);
        }

        Debug.Log("Can start: " + canStart);
        Debug.Log("Live character: " + hasLiveCharacter);
        Debug.Log("Saved character file exists: " + hasSavedCharacter);
        Debug.Log("Saved path: " + SavedCharacterPath);
    }

    private void TryRestoreSavedCharacter()
    {
        if (SidekickCharacterManager.Instance?.CurrentCharacter != null)
            return;

        if (!File.Exists(SavedCharacterPath))
            return;

        if (runtimePresetDemo == null)
            runtimePresetDemo = FindFirstObjectByType<RuntimePresetDemo>();

        if (runtimePresetDemo == null)
        {
            Debug.LogWarning("RuntimePresetDemo not found in this scene. Saved character cannot be restored yet.");
            return;
        }

        bool loaded = runtimePresetDemo.LoadSavedCharacter();
        Debug.Log("Saved character restore attempt: " + loaded);
    }

    private void OnStartButtonClicked()
    {
        bool hasLiveCharacter = SidekickCharacterManager.Instance?.CurrentCharacter != null;
        bool hasSavedCharacter = File.Exists(SavedCharacterPath);

        if (!hasLiveCharacter || !hasSavedCharacter)
        {
            ShowToast("You must create a character before starting");
        }
    }

    private void ShowToast(string message)
    {
        if (toastCoroutine != null)
            StopCoroutine(toastCoroutine);

        if (toastText == null)
            return;

        toastText.text = message;
        toastText.gameObject.SetActive(true);
        toastCoroutine = StartCoroutine(DismissToastAfterDelay());
    }

    private IEnumerator DismissToastAfterDelay()
    {
        yield return new WaitForSeconds(toastDuration);

        if (toastText != null)
            toastText.gameObject.SetActive(false);

        toastCoroutine = null;
    }
}