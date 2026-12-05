using UnityEngine;

/// <summary>
/// Loads and saves SaveData as JSON text in PlayerPrefs. The GameManager calls Save()
/// the moment something changes (a purchase, a finished level, a slider), not only on
/// quit, because Android can close the app without calling OnApplicationQuit.
/// </summary>
public static class SaveSystem
{
    private const string Key = "PixiePantry.Save";

    private static SaveData data;

    /// <summary>The current save, loaded on first use.</summary>
    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        data = null;
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (System.Exception e)
            {
                // A broken save must never stop the game from starting.
                Debug.LogWarning("Save data could not be read, starting fresh: " + e.Message);
            }
        }
        if (data == null) data = new SaveData();
    }

    public static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save(); // write to disk now
    }

    /// <summary>Deletes all progress (Settings › Reset progress, or the editor menu).</summary>
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        data = new SaveData();
    }

    /// <summary>The save as readable JSON (editor debug menu).</summary>
    public static string ToJson() => JsonUtility.ToJson(Data, true);

    // Without a domain reload the cached data would survive between Play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => data = null;
}
