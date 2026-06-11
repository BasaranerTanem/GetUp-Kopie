using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 0.75f;
    public static SceneLoader Instance { get; private set; }


    private bool isLoading;

    private void Awake()
    {
       

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;   
        DontDestroyOnLoad(transform.root.gameObject);

        if (fadeImage == null)
        {
            Debug.LogWarning("SceneLoader needs a Fade Image assigned in the Inspector.", this);
            return;
        }

        SetFadeAlpha(0f);
    }

    public void LoadScene(string sceneName)
    {
        if (isLoading)
        {
            return;
        }

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoading = true;

        yield return FadeTo(1f);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);
        while (!loadOperation.isDone)
        {
            yield return null;
        }

        yield return null;

        Debug.Log("Scene loaded. Fading out.");
        yield return FadeTo(0f);

        isLoading = false;
    }

    private IEnumerator FadeTo(float alpha)
    {
        if (fadeImage == null)
        {
            yield break;
        }

        float startAlpha = fadeImage.color.a;
        float duration = Mathf.Max(0.01f, fadeDuration);

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            SetFadeAlpha(Mathf.Lerp(startAlpha, alpha, time / duration));
            yield return null;
        }

        SetFadeAlpha(alpha);
    }

    private void SetFadeAlpha(float alpha)
    {
        Color color = fadeImage.color;
        color.a = alpha;
        fadeImage.color = color;
    }
}
