/// <summary>
/// Things the game counts for the Sticker Book. Each is one number in SaveData.stats,
/// indexed by this enum, so new stats can be added at the end without breaking old saves.
/// </summary>
public enum StatId
{
    FoodServed,
    BowlsServed,
    LevelsWon,
    PerfectWins,   // a win with 3 stars
    NoWiltWins,    // a win in a Freshness level with nothing wilted
    BoostersUsed,  // Blessing or Shelf
    CoinsEarned,
    WheelSpins,
    GiftsClaimed,
    GardenPlants,
    RushBowls,     // best Rush Hour score (a "best", not a running total)
    LooksOwned,
    WeeklyWins
}
