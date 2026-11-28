using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One lane of crates. Crate 0 is the front crate (the only one the player can tap).
/// </summary>
[System.Serializable]
public class LaneData
{
    [Tooltip("Crates from front (0) to back.")]
    [SerializeField] private List<CrateData> crates = new List<CrateData>();

    public IReadOnlyList<CrateData> Crates => crates;

    public LaneData(List<CrateData> crates)
    {
        this.crates = crates;
    }
}
