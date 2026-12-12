using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ordered list of levels. "Next level" just moves to the next entry here.
/// </summary>
[CreateAssetMenu(fileName = "LevelDatabase", menuName = "Pixie Pantry/Level Database")]
public class LevelDatabase : ScriptableObject
{
    [Tooltip("Levels in play order.")]
    [SerializeField] private List<PuzzleLevel> levels = new List<PuzzleLevel>();

    [Header("Worlds")]
    [Tooltip("Levels per world: levels 1-5 are world 1, 6-10 world 2, and so on.")]
    [SerializeField, Min(1)] private int levelsPerWorld = 5;
    [Tooltip("The look of each world, in order.")]
    [SerializeField] private List<WorldEnvironment> worlds = new List<WorldEnvironment>();

    public int Count => levels.Count;
    public int LevelsPerWorld => levelsPerWorld;

    /// <summary>The world a level belongs to (0-based), e.g. level index 7 = world 1.</summary>
    public int WorldIndex(int levelIndex) => Mathf.Max(0, levelIndex) / levelsPerWorld;

    /// <summary>The environment for a level, or null if no worlds are set up.</summary>
    public WorldEnvironment WorldFor(int levelIndex)
    {
        if (worlds.Count == 0) return null;
        return worlds[Mathf.Min(WorldIndex(levelIndex), worlds.Count - 1)];
    }

    /// <summary>A world's name for Level Select, e.g. "Moonlit Mill".</summary>
    public string WorldName(int world) =>
        world >= 0 && world < worlds.Count && worlds[world] != null ? worlds[world].WorldName : "";

    /// <summary>Returns the level at index, wrapping around so the index is always valid.</summary>
    public PuzzleLevel Get(int index)
    {
        if (levels.Count == 0) return null;
        return levels[(int)Mathf.Repeat(index, levels.Count)];
    }
}
