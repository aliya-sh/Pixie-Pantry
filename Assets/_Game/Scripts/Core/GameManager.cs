using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The one object that lives for the whole session (DontDestroyOnLoad). It knows:
///   - the game state (Menu, Playing, Paused, Won, Lost),
///   - the player's progress (coins, upgrades, unlocked levels, best stars) through SaveSystem,
///   - which level to play, and how to move between scenes.
/// Other scripts ask it or listen to its events; nothing searches for it every frame.
/// It creates itself the first time anything uses GameManager.Instance, so any scene can
/// be played directly from the Editor.
/// </summary>
public class GameManager : MonoBehaviour
{
    private static GameManager instance;

    /// <summary>
    /// True while the manager exists. OnDisable/OnDestroy code must check this instead of
    /// using Instance: when Play stops, Instance would create a new manager in a closing scene.
    /// </summary>
    public static bool Exists => instance != null;

    public static GameManager Instance
    {
        get
        {
            if (instance == null) Create();
            return instance;
        }
    }

    // Statics survive between Play sessions when domain reload is off; clear them.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => instance = null;

    // Made before the first scene loads, so the saved settings (frame rate, quality,
    // volumes) are applied on startup, before anything is drawn.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateOnStartup()
    {
        if (instance == null) Create();
    }

    private static void Create()
    {
        var go = new GameObject("GameManager");
        DontDestroyOnLoad(go); // survives scene loads: one manager for the whole game
        instance = go.AddComponent<GameManager>();
        instance.Init();
    }

    // ---------- events ----------
    public event System.Action<GameState> StateChanged;
    public event System.Action<int> CoinsChanged;                 // new total
    public event System.Action<UpgradeId, int> UpgradeChanged;    // id, new level

    // ---------- state ----------
    public GameConfig Config { get; private set; }
    /// <summary>Music, menu sounds and the mixer (lives on this same object).</summary>
    public AudioManager Audio { get; private set; }
    /// <summary>The online daily challenge (lives on this same object).</summary>
    public DailyChallenge Daily { get; private set; }
    /// <summary>Gift basket, wheel, stickers, recipes, looks and garden (lives on this same object).</summary>
    public Extras Extras { get; private set; }
    /// <summary>Normal level, Rush Hour or the weekly event.</summary>
    public RunMode Mode { get; private set; } = RunMode.Normal;
    public GameState State { get; private set; } = GameState.Menu;
    /// <summary>Level to play next (index into the LevelDatabase). -1 = not chosen yet.</summary>
    public int CurrentLevel { get; private set; } = -1;
    /// <summary>Coins the last finished run paid (shown on the result screen, doubled by the ad).</summary>
    public int LastRunCoins { get; private set; }
    public bool LastRunAdClaimed { get; private set; }
    /// <summary>Daily challenge bonus paid by the last win (0 = none). Shown on the win screen.</summary>
    public int LastDailyBonus { get; private set; }

    private SaveData Save => SaveSystem.Data;

    private void Init()
    {
        DeviceSettings.Apply(Save); // frame rate, graphics quality, vibration (needs no config)
        Config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
        if (Config == null)
        {
            Debug.LogError("GameManager: Resources/GameConfig.asset is missing. Run Pixie Pantry > Build Scene.");
            return;
        }
        Save.EnsureSize(LevelCount, System.Enum.GetValues(typeof(UpgradeId)).Length);
        // The unlock mark can never pass the last level, so a save made when the game had 25
        // levels stops at Level 25 even after it was won. If the last unlocked level has
        // stars and new levels were added since, open the next one.
        int top = Save.highestUnlocked;
        if (top + 1 < LevelCount && top < Save.bestStars.Length && Save.bestStars[top] > 0)
        {
            Save.highestUnlocked = top + 1;
            Save.EnsureSize(LevelCount, System.Enum.GetValues(typeof(UpgradeId)).Length);
            SaveSystem.Save();
        }
        Audio = gameObject.AddComponent<AudioManager>();
        Audio.Init(Config);
        Daily = gameObject.AddComponent<DailyChallenge>();
        Daily.Init(Config);
        Extras = gameObject.AddComponent<Extras>();
        Extras.Init(this, Config.Extras);
    }

    // ---------- state machine ----------

    public void SetState(GameState state)
    {
        if (State == state) return;
        State = state;
        // Only Paused freezes time. Every other state runs at normal speed.
        Time.timeScale = state == GameState.Paused ? 0f : 1f;
        StateChanged?.Invoke(state);
    }

