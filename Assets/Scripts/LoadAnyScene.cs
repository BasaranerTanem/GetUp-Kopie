using UnityEngine;

public class LoadAnyScene : MonoBehaviour
{
    //[SerializeField] private string sceneName = "";

    public void LoadAScene(string sceneName)
    {
        if (SceneLoader.Instance == null)
        {
            Debug.LogError("No SceneLoader exists. Start from the scene that contains SceneLoader.");
            return;
        }

        SceneLoader.Instance.LoadScene(sceneName);
    }
}