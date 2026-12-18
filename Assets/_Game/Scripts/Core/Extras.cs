using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything outside the levels that keeps the game fresh between runs: the daily gift
/// basket, the Fortune Wheel, the Sticker Book, the Recipe Book, Looks and the Pixie Garden.
/// It lives on the GameManager object (one for the whole session) and listens to the
/// gameplay events to count things (food served, wins, boosters...). The menus only read
/// it and call its Claim/Buy methods; every change is saved at once.
/// </summary>
public class Extras : MonoBehaviour
{
    /// <summary>Raised after anything here changed (the menu redraws its red dots and lists).</summary>
    public event Action Changed;

    private GameManager game;
    private ExtrasConfig config;
    private int runWilts; // wilts in the current run, for the "nothing wilted" sticker

    private static readonly DateTime DayZero = new DateTime(2026, 1, 1);
    private SaveData Save => SaveSystem.Data;
    public ExtrasConfig Config => config;

    public void Init(GameManager manager, ExtrasConfig extrasConfig)
    {
        game = manager;
        config = extrasConfig;
        CatchUpStats();
        // Static events: subscribed once for the whole session (this object never dies).
        // GameEvents clears them when Play mode starts, so nothing doubles up.
        GameEvents.IngredientServed += OnIngredientServed;
        GameEvents.BowlServed += OnBowlServed;
        GameEvents.BoosterUsed += OnBoosterUsed;
        GameEvents.IngredientWilted += OnWilted;
    }

    private void OnDestroy()
    {
        GameEvents.IngredientServed -= OnIngredientServed;
        GameEvents.BowlServed -= OnBowlServed;
        GameEvents.BoosterUsed -= OnBoosterUsed;
        GameEvents.IngredientWilted -= OnWilted;
    }

    // =====================================================================
    // Days and weeks (the device's own calendar: these extras work offline)
    // =====================================================================

    /// <summary>Today as a number (1 = 1 Jan 2026), from the device clock.</summary>
    public static int Today => (int)(DateTime.Now.Date - DayZero).TotalDays + 1;

    /// <summary>This week as a number; it changes every 7 days.</summary>
    public static int ThisWeek => Today / 7 + 1;

    // =====================================================================
    // Stats (what the Sticker Book counts)
    // =====================================================================

    public int Stat(StatId id)
    {
        int i = (int)id;
        return i < Save.stats.Count ? Save.stats[i] : 0;
    }

    /// <summary>Adds to a counter. Saving is left to the caller (often many adds, one save).</summary>
    public void AddStat(StatId id, int amount)
    {
        int i = (int)id;
        while (Save.stats.Count <= i) Save.stats.Add(0); // old saves have shorter lists
        Save.stats[i] += amount;
    }

    /// <summary>
    /// Players who started before the Sticker Book existed already have wins in their save.
    /// Counting them here means their stickers are not stuck at zero. (RaiseStatTo never
    /// lowers a number, so running this every start is safe.)
    /// </summary>
    private void CatchUpStats()
    {
        int won = 0, perfect = 0;
        foreach (int stars in Save.bestStars)
        {
            if (stars > 0) won++;
            if (stars >= 3) perfect++;
        }
        RaiseStatTo(StatId.LevelsWon, won);
        RaiseStatTo(StatId.PerfectWins, perfect);
        RaiseStatTo(StatId.RushBowls, Save.rushBest);
        RaiseStatTo(StatId.LooksOwned, Save.looksOwned.Count);
        RaiseStatTo(StatId.GardenPlants, Save.gardenOwned.Count);
    }

    /// <summary>For "best" stats (Rush Hour): keeps the larger number.</summary>
    private void RaiseStatTo(StatId id, int value)
    {
        if (value > Stat(id)) AddStat(id, value - Stat(id));
    }

    private void OnIngredientServed(Ingredient item, Bowl bowl)
    {
        AddStat(StatId.FoodServed, 1);
        if (item != null && item.Type != null) AddRecipe(item.Type.DisplayName);
    }

    private void OnBowlServed(Bowl bowl) => AddStat(StatId.BowlsServed, 1);
    private void OnBoosterUsed() => AddStat(StatId.BoostersUsed, 1);
    private void OnWilted(Ingredient item) => runWilts++;

