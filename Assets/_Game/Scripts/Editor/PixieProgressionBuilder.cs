using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the progression data (A4): the six upgrade assets, the UpgradeCatalog and the
/// GameConfig in a Resources folder, which the GameManager loads at start-up.
/// Called by Pixie Pantry > Build Scene. Existing assets are kept, so Inspector
/// balancing survives a rebuild; only empty references are filled.
/// </summary>
public static class PixieProgressionBuilder
{
    private const string UpgradesDir = "Assets/_Game/Data/Upgrades";
    private const string ResourcesDir = "Assets/_Game/Resources";
    public const string ConfigPath = ResourcesDir + "/GameConfig.asset";
    public const string MixerPath = "Assets/_Game/Audio/PixieMixer.mixer";

    public static GameConfig Build(LevelDatabase levels, UITheme theme)
    {
        foreach (string dir in new[] { UpgradesDir, ResourcesDir })
            if (!AssetDatabase.IsValidFolder(dir)) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();

        // name, description, accent, base cost, growth, max level, value at Lv1, per level, value text
        var upgrades = new List<UpgradeData>
        {
            Upgrade(UpgradeId.EnchantedShelf, "Enchanted Shelf",
                "Tap food on the ribbon to park it on a magic shelf; tap it again to send it back. " +
                "Parked food ages at half speed. Level 4 adds the Frost Charm: parked food stops ageing.",
                new Color(0.55f, 0.47f, 0.85f), 60, 1.5f, 4, 1f, 1f, "{0} shelf space(s)"),
            Upgrade(UpgradeId.GoldenSpoon, "Golden Spoon",
                "A golden spoon for the counter. Every run pays more coins, and the spoon shines brighter.",
                new Color(0.96f, 0.76f, 0.25f), 50, 1.5f, 5, 0.1f, 0.1f, "+{0:P0} coins"),
            Upgrade(UpgradeId.PixieHelper, "Pixie Helper",
                "A tiny pixie circles the ribbon and sprinkles dust on the stalest food, making it fresh again.",
                new Color(0.45f, 0.80f, 0.85f), 80, 1.6f, 3, 30f, -8f, "visits every {0} s"),
            Upgrade(UpgradeId.WovenRibbon, "Woven Ribbon",
                "Weave more slots into the ribbon. It evolves from pink to silver to gold.",
                new Color(0.93f, 0.45f, 0.62f), 70, 1.7f, 3, 1f, 1f, "+{0} loop slot(s)"),
            Upgrade(UpgradeId.QueensBlessing, "Queen's Blessing",
                "Queen Mirabel lends you her wand: send the food still waiting at the gate back into its crate.",
                new Color(0.62f, 0.42f, 0.78f), 45, 1.5f, 3, 1f, 1f, "{0} blessing(s) per level"),
            Upgrade(UpgradeId.BowlCharms, "Bowl Charms",
                "Charmed bowls glow and tip you coins for every order you serve.",
                new Color(0.49f, 0.76f, 0.42f), 40, 1.5f, 4, 2f, 2f, "+{0} coins per bowl"),
        };

        UpgradeCatalog catalog = LoadOrCreate<UpgradeCatalog>(UpgradesDir + "/UpgradeCatalog.asset", out _);
        var so = new SerializedObject(catalog);
        SerializedProperty list = so.FindProperty("upgrades");
        if (list.arraySize == 0)
        {
            list.arraySize = upgrades.Count;
            for (int i = 0; i < upgrades.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = upgrades[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GameConfig config = LoadOrCreate<GameConfig>(ConfigPath, out _);
        var cfg = new SerializedObject(config);
        SetIfEmpty(cfg, "levels", levels);
        SetIfEmpty(cfg, "upgrades", catalog);
        SetIfEmpty(cfg, "theme", theme);
        // The AudioMixer is made by hand once (see EXPLAIN); wire it when it exists.
        var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(MixerPath);
        if (mixer != null) SetIfEmpty(cfg, "mixer", mixer);
        SetIfEmpty(cfg, "sounds", BuildSounds());
        cfg.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.SaveAssets();
        return config;
    }

    private static UpgradeData Upgrade(UpgradeId id, string name, string description, Color accent,
        int baseCost, float growth, int maxLevel, float baseValue, float perLevel, string valueFormat)
    {
        string file = name.Replace(" ", "").Replace("'", "");
        UpgradeData u = LoadOrCreate<UpgradeData>($"{UpgradesDir}/{file}.asset", out bool created);
        if (created)
        {
            u.Configure(id, name, description, accent, baseCost, growth, maxLevel, baseValue, perLevel, valueFormat);
            EditorUtility.SetDirty(u);
        }
        return u;
    }

    private static void SetIfEmpty(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError($"Builder: field '{field}' not found on {so.targetObject.GetType().Name}.");
            return;
        }
        if (p.objectReferenceValue == null) p.objectReferenceValue = value;
    }

    /// <summary>
    /// The SoundBank, filled from the Kenney interface sounds in Art/Sounds (found by file
    /// name). A slot already filled by hand is kept; a missing file leaves the slot empty and
    /// the game uses a tone made in code.
    /// </summary>
    private static SoundBank BuildSounds()
    {
        SoundBank bank = LoadOrCreate<SoundBank>(ResourcesDir + "/SoundBank.asset", out _);
        var so = new SerializedObject(bank);
        SetIfEmpty(so, "click", Sound("click_002"));
        SetIfEmpty(so, "sliderTick", Sound("toggle_001"));
        SetIfEmpty(so, "coin", Sound("glass_002"));
        SetIfEmpty(so, "buy", Sound("confirmation_002"));
        SetIfEmpty(so, "error", Sound("error_001"));
        SetIfEmpty(so, "star", Sound("maximize_006"));
        SetIfEmpty(so, "unlock", Sound("maximize_003"));
        SetIfEmpty(so, "timerTick", Sound("tick_002"));
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bank);
        return bank;
    }

    private static AudioClip Sound(string fileName) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Game/Art/Sounds/{fileName}.ogg");

    private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        created = asset == null;
        if (created)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }
}
