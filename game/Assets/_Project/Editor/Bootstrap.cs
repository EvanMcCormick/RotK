#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

// Editor-only state for a one-off package request; it is not Play-mode state.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class Bootstrap
{
    static AddAndRemoveRequest _request;

    // Run with: Unity.exe -batchmode -projectPath game -executeMethod Bootstrap.Run -logFile <log>
    // Leave out -quit: the method exits the editor itself when the package request finishes.
    public static void Run()
    {
        PlayerSettings.companyName = "Fountain Family Games";
        PlayerSettings.productName = "Rewards of the Kingdom";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.fountainfamilygames.rewardsofthekingdom");
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.fountainfamilygames.rewardsofthekingdom");
        AssetDatabase.SaveAssets();

        _request = Client.AddAndRemove(new[] { "com.unity.nuget.newtonsoft-json", "com.unity.test-framework" }, null);
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (!_request.IsCompleted) return;
        EditorApplication.update -= Poll;
        if (_request.Status == StatusCode.Success)
        {
            Debug.Log("[Bootstrap] Packages added.");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("[Bootstrap] " + _request.Error.message);
            EditorApplication.Exit(1);
        }
    }
}
#endif
