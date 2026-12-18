using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu Pixie Pantry > Setup Quality Levels. Makes the three levels the Settings screen
/// chooses between, for phones (Android and iOS):
///   Low     Mobile_Low_RPAsset   draws at 65 % resolution, no shadows
///   Medium  Mobile_RPAsset       the existing mobile setup (80 %, hard shadows)  - default
///   High    Mobile_High_RPAsset  full resolution, soft shadows, 4x anti-aliasing
/// The "PC" level stays as it is for the Windows build (it is excluded on phones, and the
/// three phone levels are excluded on Windows). Running it again only refreshes the assets.
///
/// All three phone URP assets use the same Mobile_Renderer, so URP keeps the shader
/// variants that any of them needs when it strips shaders for an Android build.
///
/// It also puts the Editor's own quality level back after Play mode, because the game
/// switches quality from the saved setting while playing.
/// </summary>
[InitializeOnLoad]
public static class PixieQualitySetup
{
    private const string SettingsDir = "Assets/Settings/";
    private const string MediumAsset = SettingsDir + "Mobile_RPAsset.asset";
    private const string LowAsset = SettingsDir + "Mobile_Low_RPAsset.asset";
    private const string HighAsset = SettingsDir + "Mobile_High_RPAsset.asset";
    private const string EditorLevelKey = "PixiePantry.EditorQualityLevel";

    static PixieQualitySetup()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                SessionState.SetInt(EditorLevelKey, QualitySettings.GetQualityLevel());
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                int level = SessionState.GetInt(EditorLevelKey, -1);
                if (level >= 0 && level < QualitySettings.names.Length && level != QualitySettings.GetQualityLevel())
                    QualitySettings.SetQualityLevel(level, false);
            }
        };
    }

    [MenuItem("Pixie Pantry/Setup Quality Levels")]
    public static void Setup()
    {
        RenderPipelineAsset medium = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MediumAsset);
        if (medium == null)
        {
            Debug.LogError("Pixie Pantry: " + MediumAsset + " not found; quality levels not changed.");
            return;
        }
        RenderPipelineAsset low = CopyAndTune(LowAsset, so =>
        {
            so.FindProperty("m_RenderScale").floatValue = 0.65f;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = false;
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            so.FindProperty("m_MSAA").intValue = 1;
        });
        RenderPipelineAsset high = CopyAndTune(HighAsset, so =>
        {
            so.FindProperty("m_RenderScale").floatValue = 1f;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_MSAA").intValue = 4;
        });

        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        SerializedProperty levels = quality.FindProperty("m_QualitySettings");

        if (IndexOf(levels, "Low") < 0)
        {
            // First run: the phone level is called "Mobile". It becomes "Medium", and copies
            // of it (same excluded platforms) become "Low" before it and "High" after it.
            int mobile = IndexOf(levels, "Mobile");
            if (mobile < 0) mobile = IndexOf(levels, "Medium");
            if (mobile < 0)
            {
                Debug.LogError("Pixie Pantry: no \"Mobile\" quality level found; nothing changed.");
                return;
            }
            levels.InsertArrayElementAtIndex(mobile);     // [mobile] and [mobile+1] are now both Mobile
            levels.InsertArrayElementAtIndex(mobile + 1); // and [mobile+2]
            levels.GetArrayElementAtIndex(mobile).FindPropertyRelative("name").stringValue = "Low";
            levels.GetArrayElementAtIndex(mobile + 1).FindPropertyRelative("name").stringValue = "Medium";
            levels.GetArrayElementAtIndex(mobile + 2).FindPropertyRelative("name").stringValue = "High";
            ShiftDefaults(quality, mobile);
        }

        SetPipeline(levels, "Low", low);
        SetPipeline(levels, "Medium", medium);
        SetPipeline(levels, "High", high);
        // Phones start on Medium (the game then applies the player's saved choice).
        SetDefault(quality, "Android", IndexOf(levels, "Medium"));
        SetDefault(quality, "iPhone", IndexOf(levels, "Medium"));
        int pc = IndexOf(levels, "PC");
        if (pc >= 0) SetDefault(quality, "Standalone", pc);
        quality.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("Pixie Pantry: quality levels are now " + string.Join(", ", QualitySettings.names) +
                  ". Phones: Low / Medium / High; Windows: PC.");
    }

    private static RenderPipelineAsset CopyAndTune(string path, System.Action<SerializedObject> tune)
    {
        if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path) == null)
            AssetDatabase.CopyAsset(MediumAsset, path);
        RenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);
        var so = new SerializedObject(asset);
        tune(so);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static int IndexOf(SerializedProperty levels, string name)
    {
        for (int i = 0; i < levels.arraySize; i++)
            if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) return i;
        return -1;
    }

    private static void SetPipeline(SerializedProperty levels, string name, RenderPipelineAsset asset)
    {
        int i = IndexOf(levels, name);
        if (i >= 0) levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = asset;
    }

    /// <summary>Two levels were inserted at 'at': default indexes after it move up by two.</summary>
    private static void ShiftDefaults(SerializedObject quality, int at)
    {
        SerializedProperty current = quality.FindProperty("m_CurrentQuality");
        if (current.intValue > at) current.intValue += 2;
        else if (current.intValue == at) current.intValue = at + 1; // Mobile -> Medium
        SerializedProperty map = quality.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < map.arraySize; i++)
        {
            SerializedProperty value = map.GetArrayElementAtIndex(i).FindPropertyRelative("second");
            if (value.intValue > at) value.intValue += 2;
            else if (value.intValue == at) value.intValue = at + 1;
        }
    }

    private static void SetDefault(SerializedObject quality, string platform, int level)
    {
        if (level < 0) return;
        SerializedProperty map = quality.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < map.arraySize; i++)
        {
            SerializedProperty pair = map.GetArrayElementAtIndex(i);
            if (pair.FindPropertyRelative("first").stringValue == platform)
                pair.FindPropertyRelative("second").intValue = level;
        }
    }
}
