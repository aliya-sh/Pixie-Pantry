using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every tunable number of the extras outside the levels: the daily gift basket, the
/// Fortune Wheel, the Sticker Book, the Recipe Book, the Looks shop, the Pixie Garden,
/// Rush Hour and the weekly event. The defaults are written here, so the game works even
/// before the builder has made the asset (GameConfig then makes a temporary copy).
/// </summary>
[CreateAssetMenu(fileName = "ExtrasConfig", menuName = "Pixie Pantry/Extras Config")]
public class ExtrasConfig : ScriptableObject
{
    // ---------- small data classes (only used in this asset) ----------

    [System.Serializable]
    public class GiftDay
    {
        public int coins;
        [Tooltip("Free Queen's Blessing charges, kept until they are used in a level.")]
        public int blessings;
        public GiftDay(int coins, int blessings) { this.coins = coins; this.blessings = blessings; }
    }

    [System.Serializable]
    public class WheelPrize
    {
        public string label;
        public int coins;
        public int blessings;
        [Tooltip("Bigger = lands more often.")]
        [Min(0.01f)] public float weight = 1f;
        public Color color = Color.white;
        public WheelPrize(string label, int coins, int blessings, float weight, Color color)
        { this.label = label; this.coins = coins; this.blessings = blessings; this.weight = weight; this.color = color; }
    }

    [System.Serializable]
    public class Sticker
    {
        public string id;
        public string title;
        [TextArea] public string description;
        public StatId stat;
        [Min(1)] public int target = 1;
        [Min(0)] public int coins = 20;
        public Sticker(string id, string title, string description, StatId stat, int target, int coins)
        { this.id = id; this.title = title; this.description = description; this.stat = stat; this.target = target; this.coins = coins; }
    }

    [System.Serializable]
    public class Recipe
    {
        [Tooltip("Must match the IngredientType's display name.")]
        public string ingredient;
        public string title;
        [TextArea] public string story;
        public Recipe(string ingredient, string title, string story)
        { this.ingredient = ingredient; this.title = title; this.story = story; }
    }

    public enum LookSlot { Ribbon, Outfit }

    [System.Serializable]
    public class Look
    {
        public string id;
        public string name;
        public LookSlot slot;
        public Color color = Color.white;
        [Min(0)] public int cost = 100;
        public Look(string id, string name, LookSlot slot, Color color, int cost)
        { this.id = id; this.name = name; this.slot = slot; this.color = color; this.cost = cost; }
    }

    [System.Serializable]
    public class GardenItem
    {
        public string id;
        public string name;
        [Tooltip("Model file name; the builder fills 'model' from it.")]
        public string modelName;
        public GameObject model;
        [Min(0)] public int cost = 60;
        public GardenItem(string id, string name, string modelName, int cost)
        { this.id = id; this.name = name; this.modelName = modelName; this.cost = cost; }
    }

    [System.Serializable]
    public class WeeklyTwist
    {
        public string title;
        [TextArea] public string rule;
        [Tooltip("Belt speed is multiplied by this.")]
        [Min(0.5f)] public float speedScale = 1f;
        [Tooltip("Added to the loop slots (negative = a tighter loop).")]
        public int slotChange;
        [Tooltip("Food wilts after this many laps (0 = keep the level's own rule).")]
        [Min(0)] public int wiltLaps;
        public Color color = Color.white;
        public WeeklyTwist(string title, string rule, float speedScale, int slotChange, int wiltLaps, Color color)
        { this.title = title; this.rule = rule; this.speedScale = speedScale; this.slotChange = slotChange; this.wiltLaps = wiltLaps; this.color = color; }
    }

    // ---------- Daily gift basket ----------

    [Header("Daily gift basket (one claim per day; missing a day starts again at day 1)")]
    [SerializeField] private List<GiftDay> giftDays = new List<GiftDay>
    {
        new GiftDay(20, 0), new GiftDay(30, 0), new GiftDay(40, 0), new GiftDay(0, 1),
        new GiftDay(60, 0), new GiftDay(80, 0), new GiftDay(150, 2),
    };

    // ---------- Fortune Wheel ----------

