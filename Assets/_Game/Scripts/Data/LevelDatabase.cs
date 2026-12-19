using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ordered list of levels. "Next level" just moves to the next entry here.
/// After the last level the game is endless: it replays the later levels again and again,
/// each round a little harder (faster ribbon, shorter clock).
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

    [Header("Endless mode (after the last level)")]
    [Tooltip("Keep making levels after the last one, so the puzzle never ends.")]
    [SerializeField] private bool endless = true;
    [Tooltip("Endless levels repeat the levels from this number to the last one (26 = worlds 6-10).")]
    [SerializeField, Min(1)] private int endlessFromLevel = 26;
    [Tooltip("Ribbon speed added each endless round (round 1 = the first time through).")]
    [SerializeField, Min(0f)] private float speedPerRound = 0.1f;
    [Tooltip("The ribbon never goes faster than this.")]
    [SerializeField, Min(1f)] private float maxBeltSpeed = 4.5f;
    [Tooltip("The time limit shrinks by this part each round (0.08 = 8 % shorter).")]
    [SerializeField, Range(0f, 0.3f)] private float clockCutPerRound = 0.08f;
    [Tooltip("The clock never drops below the 3-star time x this, so good play can always win.\n" +
             "Checked with Docs/tools/endless_check.py: 1.1 keeps every level winnable for 6+ rounds.")]
    [SerializeField, Range(1f, 2f)] private float clockFloor = 1.1f;

    // Endless levels are made when first asked for, then kept (never saved as assets).
    [System.NonSerialized] private Dictionary<int, PuzzleLevel> endlessLevels;

    /// <summary>The hand-made levels.</summary>
    public int Count => levels.Count;
    public bool Endless => endless && levels.Count > 0;

    /// <summary>
    /// How many levels Level Select shows: all hand-made ones, and in endless mode also one
    /// more world of locked endless levels after the furthest level reached (so the player
    /// can see the game goes on; a win opens the next one and the list keeps growing).
    /// </summary>
    public int PlayableCount(int highestUnlocked)
    {
        if (!Endless) return levels.Count;
        int reached = Mathf.Max(levels.Count, highestUnlocked + 1);
        int fullWorlds = Mathf.CeilToInt(reached / (float)levelsPerWorld) * levelsPerWorld;
        return fullWorlds + levelsPerWorld;
    }

    private int PoolStart => Mathf.Clamp(endlessFromLevel - 1, 0, levels.Count - 1);
    private int PoolSize => levels.Count - PoolStart;

    /// <summary>For an endless level: which round it is (1, 2, ...), or 0 for a hand-made level.</summary>
    public int EndlessRound(int index) => Endless && index >= levels.Count ? (index - levels.Count) / PoolSize + 1 : 0;
    public int LevelsPerWorld => levelsPerWorld;

    /// <summary>The world a level belongs to (0-based), e.g. level index 7 = world 1.</summary>
    public int WorldIndex(int levelIndex) => Mathf.Max(0, levelIndex) / levelsPerWorld;

    /// <summary>The environment for a level, or null if no worlds are set up.</summary>
    public WorldEnvironment WorldFor(int levelIndex)
    {
        if (worlds.Count == 0) return null;
        return worlds[BaseWorld(WorldIndex(levelIndex))];
    }

    /// <summary>
    /// The world whose look a world number uses. Endless worlds reuse the looks of the
    /// worlds their levels come from (world 11 looks like world 6, and so on).
    /// </summary>
    private int BaseWorld(int world)
    {
        int handMade = Mathf.CeilToInt(levels.Count / (float)levelsPerWorld);
        if (Endless && world >= handMade)
        {
            int first = PoolStart / levelsPerWorld;
            world = first + (world - handMade) % Mathf.Max(1, handMade - first);
        }
        return Mathf.Clamp(world, 0, worlds.Count - 1);
    }

    /// <summary>A world's name for Level Select, e.g. "Moonlit Mill", or "Moonlit Mill · Round 2" when endless.</summary>
    public string WorldName(int world)
    {
        if (worlds.Count == 0) return "";
        WorldEnvironment env = worlds[BaseWorld(world)];
        string name = env != null ? env.WorldName : "";
        int round = EndlessRound(world * levelsPerWorld);
        return round > 0 ? $"{name} · Round {round + 1}" : name;
    }

    /// <summary>
    /// Returns the level at index. Past the last level, endless mode makes a harder copy of
    /// one of the later levels; without endless mode the index wraps around.
    /// </summary>
    public PuzzleLevel Get(int index)
    {
        if (levels.Count == 0) return null;
        if (index < levels.Count || !Endless) return levels[(int)Mathf.Repeat(index, levels.Count)];

        if (endlessLevels == null) endlessLevels = new Dictionary<int, PuzzleLevel>();
        if (endlessLevels.TryGetValue(index, out PuzzleLevel made) && made != null) return made;

        int round = EndlessRound(index);
        PuzzleLevel source = levels[PoolStart + (index - levels.Count) % PoolSize];
        if (source == null) return null;
        // "Round 2" because the first time through the hand-made levels was round 1.
        made = source.MakeVariant($"{source.LevelName} {Roman(round + 1)}", source.Hint,
            $"Round {round + 1}", source.BadgeColor);
        made.ApplyEndless(round, speedPerRound, maxBeltSpeed, clockCutPerRound, clockFloor);
        endlessLevels[index] = made;
        return made;
    }

    private static string Roman(int n)
    {
        string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
        return n < r.Length ? r[n] : n.ToString();
    }
}
