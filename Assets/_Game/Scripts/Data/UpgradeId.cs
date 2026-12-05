/// <summary>
/// Every upgrade in the shop. The number is also its slot in the save file,
/// so new upgrades are only ever added at the END of this list.
/// </summary>
public enum UpgradeId
{
    EnchantedShelf = 0, // park food from the loop on a shelf
    GoldenSpoon = 1,    // more coins from every run
    PixieHelper = 2,    // a pixie refreshes the stalest food
    WovenRibbon = 3,    // more loop slots; the ribbon evolves
    QueensBlessing = 4, // "undo" charges for the last released crate
    BowlCharms = 5      // bonus coins for every served bowl
}
