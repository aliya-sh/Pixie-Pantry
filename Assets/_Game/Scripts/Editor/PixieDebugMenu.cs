using UnityEditor;
using UnityEngine;

/// <summary>
/// Testing helpers for Play mode, so the late levels (up to 25) can be checked without
/// winning every level first. Not part of the game: editor scripts are never in a build.
/// </summary>
public static class PixieDebugMenu
{
    [MenuItem("Pixie Pantry/Debug/Unlock All Levels")]
    private static void UnlockAll()
    {
        GameManager.Instance.UnlockAllLevels();
        Debug.Log($"Pixie Pantry: all {GameManager.Instance.LevelCount} levels unlocked (open Level Select again to see them).");
    }

    // The menu item is greyed out outside Play mode (the GameManager only exists while playing).
    [MenuItem("Pixie Pantry/Debug/Unlock All Levels", true)]
    private static bool CanUnlockAll() => Application.isPlaying;

    [MenuItem("Pixie Pantry/Debug/Win Level Now")]
    private static void WinNow() => Finish(true);

    [MenuItem("Pixie Pantry/Debug/Lose Level Now")]
    private static void LoseNow() => Finish(false);

    private static void Finish(bool won)
    {
        GameplayManager manager = Object.FindAnyObjectByType<GameplayManager>(); // menu click, not Update
        if (manager != null) manager.DebugFinish(won);
        else Debug.Log("Pixie Pantry: start a level first.");
    }

    /// <summary>Pretends a day has passed, so the gift basket and the free wheel spin can be tested again.</summary>
    [MenuItem("Pixie Pantry/Debug/New Day (gift + wheel)")]
    private static void NewDay()
    {
        SaveData save = SaveSystem.Data;
        if (save.giftDay == Extras.Today) save.giftDay = Extras.Today - 1; // keeps the streak going
        save.wheelFreeDay = 0;
        save.wheelAdDay = 0;
        SaveSystem.Save();
        GameManager.Instance.Extras.NotifyChanged();
        Debug.Log("Pixie Pantry: a new day: the gift basket and the wheel are ready again.");
    }

    [MenuItem("Pixie Pantry/Debug/Add 1000 Coins")]
    private static void AddCoins() => GameManager.Instance.AddCoins(1000);

    [MenuItem("Pixie Pantry/Debug/Win Level Now", true)]
    [MenuItem("Pixie Pantry/Debug/Lose Level Now", true)]
    [MenuItem("Pixie Pantry/Debug/New Day (gift + wheel)", true)]
    [MenuItem("Pixie Pantry/Debug/Add 1000 Coins", true)]
    private static bool InPlayMode() => Application.isPlaying;
}