    [Header("Fortune Wheel (one free spin a day, plus one after the mock ad)")]
    [SerializeField] private List<WheelPrize> wheelPrizes = new List<WheelPrize>
    {
        new WheelPrize("10", 10, 0, 3f, new Color(1f, 0.80f, 0.86f)),
        new WheelPrize("25", 25, 0, 2.5f, new Color(0.80f, 0.90f, 1f)),
        new WheelPrize("Bless", 0, 1, 1.5f, new Color(0.86f, 0.78f, 1f)),
        new WheelPrize("50", 50, 0, 1.5f, new Color(1f, 0.93f, 0.70f)),
        new WheelPrize("15", 15, 0, 3f, new Color(0.82f, 0.95f, 0.80f)),
        new WheelPrize("Bless x2", 0, 2, 0.7f, new Color(0.95f, 0.80f, 1f)),
        new WheelPrize("100", 100, 0, 0.6f, new Color(1f, 0.85f, 0.55f)),
        new WheelPrize("30", 30, 0, 2f, new Color(0.80f, 0.95f, 0.95f)),
    };
    [Tooltip("Seconds the wheel spins.")]
    [SerializeField, Min(0.5f)] private float spinTime = 3.2f;
    [Tooltip("Whole turns before it slows down on the prize.")]
    [SerializeField, Min(1)] private int spinTurns = 5;

    // ---------- Sticker Book ----------

    [Header("Sticker Book (each sticker pays its coins once)")]
    [SerializeField] private List<Sticker> stickers = new List<Sticker>
    {
        new Sticker("first_win", "First Feast", "Win your first level.", StatId.LevelsWon, 1, 20),
        new Sticker("ten_wins", "Busy Kitchen", "Win 10 levels.", StatId.LevelsWon, 10, 60),
        new Sticker("perfect", "Perfect Plate", "Win a level with 3 stars.", StatId.PerfectWins, 1, 30),
        new Sticker("perfect10", "Star Chef", "Win 10 levels with 3 stars.", StatId.PerfectWins, 10, 100),
        new Sticker("food100", "Snack Sorter", "Serve 100 pieces of food.", StatId.FoodServed, 100, 40),
        new Sticker("food1000", "Pantry Master", "Serve 1000 pieces of food.", StatId.FoodServed, 1000, 150),
        new Sticker("bowls50", "Bowl Buddy", "Fill 50 bowls.", StatId.BowlsServed, 50, 50),
        new Sticker("fresh", "Fresh as Dew", "Win a Freshness level with nothing wilted.", StatId.NoWiltWins, 1, 40),
        new Sticker("booster10", "Little Helper", "Use the Shelf or a Blessing 10 times.", StatId.BoostersUsed, 10, 40),
        new Sticker("coins1000", "Piggy Bank", "Earn 1000 coins in total.", StatId.CoinsEarned, 1000, 80),
        new Sticker("rush20", "Rush Runner", "Serve 20 bowls in one Rush Hour.", StatId.RushBowls, 20, 80),
        new Sticker("rush50", "Rush Legend", "Serve 50 bowls in one Rush Hour.", StatId.RushBowls, 50, 200),
        new Sticker("spins7", "Lucky Pixie", "Spin the Fortune Wheel 7 times.", StatId.WheelSpins, 7, 40),
        new Sticker("gifts7", "Loyal Friend", "Open 7 daily gift baskets.", StatId.GiftsClaimed, 7, 60),
        new Sticker("garden5", "Green Thumb", "Plant 5 things in the Pixie Garden.", StatId.GardenPlants, 5, 60),
        new Sticker("looks3", "Fashion Fairy", "Own 3 Looks.", StatId.LooksOwned, 3, 50),
        new Sticker("weekly", "Event Star", "Win a weekly event.", StatId.WeeklyWins, 1, 50),
    };

    // ---------- Recipe Book ----------

