/// <summary>What the game is doing right now. Only the GameManager changes it.</summary>
public enum GameState
{
    Menu,    // splash, main menu, level select, shop, settings
    Playing, // a level is running
    Paused,  // a level is frozen (Time.timeScale = 0)
    Won,     // the level was cleared; result screen
    Lost     // the level was lost; result screen
}
