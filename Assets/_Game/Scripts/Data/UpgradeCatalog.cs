using System.Collections.Generic;
using UnityEngine;

/// <summary>All upgrades in the order the shop shows them.</summary>
[CreateAssetMenu(fileName = "UpgradeCatalog", menuName = "Pixie Pantry/Upgrade Catalog")]
public class UpgradeCatalog : ScriptableObject
{
    [SerializeField] private List<UpgradeData> upgrades = new List<UpgradeData>();

    public IReadOnlyList<UpgradeData> All => upgrades;

    /// <summary>The asset for an upgrade id, or null if it is not in the catalog.</summary>
    public UpgradeData Get(UpgradeId id)
    {
        foreach (UpgradeData u in upgrades)
            if (u != null && u.Id == id) return u;
        return null;
    }
}