    [Header("Recipe Book (a page per food; stars at these serve counts)")]
    [SerializeField] private int[] recipeMilestones = { 10, 50, 150 };
    [SerializeField] private List<Recipe> recipes = new List<Recipe>
    {
        new Recipe("Strawberry", "Strawberry Dew Tart", "Baked at sunrise, when the dew still sits on the berries."),
        new Recipe("Blueberry", "Moonberry Muffins", "Queen Mirabel's favourite. She hides one in her hat for later."),
        new Recipe("Lemon", "Sunny Lemon Fizz", "One sip and your wings tingle for an hour."),
        new Recipe("Pear", "Honey Pear Crumble", "The bees of Honeybee Orchard insist on sharing."),
        new Recipe("Mushroom", "Toadstool Soup", "Warm, cosy and only a tiny bit magical."),
        new Recipe("Carrot", "Bunny Carrot Cake", "The garden rabbits trade their best carrots for a slice."),
        new Recipe("Grapes", "Starlight Grape Jelly", "It glows faintly in the dark pantry."),
        new Recipe("Cupcake", "Royal Cupcake Tower", "Served only at the Queen's Feast. Very wobbly."),
    };

    // ---------- Looks (shop tab) ----------

    [Header("Looks: ribbon colours and Queen Mirabel's outfits (looks only, no power)")]
    [SerializeField] private List<Look> looks = new List<Look>
    {
        new Look("ribbon_mint", "Mint Ribbon", LookSlot.Ribbon, new Color(0.62f, 0.90f, 0.78f), 80),
        new Look("ribbon_sky", "Sky Ribbon", LookSlot.Ribbon, new Color(0.62f, 0.80f, 0.98f), 80),
        new Look("ribbon_lilac", "Lilac Ribbon", LookSlot.Ribbon, new Color(0.78f, 0.66f, 0.95f), 120),
        new Look("ribbon_rainbow", "Sunset Ribbon", LookSlot.Ribbon, new Color(1f, 0.66f, 0.45f), 200),
        new Look("outfit_rose", "Rose Gown", LookSlot.Outfit, new Color(0.98f, 0.55f, 0.70f), 100),
        new Look("outfit_frost", "Frost Gown", LookSlot.Outfit, new Color(0.60f, 0.85f, 1f), 100),
        new Look("outfit_gold", "Golden Gown", LookSlot.Outfit, new Color(1f, 0.82f, 0.35f), 180),
        new Look("outfit_night", "Starry Night Gown", LookSlot.Outfit, new Color(0.35f, 0.32f, 0.62f), 250),
    };
    [Tooltip("How strongly an outfit colour tints Queen Mirabel (0 = not at all, 1 = flat colour).")]
    [SerializeField, Range(0f, 1f)] private float outfitStrength = 0.5f;

    // ---------- Pixie Garden ----------

    [Header("Pixie Garden (every plant adds coins to each win)")]
    [SerializeField] private List<GardenItem> garden = new List<GardenItem>
    {
        new GardenItem("tree_a", "Round Tree", "tree_single_A", 60),
        new GardenItem("pumpkin", "Pumpkin", "pumpkin_orange", 60),
        new GardenItem("tree_b", "Tall Tree", "tree_single_B", 80),
        new GardenItem("lantern", "Lantern", "lantern_standing", 90),
        new GardenItem("barrel", "Rain Barrel", "barrel", 90),
        new GardenItem("wheelbarrow", "Wheelbarrow", "wheelbarrow", 120),
        new GardenItem("candles", "Candles", "candle_triple", 120),
        new GardenItem("pine", "Golden Pine", "tree_pine_yellow_medium", 150),
        new GardenItem("table", "Tea Table", "table_round_A_decorated", 180),
        new GardenItem("flag", "Royal Flag", "flag_red", 200),
        new GardenItem("windmill", "Windmill", "building_windmill_blue", 300),
        new GardenItem("castle", "Tiny Castle", "building_castle_red", 500),
    };
    [Tooltip("Extra coins every won level pays for each thing planted.")]
    [SerializeField, Min(0)] private int gardenCoinsPerPlant = 2;

    // ---------- Rush Hour ----------

