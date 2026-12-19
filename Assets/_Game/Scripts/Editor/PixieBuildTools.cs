using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu Pixie Pantry > Build > Windows / Android / iOS / All three. Sets the player settings
/// for a portrait 1080 × 1920 game and builds into the Builds folder (ignored by git).
/// iOS on a Windows PC: Unity makes an Xcode project. Turning that into an app needs a Mac
/// with Xcode (Apple only allows that), so the iOS build is the project to open there.
///
/// Every build first SWITCHES the Editor to its platform. Building Android while the Editor
/// was on Windows made URP strip the shaders with the Windows quality level's URP asset
/// (PC_RPAsset), which removed every variant of the Lit shader's ForwardLit pass: all 3D
/// models were invisible on the phone. PixieShaderCheck now stops such a build.
/// </summary>
public static class PixieBuildTools
{
    private const string ProductName = "Pixie Pantry";
    private const string Company = "Aliya Shahid";
    private const string AndroidId = "com.aliyashahid.pixiepantry";
    private const string IOSId = "com.aliyashahid.pixiepantry"; // same id on both stores
    private const int WindowWidth = 540;   // half of 1080 × 1920, so the window fits on a laptop screen
    private const int WindowHeight = 960;

    [MenuItem("Pixie Pantry/Build/Windows (.exe)")]
    public static void BuildWindows() => BuildWindows(true);

    private static bool BuildWindows(bool reveal)
    {
        ApplyCommonSettings();
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = WindowWidth;
        PlayerSettings.defaultScreenHeight = WindowHeight;
        PlayerSettings.resizableWindow = false;
        return Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PixiePantry.exe", reveal);
    }

    [MenuItem("Pixie Pantry/Build/WebGL Browser")]
    public static void BuildWebGL() => BuildWebGL(true);

