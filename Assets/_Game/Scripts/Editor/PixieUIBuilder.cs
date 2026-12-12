using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// UI set-up for A4: makes sure TextMeshPro's essential resources are imported, turns the
/// Fredoka font into a TextMeshPro font asset, and creates the UITheme asset.
/// Called by Pixie Pantry > Build Scene.
/// </summary>
public static class PixieUIBuilder
{
    private const string UIDir = "Assets/_Game/UI";
    // Fredoka in three weights: Medium for normal text, SemiBold and Bold for headings.
    private const string MediumName = "Fredoka-Medium";
    private const string SemiBoldName = "Fredoka-SemiBold";
    private const string BoldName = "Fredoka-Bold";
    public const string ThemePath = UIDir + "/UITheme.asset";

    /// <summary>
    /// TextMeshPro needs its "essential resources" (shaders, settings) in the project.
    /// Returns false if they were missing: they are imported now and Build Scene must be run again.
    /// </summary>
    public static bool EnsureTextMeshPro()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return true;
        TMP_PackageResourceImporter.ImportResources(true, false, false);
        EditorUtility.DisplayDialog("TextMesh Pro",
            "TextMesh Pro's essential resources are being imported.\n\n" +
            "When the import has finished, run Pixie Pantry > Build Scene again.", "OK");
        return false;
    }

    public static UITheme BuildTheme()
    {
        if (!AssetDatabase.IsValidFolder(UIDir)) Directory.CreateDirectory(UIDir);
        AssetDatabase.Refresh();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UITheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }

        // Fill an empty font slot with Fredoka (keeps a font chosen by hand).
        var so = new SerializedObject(theme);
        SerializedProperty fontProp = so.FindProperty("font");
        if (fontProp.objectReferenceValue == null)
        {
            TMP_FontAsset fredoka = BuildFredoka();
            if (fredoka != null)
            {
                fontProp.objectReferenceValue = fredoka;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        AssetDatabase.SaveAssets();

        // Cut the painted UI sheet into sprites and give them to the theme (if the sheet is there).
        Sprite[] sheet = PixieUISheetImporter.SliceSheet();
        if (sheet != null) PixieUISheetImporter.StoreInTheme(sheet);
        return theme;
    }

    /// <summary>
    /// Makes the Fredoka font assets and links them: text marked Bold uses the real
    /// Fredoka-Bold letters (weight 700) and &lt;font-weight=600&gt; uses SemiBold, instead of
    /// TextMeshPro faking bold by thickening Medium.
    /// </summary>
    private static TMP_FontAsset BuildFredoka()
    {
        TMP_FontAsset medium = LoadOrCreateFontAsset(MediumName);
        if (medium == null) return null;
        TMP_FontAsset semiBold = LoadOrCreateFontAsset(SemiBoldName);
        TMP_FontAsset bold = LoadOrCreateFontAsset(BoldName);

        TMP_FontWeightPair[] weights = medium.fontWeightTable;
        if (semiBold != null) weights[6].regularTypeface = semiBold; // 600
        if (bold != null) weights[7].regularTypeface = bold;         // 700 = FontStyles.Bold
        EditorUtility.SetDirty(medium);
        AssetDatabase.SaveAssets();
        return medium;
    }

    /// <summary>
    /// A dynamic SDF font asset made from a Fredoka .ttf. "Dynamic" means TextMeshPro adds
    /// each letter to the atlas texture the first time it is shown, so any text works.
    /// </summary>
    private static TMP_FontAsset LoadOrCreateFontAsset(string fileName)
    {
        string path = $"{UIDir}/{fileName} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        Font source = null;
        foreach (string guid in AssetDatabase.FindAssets(fileName, new[] { "Assets/_Game/Art" }))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(assetPath) != fileName) continue;
            source = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
            if (source != null) break;
        }
        if (source == null)
        {
            Debug.LogWarning($"Builder: {fileName}.ttf not found in Assets/_Game/Art.");
            return null;
        }

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        font.name = fileName + " SDF";
        AssetDatabase.CreateAsset(font, path);
        // The atlas texture and material must be saved inside the font asset, or they are lost.
        font.material.name = fileName + " SDF Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (Texture2D atlas in font.atlasTextures)
        {
            atlas.name = fileName + " SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, font);
        }
        AssetDatabase.SaveAssets();
        return font;
    }
}
