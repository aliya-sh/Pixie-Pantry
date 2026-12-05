using System;
using UnityEngine;

/// <summary>
/// A static "message board". Gameplay scripts raise events here; the HUD, sounds and
/// particles listen. This keeps gameplay code from needing references to the UI.
///
/// Rule: every listener subscribes in OnEnable and unsubscribes in OnDisable, because
/// Restart reloads the scene and a destroyed listener left on a static event would crash.
/// </summary>
public static class GameEvents
{
    public static event Action<Crate> CrateReleased;
    public static event Action<Crate> CrateRejected;
    public static event Action<Ingredient, Bowl> IngredientServed;
    public static event Action<Bowl> BowlServed;
    public static event Action<Ingredient> IngredientWilted;
    public static event Action<Ingredient> IngredientRefreshed; // Pixie Helper made it fresh
    public static event Action BoosterUsed;                     // Blessing or Shelf
    public static event Action<int, int> LoopCountChanged;   // used, capacity
    public static event Action<int, int> CompostChanged;     // count, limit
    public static event Action<int, float> LevelWon;         // stars, time
    public static event Action<LoseReason> LevelLost;

    public static void RaiseCrateReleased(Crate crate) => CrateReleased?.Invoke(crate);
    public static void RaiseCrateRejected(Crate crate) => CrateRejected?.Invoke(crate);
    public static void RaiseIngredientServed(Ingredient item, Bowl bowl) => IngredientServed?.Invoke(item, bowl);
    public static void RaiseBowlServed(Bowl bowl) => BowlServed?.Invoke(bowl);
    public static void RaiseIngredientWilted(Ingredient item) => IngredientWilted?.Invoke(item);
    public static void RaiseIngredientRefreshed(Ingredient item) => IngredientRefreshed?.Invoke(item);
    public static void RaiseBoosterUsed() => BoosterUsed?.Invoke();
    public static void RaiseLoopCountChanged(int used, int capacity) => LoopCountChanged?.Invoke(used, capacity);
    public static void RaiseCompostChanged(int count, int limit) => CompostChanged?.Invoke(count, limit);
    public static void RaiseLevelWon(int stars, float time) => LevelWon?.Invoke(stars, time);
    public static void RaiseLevelLost(LoseReason reason) => LevelLost?.Invoke(reason);

    // With "Enter Play Mode Options" (no domain reload) static fields survive between
    // Play sessions. Clearing them here means old listeners can never leak in.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearAll()
    {
        CrateReleased = null;
        CrateRejected = null;
        IngredientServed = null;
        BowlServed = null;
        IngredientWilted = null;
        IngredientRefreshed = null;
        BoosterUsed = null;
        LoopCountChanged = null;
        CompostChanged = null;
        LevelWon = null;
        LevelLost = null;
    }
}
