using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The referee. It builds the level from the PuzzleLevel asset, applies the tap rule,
/// and decides win and lose. The other scripts only do their own job and raise events;
/// every game rule lives here, in one place.
/// </summary>
public class GameplayManager : MonoBehaviour
{
    [Header("Level")]
    [Tooltip("Level played when this scene is started directly in the Editor (0 = Level 1). " +
             "From the menu, the GameManager decides.")]
    [SerializeField, Min(0)] private int startLevelIndex;

    [Header("Scene references")]
    [SerializeField] private LoopConveyor conveyor;
    [SerializeField] private LoopPath path;
    [Tooltip("All 3 bowls; only the first 'openBowls' are used.")]
    [SerializeField] private Bowl[] bowls = new Bowl[3];
    [SerializeField] private CompostPot compost;
    [SerializeField] private Transform lanesRoot;
    [SerializeField] private InputController input;
    [SerializeField] private HUD hud;
    [Tooltip("Dresses the board for the level's world (colours, props, particles).")]
    [SerializeField] private WorldScenery scenery;

    [Header("Greybox materials")]
    [SerializeField] private Material crateMaterial;
    [SerializeField] private Material coverMaterial;
    [SerializeField] private Material ingredientMaterial;

    [Header("Art (optional)")]
    [Tooltip("Crate model. Empty = brown box.")]
    [SerializeField] private GameObject cratePrefab;

    [Header("Layout")]
    [SerializeField, Min(0.1f)] private float laneSpacing = 2.4f;
    [SerializeField, Min(0.1f)] private float crateRowGap = 1.2f;
    [SerializeField, Min(0f)] private float crateSlideTime = 0.2f;
    [SerializeField, Min(0.1f)] private float bowlSpacing = 2.4f;
    [SerializeField, Min(0.05f)] private float ingredientSize = 0.45f;

    [Header("Hops (into bowls and compost)")]
    [SerializeField, Min(0.05f)] private float hopTime = 0.35f;
    [SerializeField, Min(0f)] private float hopHeight = 1.2f;

    [Header("Upgrades (A4)")]
    [Tooltip("The belt's renderer: Woven Ribbon changes its colour.")]
    [SerializeField] private Renderer beltRenderer;
    [Tooltip("Belt colour at Woven Ribbon level 0, 1, 2, 3 (pink, silver, gold, bright gold).")]
    [SerializeField] private Color[] ribbonColors =
    {
        new Color(0.97f, 0.63f, 0.77f), new Color(0.80f, 0.82f, 0.90f),
        new Color(0.96f, 0.80f, 0.40f), new Color(1f, 0.88f, 0.45f)
    };
    [Tooltip("Where parked food sits (Enchanted Shelf); each piece goes one step to the right.")]
    [SerializeField] private Vector3 shelfSpot = new Vector3(1.6f, 0.4f, -3.5f);
    [SerializeField] private Vector3 shelfStep = new Vector3(0.6f, 0f, 0f);
    [Tooltip("Enchanted Shelf never holds more than this many pieces.")]
    [SerializeField, Min(1)] private int maxShelfSpaces = 3;
    [Tooltip("Shelf level that adds the Frost Charm (parked food comes back fresh).")]
    [SerializeField, Min(1)] private int frostCharmLevel = 4;

    [Header("HUD")]
    [Tooltip("How many upcoming orders the HUD lists.")]
    [SerializeField, Min(0)] private int ordersPreview = 2;
    [Tooltip("How many times the open bowls pulse when a level has fewer bowls than usual.")]
    [SerializeField, Min(0)] private int bowlPulses = 3;
    [Tooltip("Seconds between winning and the result screen (time to see the queen cheer).")]
    [SerializeField, Min(0f)] private float winScreenDelay = 1.6f;
    [Tooltip("Seconds between losing and the result screen (time to see the shake).")]
    [SerializeField, Min(0f)] private float loseScreenDelay = 1.0f;

