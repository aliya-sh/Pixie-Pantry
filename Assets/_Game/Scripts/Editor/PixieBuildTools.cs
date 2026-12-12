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
        // A scene deleted from the project can stay listed in Build Settings, and BuildPlayer
        // then fails on its path. Drop such entries from the list before building.
        EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToArray();
        if (existing.Length != EditorBuildSettings.scenes.Length)
        {
            Debug.LogWarning("Pixie Pantry: removed missing scenes from Build Settings.");
            EditorBuildSettings.scenes = existing;
        }
        string[] scenes = existing.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Build", "No scenes in Build Settings. Run Pixie Pantry > Build Scene first.", "OK");
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildReport report = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
        if (report.summary.result == BuildResult.Succeeded)
        {
            // report.summary.totalSize also counts files that are never shipped (the IL2CPP backup
            // folder on Android is ~650 MB), so measure what the player actually gets instead.
            Debug.Log($"Pixie Pantry: build finished ({ShippedSize(path) / (1024 * 1024)} MB to ship) at {path}");
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            Debug.LogError($"Pixie Pantry: build failed ({report.summary.result}). See the Console for details.");
        }
    }

    /// <summary>
    /// Android: the .apk file itself. Windows: the whole build folder, minus Unity's
    /// "DoNotShip" / "DontShip" debug folders that are not given to players.
    /// </summary>
    private static long ShippedSize(string path)
    {
        if (path.EndsWith(".apk")) return new FileInfo(path).Length;
        return new DirectoryInfo(Path.GetDirectoryName(path))
            .GetFiles("*", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains("DoNotShip") && !f.FullName.Contains("DontShip"))
            .Sum(f => f.Length);
    }
}
