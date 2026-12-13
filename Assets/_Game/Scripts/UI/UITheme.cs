using TMPro;
using UnityEngine;

/// <summary>
/// The look of every screen in one asset: font, colours, sizes and animation timings.
/// Changing a colour here re-styles the whole game, so no screen hard-codes its own look.
/// </summary>
[CreateAssetMenu(fileName = "UITheme", menuName = "Pixie Pantry/UI Theme")]
public class UITheme : ScriptableObject
{
    [Header("Font")]
    [SerializeField] private TMP_FontAsset font;

    [Header("Surfaces")]
    [SerializeField] private Color panel = new Color(1f, 0.97f, 0.91f);           // cream cards
    [SerializeField] private Color panelShade = new Color(0.91f, 0.84f, 0.78f);   // the card's bottom edge
    [SerializeField] private Color overlay = new Color(0f, 0f, 0f, 0.9f); // high, because UI blends in linear light here
    [SerializeField] private Color track = new Color(0.89f, 0.84f, 0.92f);        // empty part of a bar
    [SerializeField] private Color shadow = new Color(0.17f, 0.10f, 0.28f, 0.28f);

    [Header("Text")]
    [SerializeField] private Color ink = new Color(0.24f, 0.17f, 0.35f);          // main text
    [SerializeField] private Color inkSoft = new Color(0.50f, 0.42f, 0.60f);      // labels, hints
    [SerializeField] private Color inkOnColor = Color.white;                      // text on buttons

    [Header("Accents")]
    [SerializeField] private Color primary = new Color(0.93f, 0.45f, 0.62f);      // pink
    [SerializeField] private Color primaryShade = new Color(0.78f, 0.30f, 0.48f);
    [SerializeField] private Color secondary = new Color(0.40f, 0.75f, 0.62f);    // mint
    [SerializeField] private Color secondaryShade = new Color(0.26f, 0.57f, 0.46f);
    [SerializeField] private Color gold = new Color(0.98f, 0.77f, 0.25f);
    [SerializeField] private Color goldShade = new Color(0.84f, 0.57f, 0.12f);
    [SerializeField] private Color purple = new Color(0.55f, 0.45f, 0.82f);
    [SerializeField] private Color purpleShade = new Color(0.40f, 0.31f, 0.66f);
    [SerializeField] private Color warning = new Color(1f, 0.70f, 0.20f);
    [SerializeField] private Color danger = new Color(0.92f, 0.36f, 0.38f);
    [SerializeField] private Color locked = new Color(0.72f, 0.70f, 0.77f);

    [Header("Shapes (reference pixels at 1080 × 1920)")]
    [SerializeField, Min(0f)] private float cornerRadius = 34f;
    [SerializeField, Min(0f)] private float shadeDepth = 10f;     // how thick the "lip" under a card/button is
    [SerializeField] private Vector2 shadowOffset = new Vector2(0f, -12f);
    [SerializeField, Min(1f)] private float buttonHeight = 120f;
    [Tooltip("Size of every main menu button (Play, Shop, Settings, Quit): one size for all.")]
    [SerializeField] private Vector2 menuButtonSize = new Vector2(340f, 100f); // about the painted buttons' own shape (3.4 : 1), so none looks squashed
    [Tooltip("Space between the stacked main menu buttons.")]
    [SerializeField, Min(0f)] private float menuButtonGap = 30f;
    [Tooltip("Space kept free inside each end of a plank button, so the icon and words stay off the rounded ends.")]
    [SerializeField, Min(0f)] private float plankInset = 34f;
    [Tooltip("Plank colours of the main menu buttons (the plank picture is white, so this is its colour).")]
    [SerializeField] private Color playPlank = new Color(0.93f, 0.44f, 0.45f);
    [SerializeField] private Color shopPlank = new Color(0.97f, 0.73f, 0.26f);
    [SerializeField] private Color settingsPlank = new Color(0.98f, 0.81f, 0.61f);
    [SerializeField] private Color quitPlank = new Color(0.98f, 0.81f, 0.61f);
    [Tooltip("The round X that closes a pop-up.")]
    [SerializeField, Min(1f)] private float closeButtonSize = 96f;
    [Tooltip("Where the X's centre sits, measured from the card's top-right corner.")]
    [SerializeField] private Vector2 closeButtonInset = new Vector2(-34f, -34f);

