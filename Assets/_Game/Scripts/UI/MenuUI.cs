using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Every screen of the menu scene, built in code with the UI kit:
///   Splash → Main Menu → Level Select → (game)      Main Menu → Shop / Settings
/// Each screen is a UIPanel; Show(screen) hides the current one and pops in the next.
/// It reads and changes progress only through the GameManager (coins, stars, upgrades,
/// unlocked levels, settings), which saves every change at once.
/// Each screen's background fills the whole screen; its content sits in a SafeArea, so
/// notches, punch holes and the gesture bar never cover a button.
/// </summary>
public partial class MenuUI : MonoBehaviour
{
    [Header("Backgrounds")]
    [Tooltip("Garden: splash, main menu and level select.")]
    [SerializeField] private Sprite menuBackground;
    [Tooltip("Fairy workshop: the shop.")]
    [SerializeField] private Sprite shopBackground;
    [Tooltip("Pink pantry room: settings.")]
    [SerializeField] private Sprite settingsBackground;
    [Tooltip("How much each background is softened with a cream veil (0 = none).")]
    [SerializeField, Range(0f, 1f)] private float menuVeil = 0.08f;
    [SerializeField, Range(0f, 1f)] private float listVeil = 0.35f;
    [SerializeField, Min(0f)] private float splashTime = 1.8f;
    [SerializeField, Min(0f)] private float margin = 32f;
    [Tooltip("Main menu logo width (px). Keep it under 1080 minus both side-button columns (~180 px each).")]
    [SerializeField, Min(100f)] private float mainLogoWidth = 680f;
    [Tooltip("Main menu logo height position (px from the top, negative = down).")]
    [SerializeField] private float mainLogoY = -470f;
    private const float LogoAspect = 555f / 820f; // height / width of the painted logo
    [Tooltip("Height of the lowest main menu button (Quit) above the bottom edge.")]
    [SerializeField] private float menuButtonsBottom = 150f;
    [Tooltip("Height of the shop's category tabs.")]
    [SerializeField, Min(1f)] private float tabHeight = 96f;
    [Tooltip("Size of the picture on each shop card.")]
    [SerializeField, Min(1f)] private float shopPictureSize = 130f;
    [Tooltip("Width of the price column (level pips + buy button) on each shop card.")]
    [SerializeField, Min(1f)] private float shopPriceWidth = 230f;

    [Header("Settings screen")]
    [Tooltip("The settings card is at most this wide (narrower screens: as wide as fits).")]
    [SerializeField, Min(1f)] private float settingsCardWidth = 920f;
    [SerializeField, Min(1f)] private float settingsRowHeight = 96f;

    [Header("Daily challenge pop-up")]
    [SerializeField] private Vector2 dailyPopupSize = new Vector2(820f, 640f);
    [SerializeField] private Vector2 dailyOpenButtonSize = new Vector2(220f, 88f);

    [Header("Level select")]
    [Tooltip("Levels are shown in worlds of this many, each under its own heading.")]
    [SerializeField, Min(1)] private int levelsPerWorld = 5;
    [SerializeField] private string[] worldNames =
        { "Dewdrop Meadow", "Honeybee Orchard", "Moonlit Mill", "Frosty Cellar", "Queen's Palace" };

    private UITheme theme;
    private GameManager game;
    private readonly Dictionary<MenuScreen, UIPanel> screens = new Dictionary<MenuScreen, UIPanel>();
    private MenuScreen current = MenuScreen.Splash;
    private UIPanel dailyPopup;
    private Coroutine waitingToShowDaily;
    private TextMeshProUGUI dailyText;
    private TextMeshProUGUI dailyMessage;
    private Button dailyButton;

    // live parts that change after building
    private readonly List<TextMeshProUGUI> coinLabels = new List<TextMeshProUGUI>();
    private TextMeshProUGUI starsLabel;
    private RectTransform levelList, shopList, shopTabs;
    private string shopCategory = AllCategory;
    private const string AllCategory = "All";
    private static readonly string[] ShopCategories = { AllCategory, "Kitchen", "Magic", "Coins", LooksCategory };
    private Slider musicSlider, sfxSlider;
    private Button musicMute, sfxMute;
    private UISwitch vibrationSwitch, tipsSwitch;
    private readonly List<Button> qualityButtons = new List<Button>();
    private readonly List<Button> fpsButtons = new List<Button>();
    private GameObject qualityRow;
    private ScrollRect settingsScroll;
    private UIPanel confirmReset;
    // Worlds are defined in the LevelDatabase; the Inspector value is only a fallback.
    private int LevelsPerWorld => game.Config.Levels != null ? game.Config.Levels.LevelsPerWorld : levelsPerWorld;

    private void Awake()
    {
        theme = UITheme.Active;
        game = GameManager.Instance;
        game.SetState(GameState.Menu);
        UIFactory.ConfigureCanvas(GetComponentInParent<Canvas>(), UIFactory.HudOrder);

        // A plain lilac base, in case a background picture is missing.
        Image baseColor = UIFactory.Image("Base", transform, null, Color.Lerp(theme.Purple, Color.white, 0.72f), false);
        UIFactory.Stretch(baseColor.rectTransform);
        screens[MenuScreen.Splash] = BuildSplash();
        screens[MenuScreen.Main] = BuildMain();
        screens[MenuScreen.LevelSelect] = BuildLevelSelect();
        screens[MenuScreen.Shop] = BuildShop();
        screens[MenuScreen.Settings] = BuildSettings();
        screens[MenuScreen.Credits] = BuildCredits();
        BuildExtras(); // Sticker Book, Recipe Book, Pixie Garden (MenuExtras.cs)
        foreach (UIPanel p in screens.Values) p.HideInstant();
        dailyPopup = BuildDailyPopup(); // after the screens, so it is drawn on top of them
        BuildExtraPopups();             // gift basket and Fortune Wheel
    }

    private void OnEnable()
    {
        GameManager.Instance.CoinsChanged += OnCoinsChanged;
        GameManager.Instance.SettingsChanged += RefreshSettings;
        GameManager.Instance.VolumesChanged += RefreshSettings;
        if (GameManager.Instance.Daily != null) GameManager.Instance.Daily.Changed += OnDailyChanged;
        if (GameManager.Instance.Extras != null) GameManager.Instance.Extras.Changed += OnExtrasChanged;
    }

    private void OnDisable()
    {
        if (!GameManager.Exists) return;
        GameManager.Instance.CoinsChanged -= OnCoinsChanged;
        GameManager.Instance.SettingsChanged -= RefreshSettings;
        GameManager.Instance.VolumesChanged -= RefreshSettings;
        if (GameManager.Instance.Daily != null) GameManager.Instance.Daily.Changed -= OnDailyChanged;
        if (GameManager.Instance.Extras != null) GameManager.Instance.Extras.Changed -= OnExtrasChanged;
    }

    private void Start()
    {
        // Online: ask for today's challenge. The card shows "loading" until the answer comes.
        if (game.Daily != null) game.Daily.Fetch();
        MenuScreen first = game.RequestedScreen;
        Show(first);
        if (first == MenuScreen.Splash) StartCoroutine(SplashThenMain());
    }

