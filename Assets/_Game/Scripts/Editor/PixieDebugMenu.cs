using UnityEditor;
using UnityEngine;

/// <summary>
/// Testing helpers for Play mode, so the late levels (up to 50) can be checked without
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

    [MenuItem("Pixie Pantry/Debug/Pause Now")]
    private static void PauseNow()
    {
        GameplayManager manager = Object.FindAnyObjectByType<GameplayManager>(); // menu click, not Update
        if (manager != null) manager.Pause();
        else Debug.Log("Pixie Pantry: start a level first.");
    }

    [MenuItem("Pixie Pantry/Debug/Pause Now", true)]
    private static bool CanPause() => Application.isPlaying;

    /// <summary>Opens the level scene, so Play starts straight in a level (no menu clicks).</summary>
    [MenuItem("Pixie Pantry/Debug/Open Level Scene")]
    private static void OpenLevelScene()
    {
        if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Pantry.unity");
    }

    [MenuItem("Pixie Pantry/Debug/Open Level Scene", true)]
    private static bool CanOpenLevel() => !Application.isPlaying;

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
    /// <summary>
    /// Prints the first endless levels (after the hand-made ones) with their ribbon speed,
    /// clock and world, to check the endless difficulty ramp without playing 50 levels.
    /// </summary>
    [MenuItem("Pixie Pantry/Debug/Print Endless Levels")]
    private static void PrintEndless()
    {
        string[] found = AssetDatabase.FindAssets("t:LevelDatabase");
        if (found.Length == 0) { Debug.LogError("No LevelDatabase asset."); return; }
        var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(found[0]));
        var text = new System.Text.StringBuilder($"Endless: {db.Endless}, hand-made levels: {db.Count}\n");
        foreach (int i in new[] { 25, 49, 50, 51, 74, 75, 100, 125, 150, 175, 200 })
        {
            PuzzleLevel l = db.Get(i);
            text.AppendLine($"Level {i + 1}: {l.LevelName} | speed {l.BeltSpeed:0.00} | clock {l.TimeLimit:0} " +
                $"(3-star {l.ThreeStarTime:0}) | world {db.WorldIndex(i) + 1} {db.WorldName(db.WorldIndex(i))} | {db.WorldFor(i).name}");
        }
        Debug.Log(text.ToString());
    }
}
