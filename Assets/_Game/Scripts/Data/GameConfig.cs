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

    [Header("Scenes (must be in Build Settings)")]
    [SerializeField] private string menuScene = "Menu";
    [SerializeField] private string gameScene = "Pantry";

    public LevelDatabase Levels => levels;
    public UpgradeCatalog Upgrades => upgrades;
    public RewardSettings Rewards => rewards;
    public UITheme Theme => theme;
    public UnityEngine.Audio.AudioMixer Mixer => mixer;
    public SoundBank Sounds => sounds;
    public string MenuScene => menuScene;
    public string GameScene => gameScene;
}