    /// <summary>Called by the GameManager when a run starts.</summary>
    public void StartRun() => runWilts = 0;

    /// <summary>Called by the GameManager when a run is won (before it saves).</summary>
    public void RecordWin(int stars, bool freshnessLevel, int coins)
    {
        AddStat(StatId.LevelsWon, 1);
        if (stars >= 3) AddStat(StatId.PerfectWins, 1);
        if (freshnessLevel && runWilts == 0) AddStat(StatId.NoWiltWins, 1);
        AddStat(StatId.CoinsEarned, coins);
        Changed?.Invoke();
    }

    /// <summary>Called for every other payout (lost runs, gifts, wheel, stickers).</summary>
    public void RecordCoins(int coins) => AddStat(StatId.CoinsEarned, Mathf.Max(0, coins));

    public void RecordRush(int bowls) => RaiseStatTo(StatId.RushBowls, bowls);
    public void RecordWeeklyWin() => AddStat(StatId.WeeklyWins, 1);

    // =====================================================================
    // Daily gift basket
    // =====================================================================

    /// <summary>True if today's basket has not been opened yet.</summary>
    public bool GiftReady => Save.giftDay != Today;

    /// <summary>Which day of the 7 the next basket is (0-6). Missing a day starts again at 0.</summary>
    public int GiftIndex
    {
        get
        {
            int days = Mathf.Max(1, config.GiftDays.Count);
            if (Save.giftDay == Today) return (Save.giftStreak - 1 + days) % days; // opened: show today's
            bool continues = Save.giftDay == Today - 1;                          // came back yesterday
            return continues ? Save.giftStreak % days : 0;
        }
    }

    /// <summary>Opens today's basket. Returns its contents, or null if already opened today.</summary>
    public ExtrasConfig.GiftDay ClaimGift()
    {
        if (!GiftReady || config.GiftDays.Count == 0) return null;
        int index = GiftIndex;
        ExtrasConfig.GiftDay gift = config.GiftDays[index];
        Save.giftStreak = index + 1 >= config.GiftDays.Count ? 0 : index + 1; // after day 7: day 1 again
        Save.giftDay = Today;
        AddStat(StatId.GiftsClaimed, 1);
        Pay(gift.coins, gift.blessings);
        return gift;
    }

    // =====================================================================
    // Fortune Wheel
    // =====================================================================

    public bool FreeSpinReady => Save.wheelFreeDay != Today;
    public bool AdSpinReady => !FreeSpinReady && Save.wheelAdDay != Today;

    /// <summary>
    /// Picks the prize (weighted at random) and pays it. The wheel animation is only
    /// for show: the result is decided here first, then the wheel turns to land on it.
    /// Returns the prize index, or -1 if no spin is left today.
    /// </summary>
    public int Spin(bool withAd)
    {
        if (withAd ? !AdSpinReady : !FreeSpinReady) return -1;
        if (withAd) Save.wheelAdDay = Today;
        else Save.wheelFreeDay = Today;

        float total = 0f;
        foreach (ExtrasConfig.WheelPrize p in config.WheelPrizes) total += p.weight;
        float roll = UnityEngine.Random.value * total;
        int index = 0;
        for (; index < config.WheelPrizes.Count - 1; index++)
        {
            roll -= config.WheelPrizes[index].weight;
            if (roll <= 0f) break;
        }
        AddStat(StatId.WheelSpins, 1);
        ExtrasConfig.WheelPrize prize = config.WheelPrizes[index];
        Pay(prize.coins, prize.blessings);
        return index;
    }

    /// <summary>Free Blessing charges waiting to be used in a level.</summary>
    public int BonusBlessings => Save.bonusBlessings;

    /// <summary>A level used one of the free Blessing charges.</summary>
    public void SpendBonusBlessing()
    {
        if (Save.bonusBlessings <= 0) return;
        Save.bonusBlessings--;
        SaveSystem.Save();
    }

    private void Pay(int coins, int blessings)
    {
        Save.bonusBlessings += Mathf.Max(0, blessings);
        RecordCoins(coins);
        if (coins > 0) game.AddCoins(coins); // also saves
        else SaveSystem.Save();
        Changed?.Invoke();
    }

    // =====================================================================
    // Sticker Book
    // =====================================================================

