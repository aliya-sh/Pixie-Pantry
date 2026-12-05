using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu Pixie Pantry > Build > Windows / Android. Sets the player settings for a portrait
/// 1080 × 1920 game and builds into the Builds folder (ignored by git).
/// </summary>
public static class PixieBuildTools
{
    private const string ProductName = "Pixie Pantry";
    private const string Company = "Aliya Shahid";
    private const string AndroidId = "com.aliyashahid.pixiepantry";
    private const int WindowWidth = 540;   // half of 1080 × 1920, so the window fits on a laptop screen
    private const int WindowHeight = 960;

    [MenuItem("Pixie Pantry/Build/Windows (.exe)")]
    public static void BuildWindows()
    {
        ApplyCommonSettings();
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = WindowWidth;
        PlayerSettings.defaultScreenHeight = WindowHeight;
        PlayerSettings.resizableWindow = false;
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PixiePantry.exe");
    }

    [MenuItem("Pixie Pantry/Build/Android (.apk)")]
    public static void BuildAndroid()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("Android", "Android Build Support is not installed.\n\n" +
                "Unity Hub > Installs > this Unity version > Add modules > Android Build Support " +
                "(with OpenJDK and Android SDK & NDK), then try again.", "OK");
            return;
        }
        ApplyCommonSettings();
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        EditorUserBuildSettings.buildAppBundle = false; // an .apk that installs directly
        Build(BuildTarget.Android, "Builds/Android/PixiePantry.apk");
    }

    private static void ApplyCommonSettings()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = Company;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
    }

    private static void Build(BuildTarget target, string path)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Build", "No scenes in Build Settings. Run Pixie Pantry > Build Scene first.", "OK");
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildReport report = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"Pixie Pantry: build finished ({report.summary.totalSize / (1024 * 1024)} MB) at {path}");
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            Debug.LogError($"Pixie Pantry: build failed ({report.summary.result}). See the Console for details.");
        }
    }
}
