using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// All the data for one level (the brief's "PuzzleLevel ScriptableObject").
/// The game code reads these numbers instead of hard-coding them, so a level is
/// tuned in the Inspector without touching code.
/// </summary>
[CreateAssetMenu(fileName = "Level", menuName = "Pixie Pantry/Puzzle Level")]
public class PuzzleLevel : ScriptableObject
{
    [Header("Info")]
    [SerializeField] private string levelName = "New Level";
    [SerializeField, TextArea(2, 4)] private string hint = "";
    [Tooltip("Colour of the level badge in the HUD. Alpha 0 = the theme's dark plum.")]
    [SerializeField] private Color badgeColor = new Color(0f, 0f, 0f, 0f);
    [Tooltip("Extra word on the badge, e.g. \"Boss\" shows \"Level 5 · Boss\".")]
    [SerializeField] private string badgeLabel = "";

    [Header("Ribbon Loop")]
    [Tooltip("How many ingredients fit on the loop at once.")]
    [SerializeField, Min(1)] private int loopSlots = 12;

    [Tooltip("Belt speed in units per second (path is about 23.7 long).")]
    [SerializeField, Min(0.1f)] private float beltSpeed = 3f;

    [Header("Bowls and orders")]
    [Tooltip("How many recipe bowls are open at the same time.")]
    [SerializeField, Range(1, 3)] private int openBowls = 3;

    [Tooltip("Ingredients needed to fill one bowl.")]
    [SerializeField, Min(1)] private int bowlSize = 6;

    [Tooltip("Orders in the sequence the bowls take them.")]
    [SerializeField] private List<IngredientType> orders = new List<IngredientType>();

    [Header("Pantry shelf")]
    [Tooltip("1 to 4 lanes of crates.")]
    [SerializeField] private List<LaneData> lanes = new List<LaneData>();

    [Header("Freshness")]
    [Tooltip("Laps before food wilts. 0 turns Freshness off.")]
    [SerializeField, Min(0)] private int maxLaps = 0;

    [Tooltip("The level is lost when MORE than this many items are in the compost.")]
    [SerializeField, Min(0)] private int compostLimit = 3;

    [Header("Time limit")]
    [Tooltip("Seconds to serve every order, or the level is lost. 0 = no limit.")]
    [SerializeField, Min(0f)] private float timeLimit = 0f;

    [Header("Stars")]
    [Tooltip("Seconds or less for 2 stars.")]
    [SerializeField, Min(0f)] private float twoStarTime = 60f;

    [Tooltip("Seconds or less for 3 stars.")]
    [SerializeField, Min(0f)] private float threeStarTime = 45f;

    [Tooltip("If ticked, 3 stars also need zero wilted food.")]
    [SerializeField] private bool threeStarNeedsNoWilt;

    public string LevelName => levelName;
    public string Hint => hint;
    public Color BadgeColor => badgeColor;
    public string BadgeLabel => badgeLabel;
    public int LoopSlots => loopSlots;
    public float BeltSpeed => beltSpeed;
    public int OpenBowls => openBowls;
    public int BowlSize => bowlSize;
    public IReadOnlyList<IngredientType> Orders => orders;
    public IReadOnlyList<LaneData> Lanes => lanes;
    public int MaxLaps => maxLaps;
    public int CompostLimit => compostLimit;
    public float TimeLimit => timeLimit;
    public float TwoStarTime => twoStarTime;
    public float ThreeStarTime => threeStarTime;
    public bool ThreeStarNeedsNoWilt => threeStarNeedsNoWilt;

    /// <summary>
    /// Fills a freshly created asset. Only the scene builder calls this, and only for
    /// a new asset, so Inspector tuning is never overwritten by a rebuild.
    /// </summary>
    public void Configure(string levelName, string hint, int loopSlots, float beltSpeed,
        int openBowls, int bowlSize, List<IngredientType> orders, List<LaneData> lanes,
        int maxLaps, int compostLimit, float twoStarTime, float threeStarTime,
        bool threeStarNeedsNoWilt)
    {
        this.levelName = levelName;
        this.hint = hint;
        this.loopSlots = loopSlots;
        this.beltSpeed = beltSpeed;
        this.openBowls = openBowls;
        this.bowlSize = bowlSize;
        this.orders = orders;
        this.lanes = lanes;
        this.maxLaps = maxLaps;
        this.compostLimit = compostLimit;
        this.twoStarTime = twoStarTime;
        this.threeStarTime = threeStarTime;
        this.threeStarNeedsNoWilt = threeStarNeedsNoWilt;
    }

