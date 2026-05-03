using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class SidekickDatabaseAndroidFix : MonoBehaviour
{
    public static string DatabasePath;

    public GameObject runtimePresetDemoObject;

    IEnumerator Start()
    {
        Debug.Log("SIDEKICK DB FIX STARTED");

        string dbName = "Side_Kick_Data.db";
        string sourcePath = Path.Combine(
            Application.streamingAssetsPath,
            "Synty/SidekickCharacters/Database/" + dbName
        );

        string targetPath = Path.Combine(Application.persistentDataPath, dbName);

        if (File.Exists(targetPath))
            File.Delete(targetPath); // for testing, force fresh copy

        using UnityWebRequest request = UnityWebRequest.Get(sourcePath);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("DB copy failed: " + request.error);
            yield break;
        }

        File.WriteAllBytes(targetPath, request.downloadHandler.data);

        Debug.Log("Copied Sidekick database to: " + targetPath);

        runtimePresetDemoObject.SetActive(true);
        Debug.Log("demo object activated");
    }
}