    private GameManager game;   // the persistent manager: progress, coins, scenes
    private int levelIndex;
    private PuzzleLevel level;
    private OrderQueue orders;
    private readonly List<Bowl> activeBowls = new List<Bowl>();
    private readonly List<CrateLane> lanes = new List<CrateLane>();
    private float timer;
    private int wiltedCount;
    private int bowlsServed;    // Bowl Charms pay per served bowl
    private bool gameOver;
    private int blessingsLeft;
    private int shelfSpaces;
    private bool frostCharm;
    private readonly List<Ingredient> parked = new List<Ingredient>();
    private int upgradeBlessings;   // charges from the Queen's Blessing upgrade
    private int blessingsUsed;      // beyond the upgrade's charges, free gift/wheel charges are spent
    private RushDirector rush;      // only in Rush Hour: invents endless orders and crates
    private int rushLaneDepth;

    public PuzzleLevel Level => level;
    public float ElapsedTime => timer;
    public int WiltedCount => wiltedCount;

    private void OnEnable()
    {
        if (input != null) input.CrateTapped += OnCrateTapped;
        GameEvents.BowlServed += OnBowlServed;
        GameEvents.IngredientWilted += OnIngredientWilted;
        GameEvents.CompostChanged += OnCompostChanged;
    }

    private void OnDisable()
    {
        if (input != null) input.CrateTapped -= OnCrateTapped;
        GameEvents.BowlServed -= OnBowlServed;
        GameEvents.IngredientWilted -= OnIngredientWilted;
        GameEvents.CompostChanged -= OnCompostChanged;
    }

    private void Start()
    {
        // The level index now lives in the GameManager, which survives scene loads.
        game = GameManager.Instance;
        if (game.CurrentLevel < 0) game.SetCurrentLevel(startLevelIndex);
        levelIndex = game.CurrentLevel;
        level = game.CurrentPuzzle; // the chosen level, or the Rush Hour / weekly event copy
        if (level == null)
        {
            Debug.LogError("GameplayManager: no level found. Check Resources/GameConfig and its LevelDatabase.", this);
            enabled = false;
            return;
        }
        if (game.Mode == RunMode.Rush) SetupRush(); // its crates and orders never run out
        else if (!level.Validate(out string msg))
            Debug.LogWarning($"Level '{level.LevelName}' may not be winnable:\n{msg}", level);

        hud.Init(levelIndex, level, game.NextUnlockedLevel() >= 0);
        if (scenery != null) scenery.Apply(game.Config.Levels.WorldFor(levelIndex));

        orders = new OrderQueue(level.Orders, level.BowlSize);
        if (rush != null) orders.Refill = rush.NextOrder; // before the bowls take their first orders
        BuildBowls();
        compost.Setup(level.CompostLimit, level.MaxLaps > 0, hopTime, hopHeight, level.MaxLaps);
        ApplyUpgrades(); // before the belt starts, so extra slots are in place
        BuildLanes();

        RefreshOrders();
        game.SetState(GameState.Playing);
        WarnAboutFewerBowls();
    }

    /// <summary>
    /// Rush Hour: the board comes from the base level, but the numbers come from the
    /// ExtrasConfig, and the first orders and crates from a RushDirector. The director only
    /// fills crates with food that orders will ask for, so the run is always fair.
    /// </summary>
    private void SetupRush()
    {
        ExtrasConfig x = game.Config.Extras;
        var types = new List<IngredientType>();
        foreach (IngredientType t in level.Orders)
            if (t != null && !types.Contains(t)) types.Add(t);
        if (types.Count == 0) return;

        rush = new RushDirector(types, x.RushBowlSize, x.RushCrateSize, x.RushStartSpeed, x.RushSpeedPerMinute, x.RushMaxSpeed);
        rushLaneDepth = x.RushLaneDepth;
        var firstOrders = new List<IngredientType>();
        for (int i = 0; i < x.RushOpenBowls; i++) firstOrders.Add(rush.NextOrder());
        var firstLanes = new List<LaneData>();
        int laneCount = Mathf.Clamp(level.Lanes.Count, 2, 4);
        for (int l = 0; l < laneCount; l++)
        {
            var crates = new List<CrateData>();
            for (int c = 0; c < rushLaneDepth; c++) crates.Add(new CrateData(rush.NextCrate(), false));
            firstLanes.Add(new LaneData(crates));
        }
        level.SetupRush(x.RushLoopSlots, x.RushOpenBowls, x.RushBowlSize, x.RushStartSpeed, firstOrders, firstLanes);
    }