    /// <summary>
    /// A WebGL build plays in a web browser (itch.io, GitHub Pages...). Gzip with the
    /// decompression fallback works on any web host, even one that does not send the
    /// "Content-Encoding: gzip" header. The page template scales the portrait game to fit the window.
    /// </summary>
    private static bool BuildWebGL(bool reveal)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("WebGL", "WebGL Build Support is not installed.\n\n" +
                "Unity Hub > Installs > this Unity version > Add modules > WebGL Build Support, then try again.", "OK");
            return false;
        }
        ApplyCommonSettings();
        PlayerSettings.defaultWebScreenWidth = WindowWidth;
        PlayerSettings.defaultWebScreenHeight = WindowHeight;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = "PROJECT:PixieFit"; // Assets/WebGLTemplates/PixieFit: fits 9:16 to the window
        if (!Build(BuildTarget.WebGL, "Builds/WebGL", false)) return false;
        PackIntoOnePage("Builds/WebGL");
        if (reveal) EditorUtility.RevealInFinder("Builds/WebGL/index.html");
        return true;
    }

    private const string OnePageTemplate = "Assets/_Game/Scripts/Editor/WebGLSingleFile.html";

    /// <summary>
    /// A browser will not let a page opened from a file (file://) load other files, so a
    /// normal WebGL build only shows "Script error." when index.html is double-clicked.
    /// This puts the three game files INSIDE index.html as base64 text; the page turns them
    /// back into files in memory. One index.html then works by double-click and on any host.
    /// </summary>
    private static void PackIntoOnePage(string folder)
    {
        string build = Path.Combine(folder, "Build");
        string Find(string pattern) => Directory.GetFiles(build, pattern)[0];
        string Base64(string pattern) => System.Convert.ToBase64String(File.ReadAllBytes(Find(pattern)));

        string page = File.ReadAllText(OnePageTemplate)
            .Replace("%PRODUCT%", ProductName)
            .Replace("%COMPANY%", Company)
            .Replace("%VERSION%", PlayerSettings.bundleVersion)
            .Replace("%FAVICON%", FaviconBase64(folder)) // the tab icon, also inside the page
            .Replace("%DATA%", Base64("*.data*"))          // base64 never contains '%'
            .Replace("%FRAMEWORK%", Base64("*.framework.js*"))
            .Replace("%CODE%", Base64("*.wasm*"))
            .Replace("%LOADER%", File.ReadAllText(Find("*.loader.js"))); // last: plain JavaScript
        File.WriteAllText(Path.Combine(folder, "index.html"), page);
        Directory.Delete(build, true); // everything is in index.html now
        File.Delete(Path.Combine(folder, "favicon.png")); // copied by the template; now inside index.html
        Debug.Log($"Pixie Pantry: WebGL packed into one page ({new FileInfo(Path.Combine(folder, "index.html")).Length / (1024 * 1024)} MB), opens by double-click.");
    }

    /// <summary>The page template's favicon.png (copied into the build) as base64, or "" if it is missing.</summary>
    private static string FaviconBase64(string folder)
    {
        string icon = Path.Combine(folder, "favicon.png");
        return File.Exists(icon) ? System.Convert.ToBase64String(File.ReadAllBytes(icon)) : "";
    }

    [MenuItem("Pixie Pantry/Build/Android APK")]
    public static void BuildAndroid() => BuildAndroid(true);

    /// <summary>
    /// A Development Build: the phone then sends Unity's errors and Debug.Log lines to
    /// "adb logcat -s Unity", which is how to see what goes wrong on a device.
    /// </summary>
    [MenuItem("Pixie Pantry/Build/Android Development (.apk, for adb logcat)")]
    public static void BuildAndroidDevelopment() => BuildAndroid(true, true);

    private static bool BuildAndroid(bool reveal, bool development = false)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("Android", "Android Build Support is not installed.\n\n" +
                "Unity Hub > Installs > this Unity version > Add modules > Android Build Support " +
                "(with OpenJDK and Android SDK & NDK), then try again.", "OK");
            return false;
        }
        ApplyCommonSettings();
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        EditorUserBuildSettings.buildAppBundle = false; // an .apk that installs directly
        return Build(BuildTarget.Android, development ? "Builds/Android/PixiePantry-dev.apk" : "Builds/Android/PixiePantry.apk",
            reveal, development ? BuildOptions.Development : BuildOptions.None);
    }

    [MenuItem("Pixie Pantry/Build/iOS (Xcode project)")]
    public static void BuildIOS() => BuildIOS(true);

    private static bool BuildIOS(bool reveal)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
        {
            EditorUtility.DisplayDialog("iOS", "iOS Build Support is not installed.\n\n" +
                "Unity Hub > Installs > this Unity version > Add modules > iOS Build Support, then try again.", "OK");
            return false;
        }
        ApplyCommonSettings();
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, IOSId);
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        return Build(BuildTarget.iOS, "Builds/iOS", reveal);
    }

    /// <summary>
    /// Builds all three, one after another, ending on Windows so the Editor is left on the
    /// platform it is normally used on. Stops at the first failure.
    /// </summary>
    [MenuItem("Pixie Pantry/Build/All three (Android, iOS, Windows)")]
    public static void BuildAll()
    {
        bool ok = BuildAndroid(false) && BuildIOS(false) && BuildWindows(false);
        Debug.Log(ok ? "Pixie Pantry: all three builds finished (Builds/Android, Builds/iOS, Builds/Windows)."
                     : "Pixie Pantry: Build All stopped at a failed build. See the Console.");
        if (ok) EditorUtility.RevealInFinder("Builds/Windows");
    }

    private static void ApplyCommonSettings()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = Company;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PixieIconSetup.Apply(); // never ship the Unity cube
    }

    private static bool Build(BuildTarget target, string path, bool reveal, BuildOptions options = BuildOptions.None)
    {
        // Switch platform FIRST, so URP strips shaders with this platform's quality levels
        // and URP assets (see the class comment). Switching re-imports some assets the first
        // time, which can take a few minutes.
        BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
        if (EditorUserBuildSettings.activeBuildTarget != target &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
        {
            Debug.LogError($"Pixie Pantry: could not switch the Editor to {target}; build cancelled.");
            return false;
        }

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
            return false;
        }
        // iOS (the Xcode project) and WebGL (a web page) build into a folder; the others into a file inside one.
        bool folderBuild = target == BuildTarget.iOS || target == BuildTarget.WebGL;
        Directory.CreateDirectory(folderBuild ? path : Path.GetDirectoryName(path));
        BuildReport report = BuildPipeline.BuildPlayer(scenes, path, target, options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            // report.summary.totalSize also counts files that are never shipped (the IL2CPP backup
            // folder on Android is ~650 MB), so measure what the player actually gets instead.
            Debug.Log($"Pixie Pantry: {target} build finished ({ShippedSize(path) / (1024 * 1024)} MB) at {path}");
            if (reveal) EditorUtility.RevealInFinder(path);
            return true;
        }
        Debug.LogError($"Pixie Pantry: {target} build failed ({report.summary.result}). See the Console for details.");
        return false;
    }

    /// <summary>
    /// Android: the .apk file itself. Windows: the whole build folder, minus Unity's
    /// "DoNotShip" / "DontShip" debug folders that are not given to players.
    /// </summary>
    private static long ShippedSize(string path)
    {
        if (path.EndsWith(".apk")) return new FileInfo(path).Length;
        string folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path); // iOS: the folder itself
        return new DirectoryInfo(folder)
            .GetFiles("*", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains("DoNotShip") && !f.FullName.Contains("DontShip"))
            .Sum(f => f.Length);
    }
}