    /// <summary>
    /// A temporary copy of this level for Rush Hour or the weekly event. Instantiate copies
    /// every serialized field (lists too), so changing the copy never touches the saved asset.
    /// </summary>
    public PuzzleLevel MakeVariant(string variantName, string variantHint, string badge, Color badgeTint)
    {
        PuzzleLevel copy = Instantiate(this);
        copy.name = variantName;
        copy.levelName = variantName;
        copy.hint = variantHint;
        copy.badgeLabel = badge;
        copy.badgeColor = badgeTint;
        return copy;
    }

    /// <summary>
    /// Endless mode: each round the ribbon runs a little faster and the clock is shorter.
    /// The clock never drops below the 3-star time x floor (the 3-star time comes from a
    /// careful player's time), so the level stays winnable with good play.
    /// </summary>
    public void ApplyEndless(int round, float speedPerRound, float maxSpeed, float clockCut, float floor)
    {
        beltSpeed = Mathf.Max(beltSpeed, Mathf.Min(maxSpeed, beltSpeed + speedPerRound * round));
        if (timeLimit > 0f)
        {
            float shorter = timeLimit * Mathf.Max(0f, 1f - clockCut * round);
            timeLimit = Mathf.Min(timeLimit, Mathf.Max(shorter, threeStarTime * floor));
        }
    }

    /// <summary>Weekly twist: faster belt, fewer slots, or Freshness turned on.</summary>
    public void ApplyTwist(float speedScale, int slotChange, int wiltLaps)
    {
        beltSpeed *= speedScale;
        // Never fewer slots than open bowls + 2, so the level stays playable.
        loopSlots = Mathf.Max(openBowls + 2, loopSlots + slotChange);
        if (wiltLaps > 0 && (maxLaps == 0 || wiltLaps < maxLaps)) maxLaps = wiltLaps;
        timeLimit = 0f; // the twist is the challenge; no clock on top
    }

    /// <summary>Rush Hour: the board numbers, and the first orders and crates (more come later).</summary>
    public void SetupRush(int slots, int bowls, int size, float speed, List<IngredientType> firstOrders, List<LaneData> firstLanes)
    {
        loopSlots = slots;
        openBowls = bowls;
        bowlSize = size;
        beltSpeed = speed;
        orders = firstOrders;
        lanes = firstLanes;
        maxLaps = 0;
        timeLimit = 0f;
    }

    /// <summary>
    /// A level is only winnable if, for every food type, the crates hold exactly
    /// (orders of that type x bowlSize) items. Returns false with a readable message.
    /// </summary>
    public bool Validate(out string msg)
    {
        var problems = new StringBuilder();

        if (lanes.Count < 1 || lanes.Count > 4)
            problems.AppendLine($"Needs 1-4 lanes, has {lanes.Count}.");
        if (orders.Count == 0)
            problems.AppendLine("Has no orders.");

        // Count what the crates hold. A Dictionary keyed by the asset = reference compare.
        var inCrates = new Dictionary<IngredientType, int>();
        for (int l = 0; l < lanes.Count; l++)
        {
            if (lanes[l] == null) continue;
            for (int c = 0; c < lanes[l].Crates.Count; c++)
            {
                CrateData crate = lanes[l].Crates[c];
                if (crate == null || crate.Ingredients.Count == 0)
                {
                    problems.AppendLine($"Lane {l + 1} crate {c + 1} is empty.");
                    continue;
                }
                foreach (IngredientType type in crate.Ingredients)
                {
                    if (type == null)
                    {
                        problems.AppendLine($"Lane {l + 1} crate {c + 1} has an empty ingredient slot.");
                        continue;
                    }
                    inCrates.TryGetValue(type, out int n);
                    inCrates[type] = n + 1;
                }
            }
        }

        // Count what the orders need.
        var needed = new Dictionary<IngredientType, int>();
        foreach (IngredientType type in orders)
        {
            if (type == null)
            {
                problems.AppendLine("An order slot is empty.");
                continue;
            }
            needed.TryGetValue(type, out int n);
            needed[type] = n + bowlSize;
        }

        // Compare both ways, so extra food AND missing food are both reported.
        var allTypes = new HashSet<IngredientType>(inCrates.Keys);
        allTypes.UnionWith(needed.Keys);
        foreach (IngredientType type in allTypes)
        {
            inCrates.TryGetValue(type, out int have);
            needed.TryGetValue(type, out int need);
            if (have != need)
                problems.AppendLine($"{type.DisplayName}: {have} in crates but orders need {need}.");
        }

        msg = problems.ToString().TrimEnd();
        return problems.Length == 0;
    }

    private void OnValidate()
    {
        // A brand-new empty asset is not an error yet; skip it.
        if (lanes.Count == 0 && orders.Count == 0) return;

        if (!Validate(out string msg))
            Debug.LogWarning($"Level '{name}' is not winnable:\n{msg}", this);
    }
}
