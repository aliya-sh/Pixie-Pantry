using UnityEngine;

/// <summary>
/// The one asset the GameManager loads at start-up (from a Resources folder). It points to
/// the levels, the shop and the reward numbers, so the persistent GameManager needs no
/// scene references.
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Pixie Pantry/Game Config")]
public class GameConfig : ScriptableObject
{
    /// <summary>Path inside a Resources folder: Assets/_Game/Resources/GameConfig.asset.</summary>
    public const string ResourcePath = "GameConfig";

    [SerializeField] private LevelDatabase levels;
    [SerializeField] private UpgradeCatalog upgrades;
    [SerializeField] private RewardSettings rewards = new RewardSettings();
    [Tooltip("Font, colours and sizes shared by every screen.")]
    [SerializeField] private UITheme theme;
    [Tooltip("Mixer with exposed MusicVolume and SFXVolume (Settings sliders).")]
    [SerializeField] private UnityEngine.Audio.AudioMixer mixer;
    [Tooltip("Button, coin, star, win and lose sounds.")]
    [SerializeField] private SoundBank sounds;
    [Tooltip("Gift basket, wheel, stickers, recipes, looks, garden, Rush Hour and weekly event.")]
    [SerializeField] private ExtrasConfig extras;

    [Header("Online: daily challenge (REST call)")]
    [Tooltip("JSON file with the daily challenge. Edit the file online to change the challenge without a new build.")]
    [SerializeField] private string dailyChallengeUrl =
        "https://raw.githubusercontent.com/aliya-sh/Pixie-Pantry/main/Online/daily_challenge.json";
    [Tooltip("Seconds before a slow request counts as offline.")]
    [SerializeField, Min(1)] private int requestTimeout = 10;
    [Tooltip("How many times to try before showing the offline message.")]
    [SerializeField, Min(1)] private int requestAttempts = 3;
    [Tooltip("Seconds to wait before the 2nd try (the 3rd waits twice as long).")]
    [SerializeField, Min(0f)] private float retryDelay = 2f;

    [Header("Scenes (must be in Build Settings)")]
    [SerializeField] private string menuScene = "Menu";
    [SerializeField] private string gameScene = "Pantry";

    public LevelDatabase Levels => levels;
    public UpgradeCatalog Upgrades => upgrades;
    public RewardSettings Rewards => rewards;
    public UITheme Theme => theme;
    public UnityEngine.Audio.AudioMixer Mixer => mixer;
    public SoundBank Sounds => sounds;

    /// <summary>
    /// The extras settings. Before the builder has made the asset, a temporary one with the
    /// default numbers is used, so the extras still work (garden pictures need the asset).
    /// </summary>
    public ExtrasConfig Extras
    {
        get
        {
            if (extras != null) return extras;
            // Kept in a separate, unsaved field so the asset itself is never changed in Play mode.
            if (defaultExtras == null) defaultExtras = CreateInstance<ExtrasConfig>();
            return defaultExtras;
        }
    }

    [System.NonSerialized] private ExtrasConfig defaultExtras;
    public string DailyChallengeUrl => dailyChallengeUrl;
    public int RequestTimeout => requestTimeout;
    public int RequestAttempts => requestAttempts;
    public float RetryDelay => retryDelay;
    public string MenuScene => menuScene;
    public string GameScene => gameScene;
}
