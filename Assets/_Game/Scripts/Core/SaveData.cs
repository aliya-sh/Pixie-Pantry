using UnityEngine;

/// <summary>
/// Everything that survives closing the game. JsonUtility turns this class into text
/// and back, so it only uses fields JsonUtility understands (ints, floats, arrays).
/// Arrays are indexed by level number or by (int)UpgradeId.
/// </summary>
[System.Serializable]
public class SaveData
{
    [Tooltip("Bump when the format changes, so old saves can be upgraded.")]
    public int version = 1;

    public int coins;
    [Tooltip("Index of the furthest level the player may play (0 = only Level 1).")]
    public int highestUnlocked;
    public int[] bestStars = new int[0];
    [Tooltip("Best clear time per level in seconds; 0 = never cleared.")]
    public float[] bestTimes = new float[0];
    public int[] upgradeLevels = new int[0];
    [Tooltip("Server day number of the last daily challenge bonus (0 = never). One bonus per day.")]
    public int dailyClaimedDay;

    [Header("Settings")]
    // An older save has none of the newer fields below; JsonUtility then keeps the default
    // written here, so old saves load with sensible settings.
    [Range(0f, 1f)] public float musicVolume = 0.8f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Tooltip("Mute keeps the slider's value, so unmuting brings the same volume back.")]
    public bool musicMuted;
    public bool sfxMuted;
    [Tooltip("Short buzzes on phones (refused crate, served bowl, win, lose).")]
    public bool vibration = true;
    [Tooltip("0 = Low, 1 = Medium, 2 = High (quality levels of the same names).")]
    public int graphicsQuality = 1;
    [Tooltip("30 or 60 frames per second.")]
    public int targetFps = 60;
    [Tooltip("Pip's hint box and the start-of-level tips.")]
    public bool showTips = true;

    /// <summary>Copies only the Settings fields (Reset progress keeps them).</summary>
    public void CopySettingsFrom(SaveData other)
    {
        musicVolume = other.musicVolume;
        sfxVolume = other.sfxVolume;
        musicMuted = other.musicMuted;
        sfxMuted = other.sfxMuted;
        vibration = other.vibration;
        graphicsQuality = other.graphicsQuality;
        targetFps = other.targetFps;
        showTips = other.showTips;
    }

    /// <summary>Grows the arrays when levels or upgrades are added, keeping old values.</summary>
    public void EnsureSize(int levelCount, int upgradeCount)
    {
        bestStars = Resize(bestStars, levelCount);
        bestTimes = Resize(bestTimes, levelCount);
        upgradeLevels = Resize(upgradeLevels, upgradeCount);
        highestUnlocked = Mathf.Clamp(highestUnlocked, 0, Mathf.Max(0, levelCount - 1));
    }

    private static T[] Resize<T>(T[] array, int size)
    {
        if (array == null) array = new T[0];
        if (array.Length >= size) return array;
        var bigger = new T[size];
        System.Array.Copy(array, bigger, array.Length);
        return bigger;
    }
}
