using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Pixie Pantry > Capture Screenshot (Ctrl+Shift+K) — saves the Game view at its full
/// resolution (1080 × 1920) into Docs/screenshots/a4, for the report. Editor-only, so it is
/// never part of a build.
/// </summary>
public static class PixieScreenshot
{
    private const string Folder = "Docs/screenshots/a4";

    [MenuItem("Pixie Pantry/Capture Screenshot %#k")]
    public static void Capture()
    {
        Directory.CreateDirectory(Folder);
        // A time stamp in the name, so a new shot never overwrites an older one.
        string path = Path.Combine(Folder, $"shot_{System.DateTime.Now:HHmmss}.png");
        // Captures what the Game view renders at the end of the frame (UI included).
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log($"Pixie Pantry: screenshot saved to {path}");
    }
}
