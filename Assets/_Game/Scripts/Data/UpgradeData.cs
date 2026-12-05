using UnityEngine;

/// <summary>
/// One shop upgrade. Prices and effects live here, so the economy is balanced by
/// editing assets in the Inspector, not code.
/// Cost rule: cost to go from level L to L+1 = baseCost × costGrowth^L (it grows by a
/// percentage, so it always grows faster than the player's income).
/// </summary>
[CreateAssetMenu(fileName = "Upgrade", menuName = "Pixie Pantry/Upgrade")]
public class UpgradeData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private UpgradeId id;
    [SerializeField] private string displayName = "Upgrade";
    [SerializeField, TextArea(2, 4)] private string description = "";
    [Tooltip("Accent colour of this upgrade's card and icon in the shop.")]
    [SerializeField] private Color accent = Color.white;

    [Header("Price")]
    [SerializeField, Min(1)] private int baseCost = 50;
    [Tooltip("1.5 = each level costs 50 % more than the one before.")]
    [SerializeField, Min(1f)] private float costGrowth = 1.5f;
    [SerializeField, Min(1)] private int maxLevel = 5;

    [Header("Effect")]
    [Tooltip("The effect's value at level 1.")]
    [SerializeField] private float baseValue = 1f;
    [Tooltip("Added for every level after 1 (can be negative, e.g. a shorter wait).")]
    [SerializeField] private float valuePerLevel = 1f;
    [Tooltip("What the value means, shown in the shop, e.g. \"+{0} loop slots\". {0} = the value.")]
    [SerializeField] private string valueFormat = "{0}";

    public UpgradeId Id => id;
    public string DisplayName => displayName;
    public string Description => description;
    public Color Accent => accent;
    public int MaxLevel => maxLevel;

    /// <summary>Price to buy the next level when the upgrade is at 'level' (0 = not bought yet).</summary>
    public int CostAt(int level) => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, level));

    /// <summary>The effect at a level. Level 0 means "not bought", which is always 0.</summary>
    public float ValueAt(int level) => level <= 0 ? 0f : baseValue + valuePerLevel * (level - 1);

    /// <summary>Readable effect text for the shop, e.g. "+2 loop slots".</summary>
    public string DescribeValue(int level) => string.Format(valueFormat, ValueAt(level));

    public bool IsMaxed(int level) => level >= maxLevel;

    /// <summary>Fills a new asset. Only the builder calls this, and only for a new asset.</summary>
    public void Configure(UpgradeId id, string displayName, string description, Color accent,
        int baseCost, float costGrowth, int maxLevel, float baseValue, float valuePerLevel, string valueFormat)
    {
        this.id = id;
        this.displayName = displayName;
        this.description = description;
        this.accent = accent;
        this.baseCost = baseCost;
        this.costGrowth = costGrowth;
        this.maxLevel = maxLevel;
        this.baseValue = baseValue;
        this.valuePerLevel = valuePerLevel;
        this.valueFormat = valueFormat;
    }
}