    [Header("Text sizes")]
    [SerializeField, Min(1f)] private float titleSize = 66f;
    [SerializeField, Min(1f)] private float headingSize = 46f;
    [SerializeField, Min(1f)] private float bodySize = 36f;
    [SerializeField, Min(1f)] private float smallSize = 28f;
    [SerializeField, Min(1f)] private float buttonTextSize = 44f;

    [Header("Motion (seconds, unscaled time so it works while paused)")]
    [SerializeField, Min(0.01f)] private float panelTime = 0.28f;
    [SerializeField, Min(0.01f)] private float pressTime = 0.07f;
    [SerializeField, Range(0.5f, 1f)] private float pressScale = 0.93f;

    public TMP_FontAsset Font => font != null ? font : TMP_Settings.defaultFontAsset;
    public Color Panel => panel;
    public Color PanelShade => panelShade;
    public Color Overlay => overlay;
    public Color Track => track;
    public Color Shadow => shadow;
    public Color Ink => ink;
    public Color InkSoft => inkSoft;
    public Color InkOnColor => inkOnColor;
    public Color Primary => primary;
    public Color PrimaryShade => primaryShade;
    public Color Secondary => secondary;
    public Color SecondaryShade => secondaryShade;
    public Color Gold => gold;
    public Color GoldShade => goldShade;
    public Color Purple => purple;
    public Color PurpleShade => purpleShade;
    public Color Warning => warning;
    public Color Danger => danger;
    public Color Locked => locked;
    public float CornerRadius => cornerRadius;
    public float ShadeDepth => shadeDepth;
    public Vector2 ShadowOffset => shadowOffset;
    public float ButtonHeight => buttonHeight;
    public Vector2 MenuButtonSize => menuButtonSize;
    public float MenuButtonGap => menuButtonGap;
    public float PlankInset => plankInset;
    public Color PlayPlank => playPlank;
    public Color ShopPlank => shopPlank;
    public Color SettingsPlank => settingsPlank;
    public Color QuitPlank => quitPlank;
    public float CloseButtonSize => closeButtonSize;
    public Vector2 CloseButtonInset => closeButtonInset;
    public float TitleSize => titleSize;
    public float HeadingSize => headingSize;
    public float BodySize => bodySize;
    public float SmallSize => smallSize;
    public float ButtonTextSize => buttonTextSize;
    public float PanelTime => panelTime;
    public float PressTime => pressTime;
    public float PressScale => pressScale;

    [Header("UI sheet (filled by Pixie Pantry > Slice UI Sheet)")]
    [Tooltip("The sprites cut from Art/UI/pixie_ui_sheet.png. Empty = the code-drawn look is used.")]
    [SerializeField] private Sprite[] sheetSprites;
    private System.Collections.Generic.Dictionary<string, Sprite> sheetLookup;

    /// <summary>
    /// A sprite from the UI sheet by its slice name (e.g. "btn_play"), or null if the sheet
    /// hasn't been sliced. Screens fall back to their code-drawn look when this is null.
    /// </summary>
    public Sprite Sheet(string spriteName)
    {
        if (sheetLookup == null)
        {
            // Built once, then every lookup is a dictionary read.
            sheetLookup = new System.Collections.Generic.Dictionary<string, Sprite>();
            if (sheetSprites != null)
                foreach (Sprite s in sheetSprites)
                    if (s != null) sheetLookup[s.name] = s;
        }
        return sheetLookup.TryGetValue(spriteName, out Sprite sprite) ? sprite : null;
    }

    private static UITheme fallback;

    /// <summary>
    /// The theme in use: the one in GameConfig, or a default one if none is assigned,
    /// so a screen always has a look even before the builder has run.
    /// </summary>
    public static UITheme Active
    {
        get
        {
            GameConfig config = GameManager.Instance.Config;
            if (config != null && config.Theme != null) return config.Theme;
            if (fallback == null) fallback = CreateInstance<UITheme>();
            return fallback;
        }
    }

    public void SetFont(TMP_FontAsset fontAsset) => font = fontAsset; // used by the builder
}
