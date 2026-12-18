using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Menu Pixie Pantry > Set App Icons. Puts the Pixie Pantry icons (Art/Icon, made by
/// Docs/tools/make_icons.py) into Player Settings:
///   Android  Adaptive: background + foreground layers (Android 8+ crops them to the phone's shape)
///            Round:    the round icon (Android 7.1 launchers that ask for one)
///            Legacy:   the rounded-square icon (older Android)
///   Default  the icon every other platform (Windows, iOS) falls back to.
/// It also checks the product and company names. The build menu runs it before every build,
/// so a build can never go out with the Unity cube.
/// </summary>
public static class PixieIconSetup
{
    private const string Folder = "Assets/_Game/Art/Icon/";
    private const string Background = Folder + "icon_background.png";
    private const string Foreground = Folder + "icon_foreground.png";
    private const string Legacy = Folder + "icon_legacy.png";
    private const string Round = Folder + "icon_round.png";
    private const string Store = Folder + "icon_store_512.png";

    public const string ProductName = "Pixie Pantry";
    public const string CompanyName = "Aliya Shahid";

    [MenuItem("Pixie Pantry/Set App Icons")]
    public static void SetIconsFromMenu()
    {
        if (Apply()) EditorUtility.DisplayDialog("App icons", "Pixie Pantry icons are set for Android (adaptive, round, legacy) and as the default icon.", "OK");
    }

    /// <summary>Sets every icon. Returns false (and logs why) if the icon files are missing.</summary>
    public static bool Apply()
    {
        foreach (string path in new[] { Background, Foreground, Legacy, Round, Store }) PrepareTexture(path);
        Texture2D bg = AssetDatabase.LoadAssetAtPath<Texture2D>(Background);
        Texture2D fg = AssetDatabase.LoadAssetAtPath<Texture2D>(Foreground);
        Texture2D legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(Legacy);
        Texture2D round = AssetDatabase.LoadAssetAtPath<Texture2D>(Round);
        if (bg == null || fg == null || legacy == null || round == null)
        {
            Debug.LogError("Pixie Pantry: icon files are missing in " + Folder + ". Run Docs/tools/make_icons.py first.");
            return false;
        }

        // Names shown under the icon and in Settings > Apps.
        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = CompanyName;

        // Default icon (used by any platform without its own icons).
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);

        // Android: the kinds are looked up by name, so this file compiles even on a Unity
        // install without the Android module.
        NamedBuildTarget android = NamedBuildTarget.Android;
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
        {
            string name = kind.ToString();
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
            foreach (PlatformIcon icon in icons)
            {
                if (name.Contains("Adaptive"))
                {
                    icon.SetTexture(bg, 0); // layer 0 = background
                    icon.SetTexture(fg, 1); // layer 1 = foreground
                }
                else if (name.Contains("Round")) icon.SetTexture(round);
                else if (name.Contains("Legacy")) icon.SetTexture(legacy);
            }
            PlayerSettings.SetPlatformIcons(android, kind, icons);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Pixie Pantry: app icons set (" + string.Join(", ",
            PlayerSettings.GetSupportedIconKinds(android).Select(k => k.ToString())) + " + default).");
        return true;
    }

    /// <summary>Icons must be sharp and keep their transparency: no compression, no mipmaps.</summary>
    private static void PrepareTexture(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
        bool changed = importer.textureType != TextureImporterType.Default
                       || importer.mipmapEnabled
                       || importer.textureCompression != TextureImporterCompression.Uncompressed
                       || importer.npotScale != TextureImporterNPOTScale.None
                       || !importer.alphaIsTransparency;
        if (!changed) return;
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }
}