    private void Update()
    {
        // Escape on PC / the Back button on Android goes one screen back.
        if (!BackPressed()) return;
        if (dailyPopup != null && dailyPopup.IsVisible) dailyPopup.Hide(); // a pop-up closes first
        else if (AnyExtraPopupOpen) HideExtraPopups();
        else if (current != MenuScreen.Main && current != MenuScreen.Splash) Show(MenuScreen.Main);
    }

    private static bool BackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private IEnumerator SplashThenMain()
    {
        yield return new WaitForSecondsRealtime(splashTime);
        if (current == MenuScreen.Splash) Show(MenuScreen.Main);
    }

    /// <summary>Hides the current screen and pops in another, refreshing its numbers first.</summary>
    public void Show(MenuScreen screen)
    {
        if (screens.TryGetValue(current, out UIPanel old) && old.IsVisible && current != screen) old.Hide();
        current = screen;
        if (screen == MenuScreen.LevelSelect) FillLevels();
        if (screen == MenuScreen.Shop) FillShop();
        FillExtraScreen(screen);
        if (screen == MenuScreen.Settings)
        {
            RefreshSettings();
            StartCoroutine(ScrollToTop(settingsScroll)); // a tall settings list opens at its top
        }
        RefreshCounters();
        if (screen != MenuScreen.Main && dailyPopup != null && dailyPopup.IsVisible) dailyPopup.Hide();
        if (screen != MenuScreen.Main) HideExtraPopups();
        screens[screen].Show();
        if (screen == MenuScreen.Main)
        {
            RefreshSideDots();
            MaybeShowDaily();
        }
    }

    // =====================================================================
    // Shared pieces
    // =====================================================================

    /// <summary>
    /// A full-screen panel with its own background picture. The picture covers the whole
    /// screen without stretching (AspectRatioFitter, "envelope"), a cream veil softens it,
    /// and gradients at the top and bottom keep the text there readable. Screens fade in and
    /// out, so their backgrounds cross-fade too.
    /// </summary>
    private UIPanel Screen(string name, Sprite background, float veil, out RectTransform root)
    {
        RectTransform screen = UIFactory.Rect(name, transform);
        UIFactory.Stretch(screen);
        screen.gameObject.AddComponent<CanvasGroup>();

        if (background != null)
        {
            RectTransform frame = UIFactory.Rect("Background", screen);
            UIFactory.Stretch(frame);
            frame.gameObject.AddComponent<RectMask2D>(); // the covering picture may overflow the screen
            Image picture = UIFactory.Image("Picture", frame, background, Color.white, false);
            picture.preserveAspect = false;
            AspectRatioFitter fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // cover, never squash
            fit.aspectRatio = background.rect.width / background.rect.height;

            Image soften = UIFactory.Image("Veil", frame, null, new Color(theme.Panel.r, theme.Panel.g, theme.Panel.b, veil), false);
            UIFactory.Stretch(soften.rectTransform);
            Fade(frame, "Top Fade", true, 520f, 0.75f);
            Fade(frame, "Bottom Fade", false, 420f, 0.6f);
        }

        // The background reaches every edge; buttons and text go in the safe area.
        root = UIFactory.SafeAreaRoot(screen);
        UIPanel panel = screen.gameObject.AddComponent<UIPanel>();
        panel.SetContent(root);
        return panel;
    }

    /// <summary>A soft cream gradient along the top or bottom edge.</summary>
    private void Fade(RectTransform parent, string name, bool top, float height, float strength)
    {
        Image fade = UIFactory.Image(name, parent, UISprites.VerticalFade,
            new Color(theme.Panel.r, theme.Panel.g, theme.Panel.b, strength), false);
        fade.preserveAspect = false;
        RectTransform rt = fade.rectTransform;
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = Vector2.zero;
        if (top) rt.localScale = new Vector3(1f, -1f, 1f); // flip: solid at the top edge
    }

