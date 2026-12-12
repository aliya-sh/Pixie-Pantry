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

    [MenuItem("Pixie Pantry/Debug/Win Level Now", true)]
    [MenuItem("Pixie Pantry/Debug/Lose Level Now", true)]
    private static bool InPlayMode() => Application.isPlaying;
}