    [Header("Rush Hour (endless)")]
    [Tooltip("Its board, bowls and food types come from this level (0-based index).")]
    [SerializeField, Min(0)] private int rushBaseLevel = 1;
    [SerializeField, Min(1)] private int rushLoopSlots = 10;
    [SerializeField, Range(1, 3)] private int rushOpenBowls = 3;
    [SerializeField, Min(1)] private int rushBowlSize = 3;
    [Tooltip("Belt speed at the start.")]
    [SerializeField, Min(0.1f)] private float rushStartSpeed = 2.6f;
    [Tooltip("Belt speed added every minute.")]
    [SerializeField, Min(0f)] private float rushSpeedPerMinute = 0.8f;
    [SerializeField, Min(0.1f)] private float rushMaxSpeed = 6f;
    [Tooltip("Food in each new crate.")]
    [SerializeField, Min(1)] private int rushCrateSize = 3;
    [Tooltip("Every lane is kept at least this many crates deep.")]
    [SerializeField, Min(1)] private int rushLaneDepth = 2;
    [SerializeField, Min(0)] private int rushCoinsPerBowl = 3;
    [Tooltip("Rush Hour opens once this many levels are cleared.")]
    [SerializeField, Min(0)] private int rushUnlockAfter = 3;

    // ---------- Weekly event ----------

    [Header("Weekly event (a cleared level with a twist; the bonus pays once a week)")]
    [SerializeField] private List<WeeklyTwist> weeklyTwists = new List<WeeklyTwist>
    {
        new WeeklyTwist("Zoomy Week", "The ribbon runs 25% faster!", 1.25f, 0, 0, new Color(0.96f, 0.52f, 0.62f)),
        new WeeklyTwist("Frost Week", "Food wilts after 4 laps.", 1f, 0, 4, new Color(0.45f, 0.70f, 0.95f)),
        new WeeklyTwist("Snug Week", "One slot less on the ribbon.", 1f, -1, 0, new Color(0.62f, 0.45f, 0.85f)),
        new WeeklyTwist("Moon Week", "Faster ribbon and wilting food!", 1.15f, 0, 5, new Color(0.35f, 0.38f, 0.70f)),
    };
    [SerializeField, Min(0)] private int weeklyBonusCoins = 120;
    [SerializeField, Min(0)] private int weeklyUnlockAfter = 2;

    // ---------- read-only access ----------

    public IReadOnlyList<GiftDay> GiftDays => giftDays;
    public IReadOnlyList<WheelPrize> WheelPrizes => wheelPrizes;
    public float SpinTime => spinTime;
    public int SpinTurns => spinTurns;
    public IReadOnlyList<Sticker> Stickers => stickers;
    public IReadOnlyList<int> RecipeMilestones => recipeMilestones;
    public IReadOnlyList<Recipe> Recipes => recipes;
    public IReadOnlyList<Look> Looks => looks;
    public float OutfitStrength => outfitStrength;
    public IReadOnlyList<GardenItem> Garden => garden;
    public int GardenCoinsPerPlant => gardenCoinsPerPlant;
    public int RushBaseLevel => rushBaseLevel;
    public int RushLoopSlots => rushLoopSlots;
    public int RushOpenBowls => rushOpenBowls;
    public int RushBowlSize => rushBowlSize;
    public float RushStartSpeed => rushStartSpeed;
    public float RushSpeedPerMinute => rushSpeedPerMinute;
    public float RushMaxSpeed => rushMaxSpeed;
    public int RushCrateSize => rushCrateSize;
    public int RushLaneDepth => rushLaneDepth;
    public int RushCoinsPerBowl => rushCoinsPerBowl;
    public int RushUnlockAfter => rushUnlockAfter;
    public IReadOnlyList<WeeklyTwist> WeeklyTwists => weeklyTwists;
    public int WeeklyBonusCoins => weeklyBonusCoins;
    public int WeeklyUnlockAfter => weeklyUnlockAfter;

    /// <summary>The recipe page for a food, or null.</summary>
    public Recipe RecipeFor(string ingredient)
    {
        foreach (Recipe r in recipes)
            if (r.ingredient == ingredient) return r;
        return null;
    }

    public Look LookById(string id)
    {
        foreach (Look l in looks)
            if (l.id == id) return l;
        return null;
    }
}
