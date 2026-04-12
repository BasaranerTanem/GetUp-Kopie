using UnityEngine;

public class FocusDebug : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnApplicationFocus(bool hasFocus) =>
        Debug.Log("OnApplicationFocus: " + hasFocus);

    void OnApplicationPause(bool paused) =>
        Debug.Log("OnApplicationPause: " + paused);

}