    public void SetPaused(bool paused)
    {
        if (paused && State == GameState.Playing) SetState(GameState.Paused);
        else if (!paused && State == GameState.Paused) SetState(GameState.Playing);
    }

    // ---------- levels ----------

    /// <summary>Levels in Level Select. In endless mode this grows by one with every new unlock.</summary>
    public int LevelCount => Config != null && Config.Levels != null ? Config.Levels.PlayableCount(Save.highestUnlocked) : 0;

    public PuzzleLevel GetLevel(int index) => Config != null ? Config.Levels.Get(index) : null;

    // Rush Hour and the weekly event play a temporary copy of a level (never saved).
    private PuzzleLevel variant;

    /// <summary>The level the game scene should build: the chosen level, or the Rush/weekly copy.</summary>
    public PuzzleLevel CurrentPuzzle => Mode != RunMode.Normal && variant != null ? variant : GetLevel(CurrentLevel);

    public bool IsUnlocked(int index) => index >= 0 && index <= Save.highestUnlocked;

    public int BestStars(int index) => index >= 0 && index < Save.bestStars.Length ? Save.bestStars[index] : 0;

    public float BestTime(int index) => index >= 0 && index < Save.bestTimes.Length ? Save.bestTimes[index] : 0f;

    public int TotalStars()
    {
        int total = 0;
        foreach (int s in Save.bestStars) total += s;
        return total;
    }

    /// <summary>Used by the level scene when it was started directly in the Editor.</summary>
    public void SetCurrentLevel(int index) => CurrentLevel = Mathf.Clamp(index, 0, Mathf.Max(0, LevelCount - 1));

    // ---------- coins ----------