    public int Progress(ExtrasConfig.Sticker s) => Mathf.Min(Stat(s.stat), s.target);
    public bool IsDone(ExtrasConfig.Sticker s) => Stat(s.stat) >= s.target;
    public bool IsClaimed(ExtrasConfig.Sticker s) => Save.stickersClaimed.Contains(s.id);

    /// <summary>Finished stickers whose coins have not been collected (the red dot on the menu).</summary>
    public int StickersToClaim
    {
        get
        {
            int n = 0;
            foreach (ExtrasConfig.Sticker s in config.Stickers)
                if (IsDone(s) && !IsClaimed(s)) n++;
            return n;
        }
    }

    public bool ClaimSticker(ExtrasConfig.Sticker s)
    {
        if (!IsDone(s) || IsClaimed(s)) return false;
        Save.stickersClaimed.Add(s.id);
        Pay(s.coins, 0);
        return true;
    }

    // =====================================================================
    // Recipe Book
    // =====================================================================

    public int Served(string food)
    {
        int i = Save.recipeNames.IndexOf(food);
        return i >= 0 && i < Save.recipeCounts.Count ? Save.recipeCounts[i] : 0;
    }

    private void AddRecipe(string food)
    {
        int i = Save.recipeNames.IndexOf(food);
        if (i < 0)
        {
            Save.recipeNames.Add(food);
            Save.recipeCounts.Add(0);
            i = Save.recipeNames.Count - 1;
        }
        Save.recipeCounts[i]++;
    }

    /// <summary>0-3 stars: one for each milestone (10, 50, 150 served) reached.</summary>
    public int RecipeStars(string food)
    {
        int served = Served(food), stars = 0;
        foreach (int m in config.RecipeMilestones)
            if (served >= m) stars++;
        return stars;
    }

    /// <summary>How many must be served for the next star (0 when all are earned).</summary>
    public int NextMilestone(string food)
    {
        int served = Served(food);
        foreach (int m in config.RecipeMilestones)
            if (served < m) return m;
        return 0;
    }

    // =====================================================================
    // Looks (ribbon colours, Queen Mirabel's outfits)
    // =====================================================================

    public bool OwnsLook(ExtrasConfig.Look look) => Save.looksOwned.Contains(look.id);

    public bool IsWorn(ExtrasConfig.Look look) =>
        (look.slot == ExtrasConfig.LookSlot.Ribbon ? Save.ribbonLook : Save.outfitLook) == look.id;

    public bool BuyLook(ExtrasConfig.Look look)
    {
        if (OwnsLook(look) || !game.TrySpend(look.cost)) return false;
        Save.looksOwned.Add(look.id);
        AddStat(StatId.LooksOwned, 1);
        WearLook(look, true); // saves and raises Changed
        return true;
    }

    /// <summary>Puts a Look on (or takes it off, going back to the normal look).</summary>
    public void WearLook(ExtrasConfig.Look look, bool on)
    {
        if (!OwnsLook(look)) return;
        string id = on ? look.id : "";
        if (look.slot == ExtrasConfig.LookSlot.Ribbon) Save.ribbonLook = id;
        else Save.outfitLook = id;
        SaveSystem.Save();
        Changed?.Invoke();
    }

    /// <summary>The worn Look for a slot, or null for the normal look.</summary>
    public ExtrasConfig.Look Worn(ExtrasConfig.LookSlot slot) =>
        config.LookById(slot == ExtrasConfig.LookSlot.Ribbon ? Save.ribbonLook : Save.outfitLook);

    // =====================================================================
    // Pixie Garden
    // =====================================================================

    public bool Planted(ExtrasConfig.GardenItem item) => Save.gardenOwned.Contains(item.id);
    public int PlantCount => Save.gardenOwned.Count;

    /// <summary>Coins the garden adds to every won level.</summary>
    public int GardenBonus => PlantCount * config.GardenCoinsPerPlant;

    public bool Plant(ExtrasConfig.GardenItem item)
    {
        if (Planted(item) || !game.TrySpend(item.cost)) return false;
        Save.gardenOwned.Add(item.id);
        AddStat(StatId.GardenPlants, 1);
        SaveSystem.Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Red dots on the main menu: something is waiting to be collected.</summary>
    public bool AnythingToCollect => GiftReady || FreeSpinReady || StickersToClaim > 0;

    public void NotifyChanged() => Changed?.Invoke();
}
