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

    public int Count => levels.Count;

    /// <summary>Returns the level at index, wrapping around so the index is always valid.</summary>
    public PuzzleLevel Get(int index)
    {
        if (levels.Count == 0) return null;
        return levels[(int)Mathf.Repeat(index, levels.Count)];
    }
}
