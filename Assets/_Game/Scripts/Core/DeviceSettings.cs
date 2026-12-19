using UnityEngine;

/// <summary>
/// Turns the saved settings into engine settings: frame rate, graphics quality and
/// vibration. Called once at startup (GameManager.Init) and again whenever the player
/// changes one of them on the Settings screen.
///
/// Graphics quality picks one of the quality levels "Low", "Medium" or "High" in
/// Project Settings › Quality (made by Pixie Pantry › Setup Quality Levels). Each one uses
/// its own URP asset: Low draws at a lower resolution with no shadows, High at full
/// resolution with soft shadows and anti-aliasing. A build that has no such levels (the
/// Windows build keeps its single "PC" level) simply skips this part.
/// </summary>
public static class DeviceSettings
{
    /// <summary>Quality level names, in the order of the Settings buttons.</summary>
    public static readonly string[] QualityNames = { "Low", "Medium", "High" };

    /// <summary>
    /// True when the Low / Medium / High levels may be used: on phones (and in the Editor,
    /// for testing). The Windows build always keeps its own "PC" level, because the phone
    /// levels' URP assets are not packed into a Windows build.
    /// </summary>
    public static bool HasQualityLevels =>
        (Application.isMobilePlatform || Application.isEditor) && QualityIndex(QualityNames[0]) >= 0;

    public static void Apply(SaveData save)
    {
        // Frame rate: vSync would override targetFrameRate on PC, so turn it off.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = save.targetFps <= 30 ? 30 : 60;
#if UNITY_WEBGL && !UNITY_EDITOR
        // In a browser the page's own refresh (requestAnimationFrame) should pace the game;
        // a fixed target makes Unity use a timer instead, which stutters.
        Application.targetFrameRate = -1;
#endif

        int wanted = Mathf.Clamp(save.graphicsQuality, 0, QualityNames.Length - 1);
        int level = HasQualityLevels ? QualityIndex(QualityNames[wanted]) : -1;
#if UNITY_WEBGL && !UNITY_EDITOR
        // A browser on a computer starts on the phone level (Medium: 80 % resolution, hard
        // low-resolution shadows), which looks blocky on a big screen. Use the Windows
        // build's "PC" level there instead, so the web version looks the same as Windows.
        if (!Application.isMobilePlatform) level = QualityIndex("PC");
#endif
        if (level >= 0 && level != QualitySettings.GetQualityLevel())
            QualitySettings.SetQualityLevel(level, true); // true = also apply the expensive changes
        QualitySettings.vSyncCount = 0; // each quality level carries its own vSync setting

        Haptics.Enabled = save.vibration;
    }

    private static int QualityIndex(string name)
    {
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
            if (names[i] == name) return i;
        return -1;
    }
}
