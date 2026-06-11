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

        string sourcePath;
        if (Application.platform == RuntimePlatform.Android)
        {
            // Android StreamingAssets are inside the APK, so this is already a jar:file URI.
            sourcePath = Application.streamingAssetsPath + "/Synty/SidekickCharacters/Database/" + dbName;
        }
        else
        {
            sourcePath = "file://" + Path.Combine(Application.streamingAssetsPath, "Synty/SidekickCharacters/Database", dbName);
        }

        string targetPath = Path.Combine(Application.persistentDataPath, dbName);
        string temporaryPath = targetPath + ".tmp";

        DatabasePath = targetPath;

        Debug.Log("DB source path: " + sourcePath);
        Debug.Log("DB target path: " + targetPath);

        using UnityWebRequest request = UnityWebRequest.Get(sourcePath);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("DB copy failed: " + request.error);
            yield break;
        }

        byte[] dbData = request.downloadHandler.data;

        if (dbData == null || dbData.Length == 0)
        {
            Debug.LogError("Downloaded DB is empty. Your StreamingAssets path is probably wrong.");
            yield break;
        }

        Debug.Log("Downloaded DB bytes: " + dbData.Length);

        File.WriteAllBytes(temporaryPath, dbData);

        if (File.Exists(targetPath))
        {
            Debug.Log("Replacing old DB at: " + targetPath);
            File.Delete(targetPath);
        }

        File.Move(temporaryPath, targetPath);

        Debug.Log("Copied Sidekick database to: " + targetPath);
        Debug.Log("Final DB size: " + new FileInfo(targetPath).Length + " bytes");

        if (runtimePresetDemoObject != null)
        {
            runtimePresetDemoObject.SetActive(true);
            Debug.Log("RuntimePresetDemo object activated");
        }
        else
        {
            Debug.LogError("runtimePresetDemoObject is not assigned.");
        }
    }
}