    /// <summary>Rush Hour, every frame: speed the belt up and keep every lane stocked.</summary>
    private void UpdateRush()
    {
        conveyor.BeltSpeed = rush.SpeedAt(timer);
        foreach (CrateLane lane in lanes)
            if (lane.CrateCount < rushLaneDepth)
                lane.Add(MakeCrate(new CrateData(rush.NextCrate(), false)), false);
    }

    /// <summary>
    /// Playtest fix: a tester did not notice that Level 2 has only two bowls and filled the
    /// loop with food no bowl wanted. Fewer bowls than usual now gets a banner and the open
    /// bowls pulse, so the player looks at them before tapping.
    /// </summary>
    private void WarnAboutFewerBowls()
    {
        if (activeBowls.Count >= bowls.Length) return; // all bowls open: nothing to point out
        hud.ShowCallout(activeBowls.Count == 1 ? "Only one bowl open!" : $"Only {HUD.NumberWord(activeBowls.Count)} bowls open!");
        foreach (Bowl bowl in activeBowls) bowl.Pulse(bowlPulses);
    }

    /// <summary>Turns on the first openBowls bowls and spaces them evenly around x = 0.</summary>
    private void BuildBowls()
    {
        activeBowls.Clear();
        int n = Mathf.Min(level.OpenBowls, bowls.Length);
        for (int i = 0; i < bowls.Length; i++)
        {
            bool active = i < n;
            bowls[i].gameObject.SetActive(active);
            if (!active) continue;

            Vector3 p = bowls[i].transform.position;
            p.x = (i - (n - 1) / 2f) * bowlSpacing;
            bowls[i].transform.position = p;
            bowls[i].ServeDistance = path.ClosestDistance(p); // where on the loop this bowl "catches" food
            bowls[i].Setup(orders);
            activeBowls.Add(bowls[i]);
        }
    }