    /// <summary>Back button + screen title + coins pill across the top.</summary>
    private void Header(RectTransform screen, string title)
    {
        Sprite home = theme.Sheet("icon_home");
        Button back = home != null ? UIFactory.SpriteButton("Back", screen, home)
            : UIFactory.Button("Back", screen, "", ButtonStyle.Light, UISprites.Home, 40f);
        UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -margin), new Vector2(104f, 104f));
        back.onClick.AddListener(() => Show(MenuScreen.Main));

        TextMeshProUGUI t = UIFactory.Text("Title", screen, title, theme.TitleSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -margin - 10f), new Vector2(560f, 90f));
        UIFactory.Outline(t, Color.white, 0.22f); // readable over any picture

        CoinPill(screen, new Vector2(-margin, -margin - 8f));
    }

    private void CoinPill(RectTransform parent, Vector2 topRight)
    {
        (RectTransform pill, RectTransform face) = UIFactory.Card("Coins", parent, theme.Panel, theme.PanelShade, false);
        foreach (Image img in pill.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>();
        UIFactory.Place(pill, new Vector2(1f, 1f), new Vector2(1f, 1f), topRight, new Vector2(220f, 88f));
        TextMeshProUGUI coins = UIFactory.CoinLabel("Coins", face, theme.BodySize, theme.Ink);
        RectTransform label = (RectTransform)coins.transform.parent;
        UIFactory.Stretch(label);
        label.offsetMin = new Vector2(22f, 0f);
        coinLabels.Add(coins);
    }

    private void RefreshCounters()
    {
        foreach (TextMeshProUGUI c in coinLabels) c.text = game.Coins.ToString();
        if (starsLabel != null) starsLabel.text = $"{game.TotalStars()}/{game.LevelCount * 3}";
    }

    private void OnCoinsChanged(int total)
    {
        foreach (TextMeshProUGUI c in coinLabels)
        {
            c.text = total.ToString();
            if (isActiveAndEnabled) StartCoroutine(UITween.Punch(c.transform.parent, 0.15f, 0.2f));
        }
    }

    // =====================================================================
    // Splash
    // =====================================================================

    private UIPanel BuildSplash()
    {
        UIPanel panel = Screen("Splash", menuBackground, menuVeil, out RectTransform root);
        GameTitle(root, -330f);
        TextMeshProUGUI tap = UIFactory.Text("Tap", root, "Tap to start", theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(tap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(800f, 80f));
        UIFactory.Outline(tap, Color.white, 0.25f);
        StartCoroutine(Breathe(tap.transform));
        // Tapping anywhere skips the splash.
        Button skip = root.gameObject.AddComponent<Button>();
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        skip.targetGraphic = hit;
        skip.onClick.AddListener(() => { if (current == MenuScreen.Splash) Show(MenuScreen.Main); });
        return panel;
    }

    /// <summary>Gently grows and shrinks forever (unscaled time), e.g. "Tap to start".</summary>
    private static IEnumerator Breathe(Transform t)
    {
        while (t != null)
        {
            t.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 3f));
            yield return null;
        }
    }

    /// <summary>
    /// The game's name as a logo: big pink letters with a thick white outline and a soft
    /// shadow, a sparkle on each side, and a small ribbon underneath.
    /// </summary>
    private void GameTitle(RectTransform parent, float y, float logoWidth = 820f)
    {
        // The painted logo from the UI sheet, if it has been sliced.
        Sprite logo = theme.Sheet("logo");
        if (logo != null)
        {
            Image img = UIFactory.Image("Logo", parent, logo, Color.white, false);
            UIFactory.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y - 30f), new Vector2(logoWidth, logoWidth * LogoAspect));
            StartCoroutine(Breathe(img.transform));
            return;
        }

        TextMeshProUGUI title = UIFactory.Text("Game Title", parent, "Pixie\nPantry", theme.TitleSize * 2.1f, theme.Primary, TextAlignmentOptions.Center, true);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1000f, 330f));
        title.lineSpacing = -18f;
        UIFactory.Outline(title, Color.white, 0.28f);

        foreach (float side in new[] { -1f, 1f })
        {
            Image sparkle = UIFactory.Icon("Sparkle", parent, UISprites.Sparkle, theme.Gold, side < 0 ? 90f : 64f);
            UIFactory.Place(sparkle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(side * 380f, y + (side < 0 ? 90f : -40f)), sparkle.rectTransform.sizeDelta);
            StartCoroutine(Breathe(sparkle.transform));
        }

        // Ribbon tag: "a fairy sorting puzzle"
        (RectTransform ribbon, RectTransform face) = UIFactory.Card("Ribbon", parent, theme.Purple, theme.PurpleShade);
        foreach (Image img in ribbon.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>();
        UIFactory.Place(ribbon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y - 210f), new Vector2(520f, 76f));
        TextMeshProUGUI tag = UIFactory.Text("Tag", face, "a fairy sorting puzzle", theme.SmallSize + 2f, theme.InkOnColor, TextAlignmentOptions.Center, true);
        UIFactory.Stretch(tag.rectTransform);
    }

    // =====================================================================
    // Main menu
    // =====================================================================

    private UIPanel BuildMain()
    {
        UIPanel panel = Screen("Main Menu", menuBackground, menuVeil, out RectTransform root);

        // Stars pill (top-left) and coins pill (top-right)
        (RectTransform starPill, RectTransform starFace) = UIFactory.Card("Stars", root, theme.Panel, theme.PanelShade, false);
        foreach (Image img in starPill.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>();
        UIFactory.Place(starPill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -margin - 8f), new Vector2(220f, 88f));
        Sprite paintedStar = theme.Sheet("icon_star");
        Image star = UIFactory.Icon("Star", starFace, paintedStar != null ? paintedStar : UISprites.Star, paintedStar != null ? Color.white : theme.Gold, 52f);
        UIFactory.Place(star.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), star.rectTransform.sizeDelta);
        starsLabel = UIFactory.Text("Stars", starFace, "", theme.BodySize, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        UIFactory.Stretch(starsLabel.rectTransform);
        starsLabel.rectTransform.offsetMin = new Vector2(84f, 0f);
        CoinPill(root, new Vector2(-margin, -margin - 8f));

        // Narrower than on the splash so it fits between the two columns of side buttons
        // (gift, wheel, stickers / recipes, garden) instead of sliding under them.
        GameTitle(root, mainLogoY, mainLogoWidth);

        // "Daily" pill under the coins: opens the daily challenge pop-up again after it was closed.
        Button daily = UIFactory.Button("Daily", root, "Daily", ButtonStyle.Secondary, UISprites.Sparkle, theme.SmallSize + 2f);
        UIFactory.Place((RectTransform)daily.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-margin, -margin - 8f - 88f - 24f), dailyOpenButtonSize);
        daily.onClick.AddListener(OpenDaily);
        BuildSideButtons(root); // gift, wheel, stickers, recipes, garden (MenuExtras.cs)

        // The four main buttons: one size for all (theme.MenuButtonSize), stacked from the
        // bottom with the same gap.
        float step = theme.MenuButtonSize.y + theme.MenuButtonGap;
        float y = menuButtonsBottom;
        // A web page cannot close itself (Application.Quit does nothing in a browser), so the
        // WebGL build has no Quit button and the other three move down one place.
        if (GameManager.CanQuit)
        {
            MainButton(root, "Quit", theme.QuitPlank, ButtonStyle.Light, UISprites.Close, y, game.QuitGame);
            y += step;
        }
        MainButton(root, "Settings", theme.SettingsPlank, ButtonStyle.Light, UISprites.Gear, y, () => Show(MenuScreen.Settings));
        MainButton(root, "Shop", theme.ShopPlank, ButtonStyle.Gold, UISprites.Bag, y += step, () => Show(MenuScreen.Shop));
        MainButton(root, "Play", theme.PlayPlank, ButtonStyle.Primary, UISprites.Play, y += step, () => Show(MenuScreen.LevelSelect));

        TextMeshProUGUI credit = UIFactory.Text("Credit", root, "Made by Aliya Shahid", theme.SmallSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(800f, 50f));
        UIFactory.Outline(credit, Color.white, 0.2f);
        return panel;
    }

    // ---------- daily challenge (online feature) ----------

    /// <summary>
    /// The daily challenge pop-up: centred on the screen, over the shared blurred, dimmed
    /// backdrop, with the X in the top-right corner like every other pop-up.
    /// </summary>
    private UIPanel BuildDailyPopup()
    {
        UIPanel overlay = UIFactory.Overlay("Daily Challenge", transform);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Card", overlay.transform);
        UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, dailyPopupSize);
        overlay.SetContent(card);

        Image sparkle = UIFactory.Icon("Sparkle", face, UISprites.Sparkle, theme.Gold, 110f);
        UIFactory.Place(sparkle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), sparkle.rectTransform.sizeDelta);

        TextMeshProUGUI title = UIFactory.Text("Title", face, "Daily Challenge", theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(700f, 64f));

        dailyMessage = UIFactory.Text("Message", face, "", theme.SmallSize, theme.InkSoft, TextAlignmentOptions.Center, false);
        UIFactory.Place(dailyMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(700f, 44f));

        dailyText = UIFactory.Text("Text", face, "", theme.BodySize, theme.Ink, TextAlignmentOptions.Center, false);
        UIFactory.Place(dailyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -286f), new Vector2(720f, 150f));

        dailyButton = UIFactory.Button("Daily Button", face, "Play", ButtonStyle.Secondary, UISprites.Play);
        UIFactory.Place((RectTransform)dailyButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 50f), new Vector2(420f, theme.ButtonHeight));
        dailyButton.onClick.AddListener(OnDailyButton);

        UIFactory.CloseButton(card, overlay.Hide);
        overlay.HideInstant();
        return overlay;
    }

    /// <summary>The "Daily" button: always opens the pop-up, whatever its state.</summary>
    private void OpenDaily()
    {
        if (game.Daily != null) game.Daily.PopupSeen = true;
        RefreshDaily();
        dailyPopup.Show();
    }

    /// <summary>
    /// Opens the pop-up by itself once per session, when the main menu is on screen and
    /// there is something to say (today's challenge, or "you are offline").
    /// </summary>
    private void MaybeShowDaily()
    {
        DailyChallenge daily = game.Daily;
        if (daily == null || daily.PopupSeen || current != MenuScreen.Main || dailyPopup.IsVisible) return;
        bool worthShowing = daily.Status == DailyStatus.Offline ||
                            (daily.Status == DailyStatus.Ready && !game.DailyDoneToday);
        if (worthShowing && waitingToShowDaily == null) waitingToShowDaily = StartCoroutine(ShowDailyAfterFade());
    }

    /// <summary>
    /// Waits for the main menu to finish fading in before opening the pop-up. The blur takes
    /// its picture on the pop-up's first frame; too early, and the menu would be missing from it.
    /// </summary>
    private IEnumerator ShowDailyAfterFade()
    {
        yield return new WaitForSecondsRealtime(theme.PanelTime * 1.5f);
        waitingToShowDaily = null;
        if (current == MenuScreen.Main && !game.Daily.PopupSeen && !dailyPopup.IsVisible) OpenDaily();
    }

    private void OnDailyChanged()
    {
        RefreshDaily();
        MaybeShowDaily(); // the answer may arrive after the menu opened
    }

    /// <summary>Redraws the pop-up for the challenge's current status.</summary>
    private void RefreshDaily()
    {
        if (dailyText == null) return;
        DailyChallenge daily = game.Daily;
        dailyMessage.text = daily != null && daily.Status == DailyStatus.Ready ? daily.Message : "";

        if (daily == null || daily.Status == DailyStatus.NotStarted || daily.Status == DailyStatus.Loading)
        {
            dailyText.text = "Asking the Pixie Post...";
            UIFactory.SetLabel(dailyButton, "...");
            UIFactory.SetInteractable(dailyButton, false);
        }
        else if (daily.Status == DailyStatus.Offline)
        {
            // Friendly offline message: nothing else in the game needs the internet.
            dailyText.text = "Can't reach the Pixie Post.\n<size=80%>Check your internet. Everything else works offline!</size>";
            UIFactory.SetLabel(dailyButton, "Retry");
            UIFactory.SetInteractable(dailyButton, true);
        }
        else if (game.DailyDoneToday)
        {
            dailyText.text = "Done for today!\n<size=80%>Come back tomorrow for a new one.</size>";
            UIFactory.SetLabel(dailyButton, "Done");
            UIFactory.SetInteractable(dailyButton, false);
        }
        else
        {
            int index = game.DailyLevel;
            PuzzleLevel level = game.GetLevel(index);
            string name = level != null ? level.LevelName : "";
            dailyText.text = $"Level {index + 1}: <b>{name}</b>\n" +
                             $"<size=80%>Win with {daily.MinStars}+ stars for <b>+{daily.BonusCoins} coins</b></size>";
            UIFactory.SetLabel(dailyButton, "Play");
            UIFactory.SetInteractable(dailyButton, true);
        }
    }

    private void OnDailyButton()
    {
        DailyChallenge daily = game.Daily;
        if (daily == null) return;
        if (daily.Status == DailyStatus.Offline) daily.Fetch(); // Retry
        else if (daily.Status == DailyStatus.Ready && !game.DailyDoneToday) game.PlayLevel(game.DailyLevel);
    }

    private void MainButton(RectTransform parent, string label, Color plankColor, ButtonStyle style, Sprite icon, float y, UnityEngine.Events.UnityAction onClick)
    {
        // Every main button is the same painted plank in the same box, with the icon and
        // words in the game font, so they line up exactly. Without the plank picture, the
        // code-drawn kit button is used instead.
        Sprite plank = theme.Sheet("btn_plank");
        Color ink = style == ButtonStyle.Primary ? theme.InkOnColor : theme.Ink;
        Button b = plank != null
            ? UIFactory.PlankButton(label, parent, plank, plankColor, label, icon, ink, theme.BodySize + 4f)
            : UIFactory.Button(label, parent, label, style, icon, theme.BodySize);
        UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, y), theme.MenuButtonSize);
        b.onClick.AddListener(onClick);
    }

    // =====================================================================
    // Level select
    // =====================================================================

    private UIPanel BuildLevelSelect()
    {
        UIPanel panel = Screen("Level Select", menuBackground, listVeil, out RectTransform root);
        Header(root, "Levels");
        levelList = ScrollList(root, "Level List");
        return panel;
    }

    /// <summary>A vertical scrolling list under the header (cards are added to the returned content).</summary>
    private RectTransform ScrollList(RectTransform screen, string name, float topInset = 170f)
    {
        RectTransform viewport = UIFactory.Rect(name, screen);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(margin, margin);
        viewport.offsetMax = new Vector2(-margin, -topInset);
        viewport.gameObject.AddComponent<RectMask2D>(); // hides cards scrolled outside the list
        Image hit = viewport.gameObject.AddComponent<Image>();
        hit.color = Color.clear; // lets a drag anywhere in the list scroll it

        RectTransform content = UIFactory.Rect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        // Exactly as wide as the list (a new RectTransform starts 100 px wide, which made
        // every card stick out past the screen edges).
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 28f;
        layout.padding = new RectOffset(24, 24, 16, 40); // room for the cards' shadows
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;
        return content;
    }

    private static void ClearList(RectTransform list)
    {
        for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
    }

    private void FillLevels()
    {
        ClearList(levelList);
        ModeCards(); // Rush Hour and this week's event, above the worlds
        RectTransform newest = null;
        for (int i = 0; i < game.LevelCount; i++)
        {
            if (i % LevelsPerWorld == 0) WorldHeader(i / LevelsPerWorld, i);
            RectTransform card = LevelCard(i);
            if (game.IsUnlocked(i)) newest = card; // the last unlocked level = where the player is
        }
        if (newest != null) StartCoroutine(ScrollTo(newest));
    }

    /// <summary>"World 2 · Honeybee Orchard" with that world's stars, above its five levels.</summary>
    private void WorldHeader(int world, int firstLevel)
    {
        // The name comes from the world's environment asset; the list here is only a fallback.
        string title = game.Config.Levels.WorldName(world);
        if (string.IsNullOrEmpty(title) && world < worldNames.Length) title = worldNames[world];
        int stars = 0, last = Mathf.Min(firstLevel + LevelsPerWorld, game.LevelCount);
        for (int i = firstLevel; i < last; i++) stars += game.BestStars(i);

        RectTransform row = UIFactory.Rect($"World {world + 1}", levelList);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
        TextMeshProUGUI name = UIFactory.Text("Name", row, $"World {world + 1} · {title}", theme.HeadingSize, theme.Ink, TextAlignmentOptions.BottomLeft, true);
        UIFactory.Stretch(name.rectTransform);
        name.rectTransform.offsetMin = new Vector2(10f, 8f);
        UIFactory.Outline(name, Color.white, 0.22f);
        TextMeshProUGUI count = UIFactory.Text("Stars", row, $"{stars}/{(last - firstLevel) * 3}", theme.BodySize, theme.Ink, TextAlignmentOptions.BottomRight, true);
        UIFactory.Stretch(count.rectTransform);
        count.rectTransform.offsetMin = new Vector2(0f, 10f);
        count.rectTransform.offsetMax = new Vector2(-70f, 0f);
        UIFactory.Outline(count, Color.white, 0.22f);
        Image star = UIFactory.Icon("Star", row, UIFactory.SheetOr("icon_star", UISprites.Star), Color.white, 52f);
        UIFactory.Place(star.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 6f), star.rectTransform.sizeDelta);
    }

    /// <summary>
    /// With 25 levels the list is long, so it opens scrolled to the newest unlocked level.
    /// Waits one frame: the layout group positions the cards only after they are created.
    /// </summary>
    private IEnumerator ScrollTo(RectTransform card)
    {
        yield return null;
        if (card == null) yield break;
        Canvas.ForceUpdateCanvases();
        ScrollRect scroll = levelList.GetComponentInParent<ScrollRect>();
        float overflow = levelList.rect.height - scroll.viewport.rect.height;
        if (overflow <= 0f) yield break;
        // distance of the card from the top of the list, keeping one card's room above it
        float fromTop = -card.localPosition.y - card.rect.height * 1.5f;
        scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(fromTop / overflow);
    }

    private RectTransform LevelCard(int index)
    {
        PuzzleLevel lvl = game.GetLevel(index);
        bool unlocked = game.IsUnlocked(index);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard($"Level {index + 1}", levelList);
        card.gameObject.AddComponent<LayoutElement>().preferredHeight = 210f;
        CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = unlocked ? 1f : 0.6f; // locked levels look faded

        // Number badge in the level's colour
        Color badge = lvl.BadgeColor.a > 0f ? lvl.BadgeColor : theme.Ink;
        Image circle = UIFactory.Icon("Number", face, UISprites.Circle, unlocked ? badge : theme.Locked, 130f);
        UIFactory.Place(circle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), circle.rectTransform.sizeDelta);
        TextMeshProUGUI number = UIFactory.Text("Digit", circle.rectTransform, (index + 1).ToString(), theme.TitleSize, theme.InkOnColor, TextAlignmentOptions.Center, true);
        UIFactory.Stretch(number.rectTransform);

        TextMeshProUGUI name = UIFactory.Text("Name", face, lvl.LevelName, theme.HeadingSize * 0.9f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        UIFactory.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190f, -30f), new Vector2(560f, 56f));
        name.textWrappingMode = TextWrappingModes.NoWrap;
        string info = $"{lvl.OpenBowls} bowls · {lvl.LoopSlots} loop slots" + (lvl.MaxLaps > 0 ? $" · wilts after {lvl.MaxLaps} laps" : "");
        if (!string.IsNullOrEmpty(lvl.BadgeLabel)) info = $"{lvl.BadgeLabel} level · " + info;
        TextMeshProUGUI detail = UIFactory.Text("Info", face, info, theme.SmallSize * 0.9f, theme.InkSoft, TextAlignmentOptions.TopLeft, false);
        UIFactory.Place(detail.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190f, -92f), new Vector2(580f, 40f));
        detail.textWrappingMode = TextWrappingModes.NoWrap;

        // Best stars
        int best = game.BestStars(index);
        for (int s = 0; s < 3; s++)
        {
            Image st = UIFactory.Icon($"Star {s + 1}", face, UISprites.Star, s < best ? theme.Gold : theme.Track, 44f);
            UIFactory.Place(st.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f + s * 52f, 26f), st.rectTransform.sizeDelta);
        }

        if (unlocked)
        {
            Button play = UIFactory.Button("Play", face, "", ButtonStyle.Primary, UISprites.Play, 44f);
            UIFactory.Place((RectTransform)play.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(130f, 130f));
            play.onClick.AddListener(() => game.PlayLevel(index));
        }
        else
        {
            Image lockIcon = UIFactory.Icon("Locked", face, UISprites.Lock, theme.InkSoft, 70f);
            UIFactory.Place(lockIcon.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-58f, 0f), lockIcon.rectTransform.sizeDelta);
        }
        return card;
    }

    // =====================================================================
    // Shop
    // =====================================================================

    private UIPanel BuildShop()
    {
        UIPanel panel = Screen("Shop", shopBackground, listVeil, out RectTransform root);
        Header(root, "Shop");
        // Category tabs under the title, then the cards of the chosen category.
        shopTabs = UIFactory.Rect("Category Tabs", root);
        shopTabs.anchorMin = new Vector2(0f, 1f);
        shopTabs.anchorMax = new Vector2(1f, 1f);
        shopTabs.pivot = new Vector2(0.5f, 1f);
        shopTabs.offsetMin = new Vector2(margin, -170f - tabHeight);
        shopTabs.offsetMax = new Vector2(-margin, -170f);
        HorizontalLayoutGroup row = shopTabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 14f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = true;
        shopList = ScrollList(root, "Upgrade List", 190f + tabHeight);
        return panel;
    }

    private void FillShop()
    {
        FillTabs();
        ClearList(shopList);
        foreach (UpgradeData u in game.Config.Upgrades.All)
            if (u != null && (shopCategory == AllCategory || CategoryOf(u.Id) == shopCategory)) UpgradeCard(u);
        if (shopCategory == AllCategory || shopCategory == LooksCategory) FillLooks(); // ribbon colours and gowns
    }

    /// <summary>One tab per category; the chosen one is pink, the others cream.</summary>
    private void FillTabs()
    {
        ClearList(shopTabs);
        foreach (string category in ShopCategories)
        {
            bool chosen = category == shopCategory;
            Button tab = UIFactory.Button(category, shopTabs, category, chosen ? ButtonStyle.Primary : ButtonStyle.Light, null, theme.BodySize);
            string c = category; // copy for the lambda (each tab must remember its own category)
            tab.onClick.AddListener(() => { shopCategory = c; FillShop(); });
        }
    }

    /// <summary>Which shop tab an upgrade belongs to.</summary>
    private static string CategoryOf(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.PixieHelper:
            case UpgradeId.QueensBlessing: return "Magic";
            case UpgradeId.GoldenSpoon: return "Coins";
            default: return "Kitchen"; // shelf, ribbon, bowl charms
        }
    }

    /// <summary>
    /// The painted picture from the UI sheet for an upgrade. "framed" pictures already have
    /// their own cream tile; the others sit in a coloured circle.
    /// </summary>
    private static (string sprite, bool framed) PictureFor(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.EnchantedShelf: return ("slot_honey", true);   // a jar on the shelf
            case UpgradeId.GoldenSpoon: return ("icon_coin", false);
            case UpgradeId.PixieHelper: return ("fairy_portrait", false);
            case UpgradeId.WovenRibbon: return ("slot_gift", true);       // a ribbon bow
            case UpgradeId.QueensBlessing: return ("slot_potion", true);  // a magic potion
            default: return ("icon_gem", false);                          // Bowl Charms
        }
    }

    private static Sprite IconFor(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.EnchantedShelf: return UISprites.Shelf;
            case UpgradeId.GoldenSpoon: return UISprites.Coin;
            case UpgradeId.PixieHelper: return UISprites.Sparkle;
            case UpgradeId.WovenRibbon: return UISprites.Loop;
            case UpgradeId.QueensBlessing: return UISprites.Hat;
            default: return UISprites.Star;
        }
    }

    /// <summary>
    /// One shop card, laid out by layout groups so nothing can overlap:
    ///   [picture] [name / description / effect ...........] [level pips / buy]
    /// The middle column takes the width that is left and its text wraps; the card grows
    /// taller to fit the text (the list's layout group reads the card's preferred height),
    /// so a long description never runs under the price or out of the card.
    /// </summary>
    private void UpgradeCard(UpgradeData u)
    {
        int level = game.UpgradeLevel(u.Id);
        bool maxed = u.IsMaxed(level);
        int cost = game.NextCost(u);

        RectTransform card = UIFactory.LayoutCard<HorizontalLayoutGroup>(u.DisplayName, shopList,
            new RectOffset(22, 22, 22, 22), 20f, out HorizontalLayoutGroup row);
        row.childAlignment = TextAnchor.UpperLeft;

        // 1. Picture (fixed size)
        RectTransform pictureSlot = UIFactory.Rect("Picture", card);
        UIFactory.Size(pictureSlot, shopPictureSize, shopPictureSize, 0f, shopPictureSize).minHeight = shopPictureSize;
        (string pictureName, bool framed) = PictureFor(u.Id);
        Sprite picture = theme.Sheet(pictureName);
        if (picture != null && framed)
        {
            // A painted item tile from the sheet, shown as it is.
            Image tile = UIFactory.Icon("Tile", pictureSlot, picture, Color.white, shopPictureSize);
            UIFactory.Stretch(tile.rectTransform);
        }
        else
        {
            Image circle = UIFactory.Icon("Icon Circle", pictureSlot, UISprites.Circle, Color.Lerp(u.Accent, Color.white, 0.55f), shopPictureSize);
            UIFactory.Stretch(circle.rectTransform);
            if (picture != null) circle.gameObject.AddComponent<Mask>(); // keeps the fairy's wings inside the circle
            bool coloured = picture != null || u.Id == UpgradeId.GoldenSpoon; // pictures have their own colours
            float iconSize = shopPictureSize * (picture != null ? 0.8f : 0.65f);
            Image icon = UIFactory.Icon("Icon", circle.rectTransform, picture != null ? picture : IconFor(u.Id), coloured ? Color.white : u.Accent, iconSize);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, icon.rectTransform.sizeDelta);
        }

        // 2. Text column (takes the rest of the width; its height follows the text)
        RectTransform texts = UIFactory.Rect("Text", card);
        UIFactory.Size(texts, 0f, -1f, 1f, 0f);
        VerticalLayoutGroup column = texts.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 6f;
        column.childAlignment = TextAnchor.UpperLeft;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;

        // Name: one line that shrinks to fit (auto size) and ends in "..." if still too long.
        TextMeshProUGUI name = UIFactory.Text("Name", texts, u.DisplayName, theme.HeadingSize * 0.85f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.enableAutoSizing = true;
        name.fontSizeMax = theme.HeadingSize * 0.85f;
        name.fontSizeMin = theme.HeadingSize * 0.55f;
        name.overflowMode = TextOverflowModes.Ellipsis;
        UIFactory.Size(name, -1f, theme.HeadingSize * 1.15f);

        // Description and effect: wrap onto as many lines as they need. Auto size is on with
        // a small range; the layout gives the text its full height, so it normally stays at
        // the largest size and only shrinks if a card is ever squeezed.
        TextMeshProUGUI desc = WrappedText("Description", texts, u.Description, theme.SmallSize * 0.85f, theme.InkSoft, false);

        string effect = level == 0 ? $"Next: {u.DescribeValue(1)}"
            : maxed ? $"Now: {u.DescribeValue(level)} · max level"
            : $"Now: {u.DescribeValue(level)}  →  {u.DescribeValue(level + 1)}";
        WrappedText("Effect", texts, effect, theme.SmallSize * 0.9f, theme.Ink, true);

        // 3. Price column (fixed width): level pips, "Level 2/5", buy button
        RectTransform side = UIFactory.Rect("Price", card);
        UIFactory.Size(side, shopPriceWidth, -1f, 0f, shopPriceWidth * 0.8f);
        VerticalLayoutGroup sideColumn = side.gameObject.AddComponent<VerticalLayoutGroup>();
        sideColumn.spacing = 10f;
        sideColumn.childAlignment = TextAnchor.UpperCenter;
        sideColumn.childControlWidth = true;
        sideColumn.childControlHeight = true;
        sideColumn.childForceExpandWidth = true;
        sideColumn.childForceExpandHeight = false;

        RectTransform pips = UIFactory.Rect("Level Pips", side);
        UIFactory.Size(pips, -1f, 18f);
        HorizontalLayoutGroup pipRow = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
        pipRow.spacing = 8f;
        pipRow.childAlignment = TextAnchor.MiddleCenter;
        pipRow.childControlWidth = true;
        pipRow.childControlHeight = true;
        pipRow.childForceExpandWidth = false;
        pipRow.childForceExpandHeight = false;
        for (int i = 0; i < u.MaxLevel; i++)
        {
            Image pip = UIFactory.Rounded($"Pip {i + 1}", pips, i < level ? u.Accent : theme.Track, UIFactory.PillRadius, false);
            UIFactory.Size(pip, 26f, 14f, 0f, 14f);
        }

        TextMeshProUGUI levelText = UIFactory.Text("Level", side, maxed ? "Max level" : $"Level {level}/{u.MaxLevel}",
            theme.SmallSize * 0.8f, theme.InkSoft, TextAlignmentOptions.Center, true);
        levelText.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(levelText, -1f, theme.SmallSize * 1.2f);

        Button buy = UIFactory.Button("Buy", side, maxed ? "Max" : cost.ToString(), maxed ? ButtonStyle.Light : ButtonStyle.Gold,
            maxed ? UISprites.Check : UISprites.Coin, theme.BodySize);
        UIFactory.Size(buy, -1f, 100f);
        if (!maxed && buy.transform.Find("Face/Icon") is Transform coinIcon) coinIcon.GetComponent<Image>().color = Color.white;
        UIFactory.SetInteractable(buy, !maxed);
        if (!maxed && game.Coins < cost) buy.GetComponent<CanvasGroup>().alpha = 0.6f; // can't afford yet
        buy.onClick.AddListener(() => Buy(u, card));
    }

    /// <summary>Text that wraps and makes its layout row as tall as it needs.</summary>
    private TextMeshProUGUI WrappedText(string name, Transform parent, string text, float size, Color color, bool bold)
    {
        TextMeshProUGUI t = UIFactory.Text(name, parent, text, size, color, TextAlignmentOptions.TopLeft, bold);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = size * 0.8f;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    private void Buy(UpgradeData u, RectTransform card)
    {
        if (game.TryBuy(u))
        {
            AudioManager.Instance.PlayBuy();
            FillShop(); // every card's price and "can afford" state may change
        }
        else
        {
            AudioManager.Instance.PlayError();
            StartCoroutine(UITween.Punch(card, -0.04f, 0.2f)); // a little "nope" squash
        }
    }

    // =====================================================================
    // Settings
    // =====================================================================

    private UIPanel BuildSettings()
    {
        UIPanel panel = Screen("Settings", settingsBackground, listVeil, out RectTransform root);
        Header(root, "Settings");

        // Everything sits in a scroll view under the header. When it all fits, the content is
        // centred in the free space; on a small phone it scrolls instead of running off screen.
        RectTransform content = CenteredScroll(root, "Settings Scroll", out settingsScroll);

        RectTransform card = UIFactory.LayoutCard<VerticalLayoutGroup>("Settings Card", content,
            new RectOffset(40, 40, 30, 34), 14f, out VerticalLayoutGroup column);
        column.childForceExpandWidth = true;
        UIFactory.Size(card, settingsCardWidth, -1f, 0f, 0f); // at most this wide, narrower if the screen is

        SectionTitle(card, "Sound");
        musicSlider = VolumeRow(card, "Music", UISprites.Music, v => game.SetVolumes(v, game.SfxVolume),
            () => game.SetMuted(!game.MusicMuted, game.SfxMuted), out musicMute);
        sfxSlider = VolumeRow(card, "Sound effects", UISprites.Sound, v => game.SetVolumes(game.MusicVolume, v),
            () => game.SetMuted(game.MusicMuted, !game.SfxMuted), out sfxMute);

        Divider(card);
        SectionTitle(card, "Play");
        vibrationSwitch = SwitchRow(card, "Vibration", UISprites.Sparkle, () => game.SetVibration(!game.Vibration));
        tipsSwitch = SwitchRow(card, "Show Pip's tips", UISprites.Hat, () => game.SetShowTips(!game.ShowTips));

        Divider(card);
        SectionTitle(card, "Graphics");
        qualityRow = ChoiceRow(card, "Quality", DeviceSettings.QualityNames, qualityButtons, i => game.SetGraphicsQuality(i));
        // A build without the Low/Medium/High levels (the Windows build) hides the row.
        qualityRow.SetActive(DeviceSettings.HasQualityLevels);
        ChoiceRow(card, "Frame rate", new[] { "30 FPS", "60 FPS" }, fpsButtons, i => game.SetTargetFps(i == 0 ? 30 : 60));

        // Reset progress and Credits under the card, side by side.
        RectTransform buttons = UIFactory.Rect("Buttons", content);
        UIFactory.Size(buttons, settingsCardWidth, theme.ButtonHeight - 4f, 0f, 0f);
        HorizontalLayoutGroup buttonRow = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        buttonRow.spacing = 24f;
        buttonRow.childControlWidth = true;
        buttonRow.childControlHeight = true;
        buttonRow.childForceExpandWidth = true;
        buttonRow.childForceExpandHeight = true;

        Button reset = UIFactory.Button("Reset", buttons, "Reset progress", ButtonStyle.Light, UISprites.Restart, theme.BodySize);
        UIFactory.Size(reset, 0f, -1f, 1f, 0f);
        reset.onClick.AddListener(() => confirmReset.Show()); // asks "Are you sure?" first
        // Credits have their own screen (free assets must be credited).
        Button creditsButton = UIFactory.Button("Credits", buttons, "Credits", ButtonStyle.Light, UISprites.Star, theme.BodySize);
        UIFactory.Size(creditsButton, 0f, -1f, 1f, 0f);
        creditsButton.onClick.AddListener(() => Show(MenuScreen.Credits));

        confirmReset = BuildConfirm();
        RefreshSettings();
        return panel;
    }

    /// <summary>
    /// A vertical scroll view filling the screen under the header. Its content is anchored
    /// to the middle (pivot 0.5), so short content sits centred; ScrollRect lets taller
    /// content scroll. The content's size comes from its layout group (Content Size Fitter).
    /// </summary>
    private RectTransform CenteredScroll(RectTransform screen, string name, out ScrollRect scroll, float topInset = 170f)
    {
        RectTransform viewport = UIFactory.Rect(name, screen);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(margin, margin);
        viewport.offsetMax = new Vector2(-margin, -topInset);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image hit = viewport.gameObject.AddComponent<Image>();
        hit.color = Color.clear; // a drag anywhere scrolls

        RectTransform content = UIFactory.Rect("Content", viewport);
        content.anchorMin = new Vector2(0f, 0.5f);
        content.anchorMax = new Vector2(1f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 30f;
        layout.padding = new RectOffset(16, 16, 16, 40); // room for the cards' shadows
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false; // cards keep their own (max) width, centred
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;
        return content;
    }

    /// <summary>Waits a frame for the layout, then shows the top of a scroll view.</summary>
    private static IEnumerator ScrollToTop(ScrollRect scroll)
    {
        if (scroll == null) yield break;
        yield return null;
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
    }

    private void SectionTitle(RectTransform parent, string title)
    {
        TextMeshProUGUI t = UIFactory.Text(title, parent, title, theme.BodySize, theme.InkSoft, TextAlignmentOptions.BottomLeft, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(t, -1f, theme.BodySize * 1.4f);
    }

    private void Divider(RectTransform parent)
    {
        Image line = UIFactory.Rounded("Divider", parent, theme.Track, UIFactory.PillRadius, false);
        UIFactory.Size(line, -1f, 4f);
    }

    /// <summary>A horizontal row inside the settings card: icon, then the given parts.</summary>
    private RectTransform SettingRow(RectTransform parent, string name, Sprite icon, float height)
    {
        RectTransform row = UIFactory.Rect(name + " Row", parent);
        UIFactory.Size(row, -1f, height);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        Image ic = UIFactory.Icon(name + " Icon", row, icon, theme.Primary, 56f);
        UIFactory.Size(ic, 56f, 56f, 0f, 56f);
        return row;
    }

    private TextMeshProUGUI RowLabel(RectTransform row, string label)
    {
        TextMeshProUGUI t = UIFactory.Text("Label", row, label, theme.BodySize, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMax = theme.BodySize;
        t.fontSizeMin = theme.BodySize * 0.65f;
        t.overflowMode = TextOverflowModes.Ellipsis;
        UIFactory.Size(t, 0f, theme.BodySize * 1.4f, 1f, 0f); // takes the free width
        return t;
    }

    /// <summary>Music / Sound effects: icon, name above a slider, and a mute button on the right.</summary>
    private Slider VolumeRow(RectTransform parent, string label, Sprite icon, UnityEngine.Events.UnityAction<float> onChange,
        UnityEngine.Events.UnityAction onMute, out Button mute)
    {
        RectTransform row = SettingRow(parent, label, icon, settingsRowHeight + 24f);

        RectTransform column = UIFactory.Rect("Column", row);
        UIFactory.Size(column, 0f, settingsRowHeight + 24f, 1f, 0f);
        VerticalLayoutGroup v = column.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 6f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        TextMeshProUGUI name = UIFactory.Text(label, column, label, theme.BodySize, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(name, -1f, theme.BodySize * 1.3f);
        Slider slider = VolumeSlider(column, label, onChange);

        mute = UIFactory.Button("Mute", row, "", ButtonStyle.Light, icon, 40f);
        UIFactory.Size(mute, 96f, 96f, 0f, 96f);
        mute.onClick.AddListener(onMute);
        return slider;
    }

    /// <summary>Slider: rounded track, coloured fill, round handle. A layout child (its row sets the width).</summary>
    private Slider VolumeSlider(RectTransform parent, string label, UnityEngine.Events.UnityAction<float> onChange)
    {
        RectTransform root = UIFactory.Rect(label + " Slider", parent);
        UIFactory.Size(root, -1f, 46f);
        Image track = UIFactory.Rounded("Track", root, theme.Track, 999f, true);
        UIFactory.Stretch(track.rectTransform);
        RectTransform fillArea = UIFactory.Rect("Fill Area", root);
        UIFactory.Stretch(fillArea);
        Image fill = UIFactory.Rounded("Fill", fillArea, theme.Primary, 999f, false);
        UIFactory.Stretch(fill.rectTransform);
        RectTransform handleArea = UIFactory.Rect("Handle Area", root);
        UIFactory.Stretch(handleArea);
        handleArea.offsetMin = new Vector2(24f, 0f);
        handleArea.offsetMax = new Vector2(-24f, 0f);
        Image handle = UIFactory.Image("Handle", handleArea, UISprites.Circle, Color.white, true);
        handle.rectTransform.sizeDelta = new Vector2(64f, 64f);
        Image ring = UIFactory.Icon("Ring", handle.rectTransform, UISprites.Circle, theme.PrimaryShade, 64f);
        ring.transform.SetAsFirstSibling();
        UIFactory.Stretch(ring.rectTransform, -4f);

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(onChange); // saves at once through the GameManager
        slider.onValueChanged.AddListener(_ => game.Audio.PlaySliderTick()); // hear the new volume
        return slider;
    }

    /// <summary>Icon, name and an on/off switch on the right.</summary>
    private UISwitch SwitchRow(RectTransform parent, string label, Sprite icon, UnityEngine.Events.UnityAction onTap)
    {
        RectTransform row = SettingRow(parent, label, icon, settingsRowHeight);
        RowLabel(row, label);
        UISwitch sw = UISwitch.Create("Switch", row, new Vector2(150f, 68f), onTap);
        UIFactory.Size(sw, 150f, 68f, 0f, 150f);
        return sw;
    }

    /// <summary>Icon and name, then one button per option underneath; the chosen one is pink.</summary>
    private GameObject ChoiceRow(RectTransform parent, string label, string[] options, List<Button> buttons, System.Action<int> choose)
    {
        RectTransform block = UIFactory.Rect(label + " Block", parent);
        VerticalLayoutGroup v = block.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        RectTransform title = SettingRow(block, label, label == "Quality" ? UISprites.Star : UISprites.Clock, 70f);
        RowLabel(title, label);

        RectTransform choices = UIFactory.Rect("Choices", block);
        UIFactory.Size(choices, -1f, 92f);
        HorizontalLayoutGroup h = choices.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 16f;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;

        buttons.Clear();
        for (int i = 0; i < options.Length; i++)
        {
            Button b = UIFactory.Button(options[i], choices, options[i], ButtonStyle.Light, null, theme.BodySize * 0.9f);
            UIFactory.Size(b, 0f, -1f, 1f, 0f); // equal widths
            int index = i; // copy for the lambda: each button remembers its own option
            b.onClick.AddListener(() => choose(index));
            buttons.Add(b);
        }
        return block.gameObject;
    }

    /// <summary>Shows the saved settings on every control (called on open and after any change).</summary>
    private void RefreshSettings()
    {
        if (musicSlider == null) return;
        musicSlider.SetValueWithoutNotify(game.MusicVolume);
        sfxSlider.SetValueWithoutNotify(game.SfxVolume);
        ShowMute(musicMute, musicSlider, game.MusicMuted, UISprites.Music);
        ShowMute(sfxMute, sfxSlider, game.SfxMuted, UISprites.Sound);
        vibrationSwitch.SetOn(game.Vibration);
        tipsSwitch.SetOn(game.ShowTips);
        for (int i = 0; i < qualityButtons.Count; i++)
            UIFactory.Paint(qualityButtons[i], i == game.GraphicsQuality ? ButtonStyle.Primary : ButtonStyle.Light);
        int fps = game.TargetFps <= 30 ? 0 : 1;
        for (int i = 0; i < fpsButtons.Count; i++)
            UIFactory.Paint(fpsButtons[i], i == fps ? ButtonStyle.Primary : ButtonStyle.Light);
    }

    /// <summary>A muted channel: pink button with the "muted" icon, and its slider faded.</summary>
    private void ShowMute(Button mute, Slider slider, bool muted, Sprite icon)
    {
        Transform ic = mute.transform.Find("Face/Icon");
        if (ic != null) ic.GetComponent<Image>().sprite = muted ? UIFactory.SheetOr("icon_mute", UISprites.Close) : icon;
        UIFactory.Paint(mute, muted ? ButtonStyle.Primary : ButtonStyle.Light);
        if (ic != null && muted && theme.Sheet("icon_mute") != null) ic.GetComponent<Image>().color = Color.white; // painted icon keeps its colours
        CanvasGroup g = slider.GetComponent<CanvasGroup>();
        if (g == null) g = slider.gameObject.AddComponent<CanvasGroup>();
        g.alpha = muted ? 0.45f : 1f;
    }

    // =====================================================================
    // Credits
    // =====================================================================

    private UIPanel BuildCredits()
    {
        UIPanel panel = Screen("Credits", settingsBackground, listVeil, out RectTransform root);
        Header(root, "Credits");

        // Stretched between the margins under the header: never wider or taller than the screen.
        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Credits Card", root);
        card.anchorMin = Vector2.zero;
        card.anchorMax = Vector2.one;
        card.offsetMin = new Vector2(margin, margin);
        card.offsetMax = new Vector2(-margin, -190f);
        TextMeshProUGUI text = UIFactory.Text("Text", face,
            "<b>Pixie Pantry</b>\n" +
            "Game design, code and levels: <b>Aliya Shahid</b>\n" +
            "CG223 Game Programming, Air University\n\n" +
            "<b>3D models</b>\n" +
            "Food Kit by Kenney (kenney.nl), CC0\n" +
            "KayKit Restaurant Bits, Adventurers,\n" +
            "Medieval Hexagon Pack and Halloween Bits\n" +
            "by Kay Lousberg (kaylousberg.com), CC0\n" +
            "\"Blueberry\" by Poly by Google, via Poly Pizza, CC-BY 3.0\n\n" +
            "<b>Sound</b>\n" +
            "Interface Sounds by Kenney (kenney.nl), CC0\n" +
            "Music and jingles: made in code\n\n" +
            "<b>Font</b>\n" +
            "Fredoka, SIL Open Font License\n\n" +
            "<b>Made with</b>\n" +
            "Unity 6, Universal Render Pipeline, Cinemachine, TextMeshPro",
            theme.BodySize, theme.Ink, TextAlignmentOptions.Center, false);
        text.lineSpacing = 8f; // a little air between the lines
        UIFactory.Stretch(text.rectTransform, 44f);
        text.enableAutoSizing = true; // a short screen shrinks the text instead of cutting it
        text.fontSizeMax = theme.BodySize;
        text.fontSizeMin = theme.BodySize * 0.6f;
        return panel;
    }

    /// <summary>"Reset all progress?" pop-up: Reset is never done without asking.</summary>
    private UIPanel BuildConfirm()
    {
        UIPanel overlay = UIFactory.Overlay("Confirm Reset", transform);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Card", overlay.transform);
        UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 560f));
        overlay.SetContent(card);

        // Nothing is deleted until the player presses Reset here.
        TextMeshProUGUI q = UIFactory.Text("Question", face,
            "<b>Are you sure?</b>\n<size=70%>This deletes your coins, upgrades, stars and unlocked levels. " +
            "It can't be undone. Your settings are kept.</size>",
            theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, false);
        UIFactory.Place(q.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(680f, 280f));
        q.enableAutoSizing = true; // wraps, and shrinks if it ever needs more room
        q.fontSizeMax = theme.HeadingSize;
        q.fontSizeMin = theme.HeadingSize * 0.6f;

        Button no = UIFactory.Button("Keep", face, "Keep", ButtonStyle.Secondary, UISprites.Close, theme.BodySize);
        UIFactory.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 50f), new Vector2(330f, 116f));
        no.onClick.AddListener(overlay.Hide);
        UIFactory.CloseButton(card, overlay.Hide); // same X as every pop-up
        Button yes = UIFactory.Button("Reset", face, "Reset", ButtonStyle.Primary, UISprites.Check, theme.BodySize);
        UIFactory.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 50f), new Vector2(330f, 116f));
        yes.onClick.AddListener(() =>
        {
            game.ResetProgress();
            overlay.Hide();
            RefreshCounters();
        });
        overlay.HideInstant();
        return overlay;
    }
}