    public int Coins => Save.coins;

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Save.coins += amount;
        SaveSystem.Save();
        CoinsChanged?.Invoke(Save.coins);
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || Save.coins < amount) return false;
        Save.coins -= amount;
        SaveSystem.Save();
        CoinsChanged?.Invoke(Save.coins);
        return true;
    }

    // ---------- upgrades ----------

    public int UpgradeLevel(UpgradeId id)
    {
        int i = (int)id;
        return i < Save.upgradeLevels.Length ? Save.upgradeLevels[i] : 0;
    }

    /// <summary>The effect of an upgrade at its current level (0 if not bought).</summary>
    public float UpgradeValue(UpgradeId id)
    {
        UpgradeData data = Config != null ? Config.Upgrades.Get(id) : null;
        return data != null ? data.ValueAt(UpgradeLevel(id)) : 0f;
    }

    public int NextCost(UpgradeData upgrade) => upgrade.CostAt(UpgradeLevel(upgrade.Id));

    /// <summary>Buys one level if it is not maxed and the player can pay. Saves at once.</summary>
    public bool TryBuy(UpgradeData upgrade)
    {
        int level = UpgradeLevel(upgrade.Id);
        if (upgrade.IsMaxed(level)) return false;
        if (!TrySpend(upgrade.CostAt(level))) return false;
        Save.upgradeLevels[(int)upgrade.Id] = level + 1;
        SaveSystem.Save();
        UpgradeChanged?.Invoke(upgrade.Id, level + 1);
        return true;
    }

    // ---------- daily challenge ----------

    /// <summary>Today's challenge level, or -1 while it is loading or offline.</summary>
    public int DailyLevel => Daily != null ? Daily.LevelFor(Save.highestUnlocked + 1) : -1;

    /// <summary>True once today's bonus has been paid.</summary>
    public bool DailyDoneToday => Daily != null && Daily.Status == DailyStatus.Ready && Save.dailyClaimedDay == Daily.Day;

    // ---------- finishing a run ----------

    /// <summary>
    /// Pays the coins for a cleared level, records best stars/time and unlocks the next
    /// level, then saves. Returns the coins earned so the result screen can show them.
    /// </summary>
    public int RecordWin(int levelIndex, int stars, float time, int bowlsServed)
    {
        if (Mode == RunMode.Weekly) return RecordWeeklyWin(stars, bowlsServed);

        // Daily challenge: checked BEFORE the next level unlocks, because unlocking changes
        // which level is today's (it depends on how many levels are open).
        bool dailyWin = levelIndex == DailyLevel && !DailyDoneToday && stars >= Daily.MinStars;

        RewardSettings r = Config.Rewards;
        float coins = r.WinCoins + r.CoinsPerStar * stars
                      + UpgradeValue(UpgradeId.BowlCharms) * bowlsServed
                      + Extras.GardenBonus; // every plant in the Pixie Garden adds a little
        int earned = ApplySpoon(coins);

        if (levelIndex >= 0 && levelIndex < Save.bestStars.Length)
        {
            Save.bestStars[levelIndex] = Mathf.Max(Save.bestStars[levelIndex], stars);
            float best = Save.bestTimes[levelIndex];
            if (best <= 0f || time < best) Save.bestTimes[levelIndex] = time;
        }
        Save.highestUnlocked = Mathf.Clamp(Mathf.Max(Save.highestUnlocked, levelIndex + 1), 0, LevelCount - 1);
        // endless mode: the unlock above made the list one longer, so the save needs room for it
        Save.EnsureSize(LevelCount, System.Enum.GetValues(typeof(UpgradeId)).Length);

        FinishRun(earned);
        if (dailyWin)
        {
            Save.dailyClaimedDay = Daily.Day; // once per day
            LastDailyBonus = Daily.BonusCoins;
            AddCoins(LastDailyBonus);          // saves too
        }
        Extras.RecordWin(stars, GetLevel(levelIndex) != null && GetLevel(levelIndex).MaxLaps > 0, earned + LastDailyBonus);
        SaveSystem.Save();
        SetState(GameState.Won);
        // The bonus is not in LastRunCoins, so the 2x ad doubles only the run's own coins.
        return earned + LastDailyBonus;
    }

    /// <summary>Testing only (Pixie Pantry > Debug menu): opens every level so late ones can be checked.</summary>
    public void UnlockAllLevels()
    {
        // the hand-made levels only: in endless mode LevelCount grows with every unlock
        Save.highestUnlocked = Mathf.Max(Save.highestUnlocked, Config.Levels.Count - 1);
        Save.EnsureSize(LevelCount, System.Enum.GetValues(typeof(UpgradeId)).Length);
        SaveSystem.Save();
    }

    /// <summary>A lost run still pays a little, so trying is never wasted.</summary>
    public int RecordLoss()
    {
        int earned = ApplySpoon(Config.Rewards.LoseCoins);
        FinishRun(earned);
        Extras.RecordCoins(earned);
        SetState(GameState.Lost);
        return earned;
    }

    /// <summary>Golden Spoon: +10 % per level, rounded to whole coins.</summary>
    private int ApplySpoon(float coins) =>
        Mathf.RoundToInt(coins * (1f + UpgradeValue(UpgradeId.GoldenSpoon)));

    private void FinishRun(int earned)
    {
        LastDailyBonus = 0;
        LastRunCoins = earned;
        LastRunAdClaimed = false;
        AddCoins(earned); // AddCoins also saves
        SaveSystem.Save(); // saves the stars/unlock even when 0 coins were added
    }

    /// <summary>
    /// The mock rewarded ad finished: add the extra coins once (2× = the run's coins again).
    /// Returns the bonus, or 0 if it was already claimed.
    /// </summary>
    public int ClaimAdReward()
    {
        if (LastRunAdClaimed || LastRunCoins <= 0) return 0;
        LastRunAdClaimed = true;
        int bonus = LastRunCoins * (Config.Rewards.AdMultiplier - 1);
        AddCoins(bonus);
        return bonus;
    }

    // ---------- scenes ----------

    /// <summary>Starts a level. Time.timeScale goes back to 1 first, or the new scene would be frozen.</summary>
    public void PlayLevel(int index)
    {
        Mode = RunMode.Normal;
        variant = null;
        CurrentLevel = Mathf.Clamp(index, 0, Mathf.Max(0, LevelCount - 1));
        StartRun();
    }

    private void StartRun()
    {
        Extras.StartRun();
        LoadScene(Config.GameScene, GameState.Playing);
    }

    /// <summary>Plays the same run again: the same level, or the same mode.</summary>
    public void RestartLevel()
    {
        if (Mode == RunMode.Rush) PlayRush();
        else if (Mode == RunMode.Weekly) PlayWeekly();
        else PlayLevel(CurrentLevel);
    }

    // ---------- Rush Hour (endless) ----------

    /// <summary>Levels cleared so far (the highest unlocked level is the first one not cleared).</summary>
    public int LevelsCleared => Save.highestUnlocked;

    public bool RushUnlocked => LevelsCleared >= Config.Extras.RushUnlockAfter;
    public int RushBest => Save.rushBest;

    /// <summary>
    /// Starts Rush Hour: a copy of the base level with the Rush numbers. Its first orders
    /// and crates come from a RushDirector, which the GameplayManager creates.
    /// </summary>
    public void PlayRush()
    {
        ExtrasConfig x = Config.Extras;
        PuzzleLevel baseLevel = GetLevel(x.RushBaseLevel);
        if (baseLevel == null) return;
        variant = baseLevel.MakeVariant("Rush Hour", "Orders never stop and the ribbon speeds up. How many bowls can you fill?",
            "Rush", new Color(0.96f, 0.45f, 0.35f));
        Mode = RunMode.Rush;
        CurrentLevel = x.RushBaseLevel; // the world look and board come from the base level
        StartRun();
    }

    /// <summary>A Rush run ended: pays per bowl, keeps the best score. Returns the coins.</summary>
    public int RecordRush(int bowls)
    {
        int earned = ApplySpoon(bowls * Config.Extras.RushCoinsPerBowl);
        LastRushWasBest = bowls > Save.rushBest;
        if (LastRushWasBest) Save.rushBest = bowls;
        Extras.RecordRush(bowls);
        Extras.RecordCoins(earned);
        FinishRun(earned);
        SetState(GameState.Lost);
        return earned;
    }

    public bool LastRushWasBest { get; private set; }

    // ---------- weekly event ----------

    public bool WeeklyUnlocked => LevelsCleared >= Config.Extras.WeeklyUnlockAfter && Config.Extras.WeeklyTwists.Count > 0;

    /// <summary>This week's twist (it changes every 7 days).</summary>
    public ExtrasConfig.WeeklyTwist WeeklyTwist =>
        Config.Extras.WeeklyTwists[global::Extras.ThisWeek % Config.Extras.WeeklyTwists.Count];

    /// <summary>This week's level: one the player has already cleared, picked by the week number.</summary>
    public int WeeklyLevel => LevelsCleared > 0 ? (global::Extras.ThisWeek * 3) % LevelsCleared : 0;

    public bool WeeklyDone => Save.weeklyClaimedWeek == global::Extras.ThisWeek;

    public void PlayWeekly()
    {
        ExtrasConfig.WeeklyTwist twist = WeeklyTwist;
        int index = WeeklyLevel;
        PuzzleLevel baseLevel = GetLevel(index);
        if (baseLevel == null) return;
        variant = baseLevel.MakeVariant($"{twist.title}: {baseLevel.LevelName}", twist.rule, "Event", twist.color);
        variant.ApplyTwist(twist.speedScale, twist.slotChange, twist.wiltLaps);
        Mode = RunMode.Weekly;
        CurrentLevel = index;
        StartRun();
    }

    /// <summary>A won weekly event: normal coins, plus the weekly bonus the first time this week.</summary>
    private int RecordWeeklyWin(int stars, int bowlsServed)
    {
        RewardSettings r = Config.Rewards;
        int earned = ApplySpoon(r.WinCoins + r.CoinsPerStar * stars + UpgradeValue(UpgradeId.BowlCharms) * bowlsServed
                                 + Extras.GardenBonus);
        FinishRun(earned);
        if (!WeeklyDone)
        {
            Save.weeklyClaimedWeek = global::Extras.ThisWeek;
            LastDailyBonus = Config.Extras.WeeklyBonusCoins; // shown like the daily bonus on the win screen
            AddCoins(LastDailyBonus);
            Extras.RecordWeeklyWin();
        }
        Extras.RecordWin(stars, CurrentPuzzle != null && CurrentPuzzle.MaxLaps > 0, earned + LastDailyBonus);
        SaveSystem.Save();
        SetState(GameState.Won);
        return earned + LastDailyBonus;
    }

    /// <summary>The next level if it is unlocked, otherwise -1 (always -1 in Rush and events).</summary>
    public int NextUnlockedLevel()
    {
        if (Mode != RunMode.Normal) return -1;
        int next = CurrentLevel + 1;
        return next < LevelCount && IsUnlocked(next) ? next : -1;
    }

    /// <summary>Which menu screen to open when the menu scene loads (Splash only on a cold start).</summary>
    public MenuScreen RequestedScreen { get; private set; } = MenuScreen.Splash;

    /// <summary>Loads the menu scene and opens the given screen there (e.g. the Shop from a result).</summary>
    public void GoToMenu(MenuScreen screen)
    {
        RequestedScreen = screen;
        if (Application.CanStreamedLevelBeLoaded(Config.MenuScene))
            LoadScene(Config.MenuScene, GameState.Menu);
        else
            RestartLevel(); // menu scene missing: keep playing instead of failing
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // Assets/_Game/Plugins/WebGL/PixieQuit.jslib: shows a "thanks for playing" page.
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void PixieShowQuitPage();
#endif

    /// <summary>
    /// Closes the game (Quit buttons). Progress is saved first. Application.Quit does
    /// nothing in the Editor, so there it stops Play mode instead. A browser tab cannot be
    /// closed by the game, so the web build stops and shows a "you can close this tab" page.
    /// </summary>
    public void QuitGame()
    {
        SaveSystem.Save();
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        PixieShowQuitPage();
        Application.Quit();
#else
        Application.Quit();
#endif
    }

    // ---------- settings ----------
    // Every setter saves at once (SaveData is JSON in PlayerPrefs) and applies the change,
    // and DeviceSettings.Apply runs at startup, so settings hold after the app is closed.

    public float MusicVolume => Save.musicVolume;
    public float SfxVolume => Save.sfxVolume;
    public bool MusicMuted => Save.musicMuted;
    public bool SfxMuted => Save.sfxMuted;
    /// <summary>What the mixer actually plays at: 0 while muted.</summary>
    public float EffectiveMusicVolume => Save.musicMuted ? 0f : Save.musicVolume;
    public float EffectiveSfxVolume => Save.sfxMuted ? 0f : Save.sfxVolume;
    public bool Vibration => Save.vibration;
    public int GraphicsQuality => Save.graphicsQuality;
    public int TargetFps => Save.targetFps;
    public bool ShowTips => Save.showTips;

    public event System.Action VolumesChanged;
    /// <summary>Raised after any setting changed (the Settings screen redraws its toggles).</summary>
    public event System.Action SettingsChanged;

    /// <summary>Sets a volume (0..1) and saves it at once, so it survives closing the game.</summary>
    public void SetVolumes(float music, float sfx)
    {
        Save.musicVolume = Mathf.Clamp01(music);
        Save.sfxVolume = Mathf.Clamp01(sfx);
        SaveSystem.Save();
        VolumesChanged?.Invoke();
    }

    public void SetMuted(bool music, bool sfx)
    {
        Save.musicMuted = music;
        Save.sfxMuted = sfx;
        SaveSystem.Save();
        VolumesChanged?.Invoke();
        SettingsChanged?.Invoke();
    }

    public void SetVibration(bool on)
    {
        Save.vibration = on;
        ApplySettingsAndSave();
        if (on) Haptics.Tap(); // a little buzz says "this is what it feels like"
    }

    /// <summary>0 = Low, 1 = Medium, 2 = High.</summary>
    public void SetGraphicsQuality(int level)
    {
        Save.graphicsQuality = Mathf.Clamp(level, 0, DeviceSettings.QualityNames.Length - 1);
        ApplySettingsAndSave();
    }

    public void SetTargetFps(int fps)
    {
        Save.targetFps = fps <= 30 ? 30 : 60;
        ApplySettingsAndSave();
    }

    public void SetShowTips(bool on)
    {
        Save.showTips = on;
        ApplySettingsAndSave();
    }

    private void ApplySettingsAndSave()
    {
        DeviceSettings.Apply(Save);
        SaveSystem.Save();
        SettingsChanged?.Invoke();
    }

    /// <summary>Settings › Reset progress (after the player confirms). Settings are kept.</summary>
    public void ResetProgress()
    {
        var settings = new SaveData();
        settings.CopySettingsFrom(Save); // keep the player's volumes and options
        SaveSystem.ResetAll();
        Save.EnsureSize(LevelCount, System.Enum.GetValues(typeof(UpgradeId)).Length);
        Save.CopySettingsFrom(settings);
        SaveSystem.Save();
        CoinsChanged?.Invoke(Save.coins);
    }

    private void LoadScene(string sceneName, GameState newState)
    {
        Time.timeScale = 1f;
        SetState(newState);
        SceneManager.LoadScene(sceneName);
    }

    // ---------- saving at the right moments ----------

    // Mobile: the app can be killed while in the background, so save when it is paused.
    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save();
    }

    private void OnApplicationQuit() => SaveSystem.Save();
}