    /// <summary>One CrateLane per LaneData, centred: x = (i - (n-1)/2) * laneSpacing.</summary>
    private void BuildLanes()
    {
        lanes.Clear();
        int n = level.Lanes.Count;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject($"Lane {i + 1}");
            go.transform.SetParent(lanesRoot, false);
            go.transform.localPosition = new Vector3((i - (n - 1) / 2f) * laneSpacing, 0f, 0f);
            CrateLane lane = go.AddComponent<CrateLane>();
            lane.Setup(crateRowGap, crateSlideTime);
            foreach (CrateData data in level.Lanes[i].Crates)
                lane.Add(MakeCrate(data), true);
            lanes.Add(lane);
        }
    }

    private Crate MakeCrate(CrateData data) =>
        Crate.Create(data, cratePrefab, crateMaterial, coverMaterial, ingredientMaterial,
            ingredientSize, level.MaxLaps, conveyor.FollowSpeed);

    // ---------- Rule 1: the tap ----------

    private void OnCrateTapped(Crate crate)
    {
        if (gameOver) return;
        if (crate.Lane == null || crate.Lane.Front != crate) return; // only front crates react

        if (conveyor.FreeSlots >= 1)
        {
            conveyor.Enqueue(crate.Release());
            GameEvents.RaiseCrateReleased(crate);
            crate.Lane.RemoveFront();
        }
        else
        {
            // Refused: nothing is lost, the crate just says "No room!".
            crate.PlayReject();
            GameEvents.RaiseCrateRejected(crate);
        }
    }

    // ---------- Win ----------

    private void OnBowlServed(Bowl bowl)
    {
        bowlsServed++;
        RefreshOrders();
        if (gameOver || rush != null || orders.Remaining > 0) return; // Rush Hour has no win
        foreach (Bowl b in activeBowls)
            if (!b.IsClosed) return;
        Win();
    }

    private void RefreshOrders()
    {
        if (rush != null) hud.SetRushScore(bowlsServed, game.RushBest, orders.Peek(ordersPreview));
        else hud.SetOrders(bowlsServed, level.Orders.Count, orders.Peek(ordersPreview));
    }

    // ---------- Jam check (fail 1) ----------

    private void Update()
    {
        if (gameOver) return;
        timer += Time.deltaTime;
        hud.SetTime(timer, level.TimeLimit);
        if (rush != null) UpdateRush();

        // Time limit: every order must be served before the clock runs out.
        if (level.TimeLimit > 0f && timer >= level.TimeLimit)
        {
            Lose(LoseReason.TimeUp, "Time's up!");
            return;
        }

        // Jammed = food is on the loop, nothing new can get on (food waiting, or no crate
        // can be tapped), and nothing entered or left for a full lap (x maxLaps, because
        // with Freshness food may still wilt and free a slot).
        bool blocked = conveyor.Waiting > 0 || !AnyFrontTappable();
        float jamTime = conveyor.LapTime * Mathf.Max(1, level.MaxLaps);
        if (conveyor.OnLoop > 0 && blocked && conveyor.TimeSinceChange >= jamTime)
            Lose(LoseReason.ConveyorFull, conveyor.IsFull ? "The conveyor is full" : "The conveyor is stuck");
    }

    private bool AnyFrontTappable()
    {
        if (conveyor.FreeSlots < 1) return false;
        foreach (CrateLane lane in lanes)
            if (lane.Front != null) return true;
        return false;
    }

    // ---------- Freshness: replant + compost fail (fail 2) ----------

    private void OnIngredientWilted(Ingredient item)
    {
        wiltedCount++;

        // Put the lost food back as a 1-item crate at the back of the shortest lane,
        // so the orders can still be completed (the level stays winnable).
        CrateLane shortest = null;
        foreach (CrateLane lane in lanes)
            if (shortest == null || lane.CrateCount < shortest.CrateCount) shortest = lane;
        if (shortest != null)
            shortest.Add(MakeCrate(new CrateData(new List<IngredientType> { item.Type }, false)), false);
    }

    private void OnCompostChanged(int count, int limit)
    {
        if (!gameOver && count > limit)
            Lose(LoseReason.CompostFull, "The compost pot overflowed");
    }

    // ---------- End of level ----------

    /// <summary>Testing only (Pixie Pantry > Debug menu): ends the level at once, to check the result screens.</summary>
    public void DebugFinish(bool won)
    {
        if (gameOver) return;
        if (won) Win();
        else Lose(LoseReason.ConveyorFull, "The conveyor is full");
    }

    private void Win()
    {
        EndLevel();
        int stars = CalculateStars();
        GameEvents.RaiseLevelWon(stars, timer);
        // Wait a moment before covering the board, so the player sees the last bowl's
        // burst and Queen Mirabel cheering.
        float finalTime = timer;
        int wilted = wiltedCount;
        // Pays coins, saves best stars and unlocks the next level straight away.
        bool nextWasLocked = levelIndex + 1 < game.LevelCount && !game.IsUnlocked(levelIndex + 1);
        int coins = game.RecordWin(levelIndex, stars, finalTime, bowlsServed);
        bool canGoNext = game.NextUnlockedLevel() >= 0;
        bool newUnlock = nextWasLocked && game.IsUnlocked(levelIndex + 1); // for the "unlocked" sound
        StartCoroutine(AfterDelay(winScreenDelay, () => hud.ShowWin(stars, finalTime, wilted, coins, canGoNext, newUnlock)));
    }

    private void Lose(LoseReason reason, string message)
    {
        EndLevel();
        GameEvents.RaiseLevelLost(reason);
        if (rush != null)
        {
            // Rush Hour always ends this way: the score is the bowls filled.
            int served = bowlsServed;
            int pay = game.RecordRush(served);
            bool wasBest = game.LastRushWasBest;
            StartCoroutine(AfterDelay(loseScreenDelay, () => hud.ShowRushOver(served, game.RushBest, wasBest, pay)));
            return;
        }
        int coins = game.RecordLoss();
        StartCoroutine(AfterDelay(loseScreenDelay, () => hud.ShowLose(reason, message, coins)));
    }

    private static IEnumerator AfterDelay(float seconds, System.Action action)
    {
        yield return new WaitForSeconds(seconds);
        action();
    }

    // ---------- Upgrades bought in the shop ----------

    /// <summary>Reads the upgrade levels from the GameManager and applies them to this level.</summary>
    private void ApplyUpgrades()
    {
        // Woven Ribbon: +1 loop slot per level, and the ribbon evolves pink → silver → gold.
        int ribbon = game.UpgradeLevel(UpgradeId.WovenRibbon);
        conveyor.Setup(level, activeBowls, compost, hopTime, hopHeight, Mathf.RoundToInt(game.UpgradeValue(UpgradeId.WovenRibbon)));
        if (beltRenderer != null && ribbonColors.Length > 0)
        {
            var block = new MaterialPropertyBlock(); // changes this renderer only, not the material asset
            beltRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", ribbonColors[Mathf.Clamp(ribbon, 0, ribbonColors.Length - 1)]);
            beltRenderer.SetPropertyBlock(block);
        }

        // Pixie Helper: refreshes the stalest food every few seconds (only matters with Freshness).
        if (game.UpgradeLevel(UpgradeId.PixieHelper) > 0)
            PixieHelper.Create(path, conveyor, game.UpgradeValue(UpgradeId.PixieHelper), ingredientMaterial);

        // Queen's Blessing: undo charges for this level, plus free ones from gifts and the wheel.
        upgradeBlessings = Mathf.RoundToInt(game.UpgradeValue(UpgradeId.QueensBlessing));
        blessingsLeft = upgradeBlessings + game.Extras.BonusBlessings;
        hud.SetBlessings(blessingsLeft > 0 || game.UpgradeLevel(UpgradeId.QueensBlessing) > 0, blessingsLeft);

        ApplyLooks();

        // Enchanted Shelf: spaces for parked food, and the Frost Charm at its top level.
        int shelfLevel = game.UpgradeLevel(UpgradeId.EnchantedShelf);
        shelfSpaces = Mathf.Min(Mathf.RoundToInt(game.UpgradeValue(UpgradeId.EnchantedShelf)), maxShelfSpaces);
        frostCharm = shelfLevel >= frostCharmLevel;
        hud.SetShelf(shelfLevel > 0, 0, shelfSpaces);
    }

    /// <summary>
    /// Looks bought in the shop: a ribbon colour (instead of the Woven Ribbon colour) and an
    /// outfit colour for Queen Mirabel. They change only how things look, never the rules.
    /// </summary>
    private void ApplyLooks()
    {
        ExtrasConfig.Look ribbonLook = game.Extras.Worn(ExtrasConfig.LookSlot.Ribbon);
        if (ribbonLook != null && beltRenderer != null)
        {
            var block = new MaterialPropertyBlock();
            beltRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", ribbonLook.color);
            beltRenderer.SetPropertyBlock(block);
        }

        ExtrasConfig.Look outfit = game.Extras.Worn(ExtrasConfig.LookSlot.Outfit);
        if (outfit != null)
        {
            // Found once at the start (never in Update); the queen is optional art.
            QueenMirabel queen = FindFirstObjectByType<QueenMirabel>();
            if (queen != null) queen.SetOutfit(outfit.color, game.Config.Extras.OutfitStrength);
        }
    }

    /// <summary>
    /// Queen's Blessing: the food still waiting at the gate goes back into a crate at the
    /// front of the shortest lane. Useful when you released the wrong crate.
    /// </summary>
    public void UseBlessing()
    {
        if (gameOver || blessingsLeft <= 0 || conveyor.Waiting == 0) return;
        List<Ingredient> back = conveyor.TakeWaiting();
        var types = new List<IngredientType>();
        foreach (Ingredient item in back)
        {
            types.Add(item.Type);
            Destroy(item.gameObject); // the new crate makes fresh pieces
        }
        CrateLane shortest = null;
        foreach (CrateLane lane in lanes)
            if (shortest == null || lane.CrateCount < shortest.CrateCount) shortest = lane;
        if (shortest != null) shortest.AddFront(MakeCrate(new CrateData(types, false)));

        blessingsLeft--;
        blessingsUsed++;
        if (blessingsUsed > upgradeBlessings) game.Extras.SpendBonusBlessing(); // a free charge was used
        hud.SetBlessings(true, blessingsLeft);
        GameEvents.RaiseBoosterUsed();
    }

    /// <summary>
    /// Enchanted Shelf: the first press parks food that no open bowl wants (freeing loop
    /// slots); the second press sends it back to the gate. With the Frost Charm it comes back fresh.
    /// </summary>
    public void ToggleShelf()
    {
        if (gameOver || shelfSpaces <= 0) return;
        if (parked.Count == 0)
        {
            parked.AddRange(conveyor.ParkUnwanted(shelfSpaces, IsWanted));
            for (int i = 0; i < parked.Count; i++)
                parked[i].Park(shelfSpot + shelfStep * i, hopTime, hopHeight);
        }
        else
        {
            if (frostCharm)
                foreach (Ingredient item in parked) item.ResetLaps();
            conveyor.Enqueue(parked);
            parked.Clear();
        }
        hud.SetShelf(true, parked.Count, shelfSpaces);
        GameEvents.RaiseBoosterUsed();
    }

    /// <summary>True if an open bowl is waiting for this ingredient type right now.</summary>
    private bool IsWanted(IngredientType type)
    {
        foreach (Bowl bowl in activeBowls)
            if (bowl.IsOpen && bowl.Order == type) return true;
        return false;
    }

    private void EndLevel()
    {
        gameOver = true;
        conveyor.Stop();
        input.InputEnabled = false;
    }

    /// <summary>1 star for clearing, 2 if fast, 3 if very fast (and no wilts when the level asks).</summary>
    private int CalculateStars()
    {
        int stars = 1;
        if (timer <= level.TwoStarTime)
        {
            stars = 2;
            if (timer <= level.ThreeStarTime && (!level.ThreeStarNeedsNoWilt || wiltedCount == 0))
                stars = 3;
        }
        return stars;
    }

    /// <summary>Freezes the level (Time.timeScale = 0 through the GameManager) and opens the pause screen.</summary>
    public void Pause()
    {
        if (gameOver) return;
        game.SetPaused(true);
        hud.ShowPause();
    }

    public void Resume() => game.SetPaused(false);

    /// <summary>Reloads the scene = a clean restart without leaving Play mode.</summary>
    public void Restart() => game.RestartLevel();

    /// <summary>Plays the next level, but only once it is unlocked (by clearing this one).</summary>
    public void NextLevel()
    {
        int next = game.NextUnlockedLevel();
        if (next >= 0) game.PlayLevel(next);
    }
}
