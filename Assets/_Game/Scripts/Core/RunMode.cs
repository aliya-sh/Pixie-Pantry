/// <summary>What kind of run the game scene is playing.</summary>
public enum RunMode
{
    Normal,   // a level from Level Select
    Rush,     // Rush Hour: endless orders, the belt speeds up, play until it jams
    Weekly    // this week's event: a known level with a twist, bonus once per week
}
