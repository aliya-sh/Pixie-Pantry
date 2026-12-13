using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The in-game interface, styled like the Pixie Pantry mockup and built in code with the
/// UI kit (UIFactory + UITheme, TextMeshPro):
///   top bar     level badge · Loop pill · coins pill · pause button
///   Order Board Pip (Queen Mirabel) + level name + "Orders 2/8 · Next:" with food icons,
///               and Pip's hint as a speech line
///   in the loop "Compost Pot unlocks in Level 3" tag (levels without Freshness)
///   bottom      Restart · Shelf (Enchanted Shelf upgrade)
///   pop-ups     result screen (stars, coins) and pause screen
/// The game world (3D bowls with their labels, crates, loop) is the one from Assignment 3.
/// Text hierarchy: Bold (Fredoka Bold) for names, numbers and buttons; Medium for sentences.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameplayManager manager;
    [Tooltip("Queen Mirabel's model, photographed for Pip's portrait. Empty = a hat icon.")]
    [SerializeField] private GameObject pipModel;
    [Tooltip("Material for greybox ingredient icons (when an ingredient has no model).")]
    [SerializeField] private Material ingredientMaterial;
    [Tooltip("The compost pot: the \"unlocks in Level 3\" tag is pinned over it.")]
    [SerializeField] private Transform compostAnchor;

    [Header("Layout (reference pixels, 1080 × 1920)")]
    [SerializeField, Min(0f)] private float margin = 32f;
    [SerializeField, Min(0f)] private float topY = 28f;
    [SerializeField, Min(1f)] private float pillHeight = 88f;
    [SerializeField, Min(0f)] private float pillGap = 14f;
    [SerializeField, Min(0f)] private float boardTop = 136f;
    [SerializeField, Min(1f)] private float portraitSize = 88f;
    [SerializeField, Min(0f)] private float boardPadding = 22f;
    [SerializeField, Min(1f)] private float speechMinHeight = 74f;
    [SerializeField, Min(1f)] private float nextIconSize = 40f;
    [SerializeField, Min(1f)] private float bottomButtonHeight = 112f;

    [Header("Timer")]
    [Tooltip("The countdown turns red and pulses for this many final seconds.")]
    [SerializeField, Min(0f)] private float hurryTime = 10f;
    [SerializeField, Min(1f)] private float timerWidth = 190f;

    [Header("Behaviour")]
    [Tooltip("The Loop pill turns amber at this fraction of the loop.")]
    [SerializeField, Range(0f, 1f)] private float warnFraction = 0.8f;

    [Header("Callout (short message at the start of a level)")]
    [SerializeField] private Vector2 calloutSize = new Vector2(820f, 150f);
    [Tooltip("Offset from the screen centre, in reference pixels.")]
    [SerializeField] private Vector2 calloutOffset = new Vector2(0f, -40f);
    [Tooltip("Seconds the message stays fully visible.")]
    [SerializeField, Min(0f)] private float calloutTime = 2.5f;
    [SerializeField, Min(0.01f)] private float calloutFadeTime = 0.3f;

    [Header("Result screen")]
    [SerializeField] private Vector2 resultSize = new Vector2(900f, 1010f);
    [SerializeField] private Vector2 bannerSize = new Vector2(780f, 140f);
    [SerializeField, Min(1f)] private float starSize = 150f;
    [SerializeField, Min(0f)] private float starGap = 190f;
    [Tooltip("The middle star is bigger and higher, like a podium.")]
    [SerializeField, Min(1f)] private float middleStarScale = 1.2f;
    [SerializeField, Min(0f)] private float starDelay = 0.22f;
    [SerializeField, Min(0.01f)] private float coinCountTime = 0.8f;

    [Header("Painted UI sheet (used when the sheet is sliced)")]
    [Tooltip("How much bigger than the sheet's pixels the panel corners are drawn.")]
    [SerializeField, Min(0.1f)] private float panelCornerScale = 2f;
    [Tooltip("Extra height of a painted panel: room for its ribbon and flower corners.")]
    [SerializeField, Min(0f)] private float paintedExtraHeight = 110f;
    [Tooltip("How far below the top the content of a painted panel starts (under the ribbon).")]
    [SerializeField, Min(0f)] private float paintedContentTop = 70f;
    [Tooltip("Centre of the title on the painted ribbon, from the panel's top edge.")]
    [SerializeField, Min(0f)] private float ribbonTitleY = 62f;
    [SerializeField] private Vector2 winRibbonSize = new Vector2(800f, 298f);
    [SerializeField, Min(1f)] private float loseFaceSize = 220f;

    private UITheme theme;
    private Camera cam;
    private Canvas canvas;

    // top bar
    private RectTransform badge, loopPill, coinPill;
    private Image badgeFace, badgeLip, loopIcon;
    private TextMeshProUGUI badgeText, loopText, coinText;
    // order board
    private RectTransform board, speech, nextIcons;
    private TextMeshProUGUI boardTitle, boardSubtitle, speechText, timerText;
    private Image timerIcon;
    private int lastWholeSecond = -1;
    // in the loop
    private RectTransform compostTag;
    // callout
    private RectTransform callout;
    private CanvasGroup calloutGroup;
    private TextMeshProUGUI calloutText;
    private Coroutine calloutRoutine;
    // bottom
    private GameObject bottomBar;
    private Button shelfButton, blessingButton;
    // pop-ups
    private UIPanel resultPanel, pausePanel;
    private Image bannerFace, bannerLip;
    private TextMeshProUGUI resultTitle, resultLevel, resultCoins, resultStats, resultTip, resultLose;
    private RectTransform resultCoinRow;
    private Image[] stars;
    private Image winRibbon, loseFace;
    private Sprite paintedStar;
    private Button resultRestart, resultNext, resultAd, resultShop;
    private MockAdPanel ad;
    private int lastCoins;
    private float resultButtonsBottom = 56f;

    private PuzzleLevel level;

    private float FullWidth => 1080f - 2f * margin;

    private void Awake()
    {
        theme = UITheme.Active;
        cam = Camera.main; // found once, never in Update
        canvas = GetComponentInParent<Canvas>();
        if (manager == null)
        {
            Debug.LogError("HUD: the GameplayManager reference is empty, so the buttons can't work.", this);
            enabled = false;
            return;
        }
        BuildTopBar();
        BuildBoard();
        BuildCompostTag();
        BuildCallout();
        BuildBottom();
        BuildResult();
        BuildPause();
    }

    private void OnEnable()
    {
        GameEvents.LoopCountChanged += OnLoopCountChanged;
        GameManager.Instance.CoinsChanged += OnCoinsChanged;
    }

    private void OnDisable()
    {
        GameEvents.LoopCountChanged -= OnLoopCountChanged;
        if (GameManager.Exists) GameManager.Instance.CoinsChanged -= OnCoinsChanged;
    }

    // =====================================================================
    // Building
    // =====================================================================

    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);

    /// <summary>A pill: a card with fully round ends and no shadow (top bar items).</summary>
    private (RectTransform root, RectTransform face) Pill(string name, Color face, Color shade)
    {
        (RectTransform root, RectTransform faceRect) = UIFactory.Card(name, transform, face, shade, false);
        // A huge corner radius is clamped to half the height, which gives round ends.
        foreach (Image img in root.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>();
        return (root, faceRect);
    }

    private void BuildTopBar()
    {
        // Level badge (its width is set in Init when the text is known)
        (RectTransform badgeRoot, RectTransform badgeFaceRect) = Pill("Level Badge", theme.Ink, Color.Lerp(theme.Ink, Color.black, 0.35f));
        badge = badgeRoot;
        badgeFace = badgeFaceRect.GetComponent<Image>();
        badgeLip = badge.Find("Lip").GetComponent<Image>();
        badgeText = UIFactory.Text("Text", badgeFaceRect, "Level 1", theme.SmallSize + 4f, theme.InkOnColor, TextAlignmentOptions.Center, true);
        UIFactory.Stretch(badgeText.rectTransform);
        badgeText.textWrappingMode = TextWrappingModes.NoWrap;

        // Loop pill: loop icon + "Loop 0/12"
        (RectTransform loopRoot, RectTransform loopFace) = Pill("Loop Pill", theme.Panel, theme.PanelShade);
        loopPill = loopRoot;
        loopIcon = UIFactory.Icon("Icon", loopFace, UISprites.Loop, theme.Primary, 40f);
        UIFactory.Place(loopIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), loopIcon.rectTransform.sizeDelta);
        loopText = UIFactory.Text("Text", loopFace, "Loop 0/0", theme.SmallSize + 2f, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        UIFactory.Stretch(loopText.rectTransform);
        loopText.rectTransform.offsetMin = new Vector2(76f, 0f);
        loopText.textWrappingMode = TextWrappingModes.NoWrap;

        // Coins pill: coin + total coins
        (RectTransform coinRoot, RectTransform coinFace) = Pill("Coins Pill", theme.Panel, theme.PanelShade);
        coinPill = coinRoot;
        coinText = UIFactory.CoinLabel("Coins", coinFace, theme.SmallSize + 2f, theme.Ink);
        RectTransform coinLabel = (RectTransform)coinText.transform.parent;
        UIFactory.Stretch(coinLabel);
        coinLabel.offsetMin = new Vector2(22f, 0f);
        coinText.text = GameManager.Instance.Coins.ToString();

        // Pause button (square-ish, purple)
        Button pause = UIFactory.Button("Pause", transform, "", ButtonStyle.Purple, UISprites.Pause, 36f);
        UIFactory.Place((RectTransform)pause.transform, TopRight, TopRight, new Vector2(-margin, -topY), new Vector2(pillHeight + 4f, pillHeight + 4f));
        pause.onClick.AddListener(manager.Pause);
    }

    /// <summary>Lays the pills out left to right (their widths follow their text).</summary>
    private void LayoutPills()
    {
        float x = margin;
        foreach (RectTransform pill in new[] { badge, loopPill, coinPill })
        {
            float width = PillWidth(pill);
            UIFactory.Place(pill, TopLeft, TopLeft, new Vector2(x, -topY), new Vector2(width, pillHeight));
            x += width + pillGap;
        }
    }

    private float PillWidth(RectTransform pill)
    {
        if (pill == badge) return badgeText.GetPreferredValues(badgeText.text).x + 56f;
        if (pill == loopPill) return loopText.GetPreferredValues("Loop 00/00").x + 100f; // room for 2-digit counts
        return coinText.GetPreferredValues("00000").x + 96f;
    }

    private void BuildBoard()
    {
        (RectTransform boardRoot, RectTransform face) = UIFactory.PanelCard("Order Board", transform);
        board = boardRoot;

        // Pip's portrait in a lilac circle
        Image ring = UIFactory.Icon("Pip Circle", face, UISprites.Circle, ModelIcons.PortraitBackground, portraitSize);
        ring.gameObject.AddComponent<Mask>(); // the square photo is cut to the circle's shape
        UIFactory.Place(ring.rectTransform, TopLeft, TopLeft, new Vector2(boardPadding, -boardPadding), ring.rectTransform.sizeDelta);
        // Pip is the painted fairy from the UI sheet; without the sheet, a photo of the queen.
        Sprite fairy = theme.Sheet("fairy_portrait");
        Sprite pip = fairy != null ? fairy : ModelIcons.Portrait(pipModel);
        Image portrait = UIFactory.Icon("Pip", ring.rectTransform, pip != null ? pip : UISprites.Hat,
            pip != null ? Color.white : theme.Purple, portraitSize * (fairy != null ? 1.15f : pip != null ? 1f : 0.7f));
        UIFactory.Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, portrait.rectTransform.sizeDelta);

        // Level name (bold, the biggest text) and the orders line under it
        float textX = boardPadding + portraitSize + 20f;
        boardTitle = UIFactory.Text("Level Name", face, "", theme.HeadingSize * 0.9f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        PlaceTopLeft(boardTitle.rectTransform, textX, -boardPadding + 2f, FullWidth - textX - boardPadding - timerWidth, 54f);

        // Countdown in the board's top-right corner: clock icon + "1:15"
        timerIcon = UIFactory.Icon("Clock", face, UISprites.Clock, theme.Primary, 44f);
        UIFactory.Place(timerIcon.rectTransform, TopRight, new Vector2(1f, 1f), new Vector2(-boardPadding - timerWidth + 44f, -boardPadding - 6f), timerIcon.rectTransform.sizeDelta);
        timerText = UIFactory.Text("Timer", face, "", theme.HeadingSize * 0.9f, theme.Ink, TextAlignmentOptions.TopRight, true);
        UIFactory.Place(timerText.rectTransform, TopRight, TopRight, new Vector2(-boardPadding, -boardPadding + 2f), new Vector2(timerWidth - 54f, 54f));
        timerText.textWrappingMode = TextWrappingModes.NoWrap;
        boardTitle.textWrappingMode = TextWrappingModes.NoWrap;
        boardTitle.overflowMode = TextOverflowModes.Ellipsis;

        boardSubtitle = UIFactory.Text("Orders", face, "", theme.SmallSize, theme.InkSoft, TextAlignmentOptions.TopLeft, false);
        PlaceTopLeft(boardSubtitle.rectTransform, textX, -boardPadding - 52f, 560f, 40f);
        boardSubtitle.textWrappingMode = TextWrappingModes.NoWrap;

        nextIcons = UIFactory.Rect("Next Icons", face);
        HorizontalLayoutGroup icons = nextIcons.gameObject.AddComponent<HorizontalLayoutGroup>();
        icons.spacing = 4f;
        icons.childControlWidth = false;
        icons.childControlHeight = false;
        icons.childForceExpandWidth = false;
        icons.childAlignment = TextAnchor.MiddleLeft;

        // Pip's speech line: the level hint in a soft lilac box inside the board
        Image box = UIFactory.Rounded("Pip Says", face, Color.Lerp(theme.Purple, Color.white, 0.86f), theme.CornerRadius * 0.7f, false);
        speech = box.rectTransform;
        speechText = UIFactory.Text("Text", speech, "", theme.SmallSize, theme.Ink, TextAlignmentOptions.MidlineLeft, false);
        UIFactory.Stretch(speechText.rectTransform);
        speechText.rectTransform.offsetMin = new Vector2(22f, 10f);
        speechText.rectTransform.offsetMax = new Vector2(-22f, -10f);
    }

    private static void PlaceTopLeft(RectTransform rt, float x, float y, float width, float height) =>
        UIFactory.Place(rt, TopLeft, TopLeft, new Vector2(x, y), new Vector2(width, height));

    private void BuildCompostTag()
    {
        // "Compost Pot unlocks in Level 3", shown over the pot's spot in levels without Freshness
        (RectTransform tagRoot, RectTransform tagFace) = UIFactory.Card("Compost Lock", transform,
            new Color(theme.Panel.r, theme.Panel.g, theme.Panel.b, 0.8f),
            new Color(theme.Locked.r, theme.Locked.g, theme.Locked.b, 0.6f), false);
        compostTag = tagRoot;
        Image lockIcon = UIFactory.Icon("Lock", tagFace, UISprites.Lock, theme.InkSoft, 32f);
        UIFactory.Place(lockIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), lockIcon.rectTransform.sizeDelta);
        TextMeshProUGUI tagText = UIFactory.Text("Text", tagFace, "", theme.SmallSize * 0.85f, theme.InkSoft, TextAlignmentOptions.MidlineLeft, false);
        UIFactory.Stretch(tagText.rectTransform);
        tagText.rectTransform.offsetMin = new Vector2(58f, 0f);
        tagText.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void BuildCallout()
    {
        // e.g. "Only two bowls open!". With the UI sheet, Pip the fairy says it in her
        // painted speech box; without it, a gold card.
        Sprite dialog = theme.Sheet("dialog_fairy");
        RectTransform textArea;
        Color ink;
        if (dialog != null)
        {
            Image box = UIFactory.Image("Callout", transform, dialog, Color.white, false);
            box.preserveAspect = true;
            callout = box.rectTransform;
            UIFactory.Place(callout, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), calloutOffset,
                new Vector2(calloutSize.x, calloutSize.x * dialog.rect.height / dialog.rect.width));
            textArea = UIFactory.Rect("Text Area", callout);
            UIFactory.Stretch(textArea);
            // the fairy fills the left ~38 % of the picture; the box is the rest
            textArea.anchorMin = new Vector2(0.4f, 0.15f);
            textArea.anchorMax = new Vector2(0.95f, 0.85f);
            ink = theme.Ink;
        }
        else
        {
            (Color face, Color shade, Color text) = UIFactory.Colors(ButtonStyle.Gold);
            (RectTransform root, RectTransform faceRect) = UIFactory.Card("Callout", transform, face, shade);
            callout = root;
            UIFactory.Place(callout, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), calloutOffset, calloutSize);
            textArea = faceRect;
            ink = text;
        }
        calloutText = UIFactory.Text("Text", textArea, "", theme.HeadingSize, ink, TextAlignmentOptions.Center, true);
        UIFactory.Stretch(calloutText.rectTransform, 16f);
        calloutText.enableAutoSizing = true;
        calloutText.fontSizeMin = theme.BodySize;
        calloutText.fontSizeMax = theme.HeadingSize;
        calloutGroup = callout.gameObject.AddComponent<CanvasGroup>();
        // It only informs: taps go through it to the crates underneath.
        calloutGroup.blocksRaycasts = false;
        calloutGroup.interactable = false;
        callout.gameObject.SetActive(false);
    }

    private void BuildBottom()
    {
        RectTransform bar = UIFactory.Rect("Bottom Buttons", transform);
        UIFactory.Stretch(bar);
        bottomBar = bar.gameObject;
        const float gap = 20f;
        float width = (FullWidth - 2f * gap) / 3f;
        Vector2 size = new Vector2(width, bottomButtonHeight);

        Button restart = UIFactory.Button("Restart", bar, "Restart", ButtonStyle.Light, UISprites.Restart, theme.SmallSize + 4f);
        UIFactory.Place((RectTransform)restart.transform, Vector2.zero, Vector2.zero, new Vector2(margin, margin), size);
        restart.onClick.AddListener(manager.Restart);

        // Queen's Blessing booster: sends the food waiting at the gate back into a crate.
        blessingButton = UIFactory.Button("Blessing", bar, "Bless", ButtonStyle.Purple, UISprites.Sparkle, theme.SmallSize + 4f);
        UIFactory.Place((RectTransform)blessingButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, margin), size);
        blessingButton.onClick.AddListener(manager.UseBlessing);

        // Enchanted Shelf: park food that no bowl wants, then send it back.
        shelfButton = UIFactory.Button("Shelf", bar, "Shelf", ButtonStyle.Light, UISprites.Shelf, theme.SmallSize + 4f);
        UIFactory.Place((RectTransform)shelfButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-margin, margin), size);
        shelfButton.onClick.AddListener(manager.ToggleShelf);
    }

    private void BuildResult()
    {
        resultPanel = UIFactory.Overlay("Result Screen", transform);
        RectTransform card, face;
        float top = 0f;      // content offset from the card's top
        float bottom = 0f;   // extra lift for the buttons (flower corners)
        Image painted = UIFactory.SheetPanel("Card", resultPanel.transform, "panel_pink", panelCornerScale, true);
        if (painted != null)
        {
            // Painted pink panel from the UI sheet; the title sits on its ribbon.
            card = face = painted.rectTransform;
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f),
                resultSize + new Vector2(0f, paintedExtraHeight));
            top = -paintedContentTop;
            bottom = 30f;
            resultTitle = RibbonTitle(face, theme.PrimaryShade);

            // On a win the sheet's "Level Complete!" ribbon covers the top edge instead.
            Sprite ribbon = theme.Sheet("ribbon_level_complete");
            if (ribbon != null)
            {
                winRibbon = UIFactory.Image("Level Complete", face, ribbon, Color.white, false);
                UIFactory.Place(winRibbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), winRibbonSize);
            }
            paintedStar = theme.Sheet("icon_star");
            Sprite sad = theme.Sheet("face_sad");
            if (sad != null)
            {
                loseFace = UIFactory.Icon("Sad Face", face, sad, Color.white, loseFaceSize);
                UIFactory.Place(loseFace.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, top - 290f), loseFace.rectTransform.sizeDelta);
            }
        }
        else
        {
            (card, face) = UIFactory.PanelCard("Card", resultPanel.transform);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), resultSize);

            // Banner across the top edge of the card, like a ribbon.
            (RectTransform banner, RectTransform bannerFaceRect) = UIFactory.Card("Banner", face, theme.Primary, theme.PrimaryShade);
            UIFactory.Place(banner, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), bannerSize);
            bannerFace = bannerFaceRect.GetComponent<Image>();
            bannerLip = banner.Find("Lip").GetComponent<Image>();
            resultTitle = UIFactory.Text("Title", bannerFaceRect, "", theme.TitleSize * 0.92f, theme.InkOnColor, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(resultTitle.rectTransform);
            resultTitle.textWrappingMode = TextWrappingModes.NoWrap;
        }
        resultPanel.SetContent(card);

        resultLevel = Row(face, "Level Name", theme.BodySize, theme.InkSoft, true, top - 110f, 50f);

        stars = new Image[3];
        for (int i = 0; i < stars.Length; i++)
        {
            float size = i == 1 ? starSize * middleStarScale : starSize;
            stars[i] = UIFactory.Icon($"Star {i + 1}", face, UISprites.Star, theme.Locked, size);
            float y = i == 1 ? -265f : -290f;
            UIFactory.Place(stars[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2((i - 1) * starGap, top + y), new Vector2(size, size));
        }

        // Coins earned: coin icon + "+52", counted up from 0.
        resultCoinRow = UIFactory.Rect("Coins", face);
        UIFactory.Place(resultCoinRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, top - 440f), new Vector2(320f, 80f));
        resultCoins = UIFactory.CoinLabel("Coin Label", resultCoinRow, theme.TitleSize * 0.85f, theme.GoldShade);
        UIFactory.Stretch((RectTransform)resultCoins.transform.parent);

        resultStats = Row(face, "Stats", theme.BodySize, theme.Ink, true, top - 525f, 50f);
        resultTip = Row(face, "Tip", theme.SmallSize, theme.InkSoft, false, top - 590f, 90f);

        // Big "You lose" where the stars would be (only on a loss, and only without the sad face).
        resultLose = UIFactory.Text("You Lose", face, "You lose", theme.TitleSize * 1.35f, theme.Danger, TextAlignmentOptions.Center, true);
        UIFactory.Place(resultLose.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, top - 280f), new Vector2(760f, 140f));

        resultRestart = UIFactory.Button("Retry", face, "Retry", ButtonStyle.Secondary, UISprites.Restart);
        resultRestart.onClick.AddListener(manager.Restart);
        resultNext = UIFactory.Button("Next", face, "Next", ButtonStyle.Primary, UISprites.Next);
        resultNext.onClick.AddListener(manager.NextLevel);
        resultButtonsBottom = 56f + bottom;

        // Optional rewarded ad (the player's choice) and the way to the shop.
        resultAd = UIFactory.Button("Watch Ad", face, "2× coins", ButtonStyle.Gold, UISprites.Play, theme.BodySize);
        UIFactory.Place((RectTransform)resultAd.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-200f, 196f + bottom), new Vector2(360f, 110f));
        resultAd.onClick.AddListener(WatchAd);
        resultShop = UIFactory.Button("Shop", face, "Shop", ButtonStyle.Light, UISprites.Bag, theme.BodySize);
        UIFactory.Place((RectTransform)resultShop.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 196f + bottom), new Vector2(360f, 110f));
        resultShop.onClick.AddListener(() => GameManager.Instance.GoToMenu(MenuScreen.Shop));

        ad = MockAdPanel.Create(transform);
        resultPanel.HideInstant();
    }

    /// <summary>A white title with a coloured outline, centred on a painted panel's ribbon.</summary>
    private TextMeshProUGUI RibbonTitle(RectTransform panel, Color outline)
    {
        TextMeshProUGUI t = UIFactory.Text("Title", panel, "", theme.TitleSize * 0.8f, theme.InkOnColor, TextAlignmentOptions.Center, true);
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -ribbonTitleY), new Vector2(560f, 100f));
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMin = theme.TitleSize * 0.5f;
        t.fontSizeMax = theme.TitleSize * 0.8f;
        UIFactory.Outline(t, outline, 0.2f);
        return t;
    }

    private void BuildPause()
    {
        pausePanel = UIFactory.Overlay("Pause Screen", transform);
        RectTransform card, face;
        float top = 0f;
        Image painted = UIFactory.SheetPanel("Card", pausePanel.transform, "panel_gold", panelCornerScale, true);
        if (painted != null)
        {
            // Painted gold panel; "Paused" sits on its ribbon.
            card = face = painted.rectTransform;
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 850f + paintedExtraHeight));
            top = -paintedContentTop;
            RibbonTitle(face, theme.GoldShade).text = "Paused";
        }
        else
        {
            (card, face) = UIFactory.PanelCard("Card", pausePanel.transform);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 850f));
            (RectTransform banner, RectTransform bannerFaceRect) = UIFactory.Card("Banner", face, theme.Purple, theme.PurpleShade);
            UIFactory.Place(banner, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(560f, 130f));
            TextMeshProUGUI title = UIFactory.Text("Title", bannerFaceRect, "Paused", theme.TitleSize * 0.9f, theme.InkOnColor, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(title.rectTransform);
        }
        pausePanel.SetContent(card);

        Button resume = UIFactory.Button("Resume", face, "Resume", ButtonStyle.Secondary, UISprites.Play);
        UIFactory.Place((RectTransform)resume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top - 140f), new Vector2(540f, theme.ButtonHeight));
        resume.onClick.AddListener(() => { pausePanel.Hide(); manager.Resume(); });
        UIFactory.CloseButton(card, () => { pausePanel.Hide(); manager.Resume(); }); // X = Resume

        Button restart = UIFactory.Button("Restart", face, "Restart", ButtonStyle.Light, UISprites.Restart);
        UIFactory.Place((RectTransform)restart.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top - 290f), new Vector2(540f, theme.ButtonHeight));
        restart.onClick.AddListener(manager.Restart);

        Button menu = UIFactory.Button("Menu", face, "Main menu", ButtonStyle.Light, UISprites.Home);
        UIFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top - 440f), new Vector2(540f, theme.ButtonHeight));
        menu.onClick.AddListener(() => GameManager.Instance.GoToMenu(MenuScreen.Main));

        Button quit = UIFactory.Button("Quit", face, "Quit game", ButtonStyle.Light, UISprites.Close);
        UIFactory.Place((RectTransform)quit.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top - 590f), new Vector2(540f, theme.ButtonHeight));
        quit.onClick.AddListener(GameManager.Instance.QuitGame); // progress is saved first

        pausePanel.HideInstant();
    }

    /// <summary>A centred line of text across the result card, 'top' pixels below its top edge.</summary>
    private TextMeshProUGUI Row(RectTransform parent, string name, float size, Color color, bool bold, float top, float height)
    {
        TextMeshProUGUI t = UIFactory.Text(name, parent, "", size, color, TextAlignmentOptions.Center, bold);
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top),
            new Vector2(resultSize.x - 120f, height));
        return t;
    }

    // =====================================================================
    // Called by GameplayManager
    // =====================================================================

    /// <summary>Fills the HUD for a level.</summary>
    public void Init(int levelIndex, PuzzleLevel puzzle, bool canGoNext)
    {
        level = puzzle;

        // Badge: "Level 5 · Boss", in the level's own colour if it has one.
        badgeText.text = string.IsNullOrEmpty(puzzle.BadgeLabel)
            ? $"Level {levelIndex + 1}" : $"Level {levelIndex + 1} · {puzzle.BadgeLabel}";
        Color badgeColor = puzzle.BadgeColor.a > 0f ? puzzle.BadgeColor : theme.Ink;
        badgeFace.color = badgeColor;
        badgeLip.color = Color.Lerp(badgeColor, Color.black, 0.35f);
        LayoutPills();

        // Order Board: name, then Pip's hint in the speech box; the board grows to fit it.
        boardTitle.text = puzzle.LevelName;
        float headerHeight = boardPadding * 2f + portraitSize;
        float boardHeight = headerHeight;
        bool hasHint = !string.IsNullOrEmpty(puzzle.Hint);
        speech.gameObject.SetActive(hasHint);
        if (hasHint)
        {
            speechText.text = $"<b>Pip:</b> {puzzle.Hint}";
            float textWidth = FullWidth - boardPadding * 2f - 44f;
            float h = Mathf.Max(speechMinHeight, speechText.GetPreferredValues(speechText.text, textWidth, 0f).y + 24f);
            speech.anchorMin = new Vector2(0f, 1f);
            speech.anchorMax = new Vector2(1f, 1f);
            speech.pivot = new Vector2(0.5f, 1f);
            speech.offsetMin = new Vector2(boardPadding, -headerHeight - h + boardPadding * 0.4f);
            speech.offsetMax = new Vector2(-boardPadding, -headerHeight + boardPadding * 0.4f);
            boardHeight += h;
        }
        UIFactory.Place(board, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -boardTop),
            new Vector2(FullWidth, boardHeight + theme.ShadeDepth));

        // No Freshness yet: show which level unlocks the Compost Pot.
        bool freshness = puzzle.MaxLaps > 0;
        int unlockLevel = FirstFreshnessLevel();
        compostTag.gameObject.SetActive(!freshness && unlockLevel > 0);
        if (compostTag.gameObject.activeSelf)
        {
            TMP_Text t = compostTag.GetComponentInChildren<TMP_Text>();
            t.text = $"Compost Pot unlocks in Level {unlockLevel}";
            PinToWorld(compostTag, compostAnchor, new Vector2(t.GetPreferredValues(t.text).x + 82f, 60f));
        }

    }

    /// <summary>Enchanted Shelf button: "Shelf 1/2" (parked / spaces), or locked until bought.</summary>
    public void SetShelf(bool unlocked, int parked, int spaces)
    {
        UIFactory.SetLabel(shelfButton, unlocked ? $"Shelf {parked}/{spaces}" : "Locked");
        UIFactory.SetInteractable(shelfButton, unlocked);
        SetButtonIcon(shelfButton, unlocked ? UISprites.Shelf : UISprites.Lock);
    }

    /// <summary>Queen's Blessing button: "Bless ×2", or locked until bought.</summary>
    public void SetBlessings(bool unlocked, int left)
    {
        UIFactory.SetLabel(blessingButton, unlocked ? $"Bless ×{left}" : "Locked");
        UIFactory.SetInteractable(blessingButton, unlocked && left > 0);
        SetButtonIcon(blessingButton, unlocked ? UISprites.Sparkle : UISprites.Lock);
    }

    /// <summary>
    /// Shows the countdown (time left) when the level has a limit, otherwise the time played.
    /// In the last seconds it turns red and pulses once per second.
    /// </summary>
    public void SetTime(float elapsed, float limit)
    {
        bool limited = limit > 0f;
        float shown = limited ? Mathf.Max(0f, limit - elapsed) : elapsed;
        int whole = Mathf.CeilToInt(shown);
        if (whole == lastWholeSecond) return; // only update the text once a second
        lastWholeSecond = whole;
        timerText.text = $"{whole / 60}:{whole % 60:00}";

        bool hurry = limited && shown <= hurryTime;
        timerText.color = hurry ? theme.Danger : theme.Ink;
        timerIcon.color = hurry ? theme.Danger : theme.Primary;
        if (hurry && isActiveAndEnabled)
        {
            StartCoroutine(UITween.Punch(timerText.transform, 0.2f, 0.25f));
            if (whole > 0) GameManager.Instance.Audio.PlayTimerTick(); // tick... tick... in the last seconds
        }
    }

    /// <summary>"Orders 2/8 · Next:" plus pictures of the next orders, or "Fill all three bowls!".</summary>
    public void SetOrders(int served, int total, IReadOnlyList<IngredientType> next)
    {
        for (int i = nextIcons.childCount - 1; i >= 0; i--) Destroy(nextIcons.GetChild(i).gameObject);
        int bowls = level != null ? level.OpenBowls : 0;
        if (total <= bowls && served == 0)
        {
            boardSubtitle.text = $"Fill all {NumberWord(bowls)} bowls!";
            return;
        }
        boardSubtitle.text = next.Count > 0 ? $"Orders {served}/{total} · Next:" : $"Orders {served}/{total} · Last orders!";
        float x = boardPadding + portraitSize + 20f + boardSubtitle.GetPreferredValues(boardSubtitle.text).x + 10f;
        PlaceTopLeft(nextIcons, x, -boardPadding - 50f, 200f, nextIconSize);
        foreach (IngredientType type in next)
            UIFactory.Icon(type.DisplayName, nextIcons, ModelIcons.Ingredient(type, ingredientMaterial), Color.white, nextIconSize);
    }

    public void ShowPause() => pausePanel.Show();

    public void ShowWin(int starCount, float time, int wilted, int coins, bool canGoNext, bool newUnlock = false)
    {
        SetBanner("Order complete!", theme.Primary, theme.PrimaryShade, true);
        resultLevel.text = level != null ? level.LevelName : "";
        resultStats.text = $"Time {time:0.0}s   ·   Wilted {wilted}";
        resultTip.text = starCount < 3 ? "Serve faster to earn more stars." : "A perfect feast!";
        int daily = GameManager.Instance.LastDailyBonus;
        if (daily > 0) resultTip.text = $"Daily challenge complete! +{daily} bonus coins";
        resultCoins.text = "+0";
        lastCoins = coins;
        resultLose.gameObject.SetActive(false);
        SetStarsVisible(true);
        LayoutResultButtons(canGoNext);
        OpenResult();
        StartCoroutine(Celebrate(starCount, coins, newUnlock));
    }

    public void ShowLose(LoseReason reason, string message, int coins)
    {
        SetBanner("Oh no!", theme.Purple, theme.PurpleShade, false);
        resultLevel.text = level != null ? level.LevelName : "";
        resultStats.text = message;
        resultTip.text = reason == LoseReason.CompostFull ? "Tip: serve food before it rides too many laps."
            : reason == LoseReason.TimeUp ? "Tip: release the crates the bowls want first, and keep the loop moving."
            : "Tip: release only what the open bowls need.";
        resultCoins.text = "+0";
        lastCoins = coins;
        resultLose.gameObject.SetActive(loseFace == null); // the sad face says it when there is one
        SetStarsVisible(false);
        LayoutResultButtons(false); // must clear the level to move on
        OpenResult();
        StartCoroutine(UITween.CountUp(resultCoins, 0, coins, coinCountTime, "+{0}"));
        if (coins > 0) GameManager.Instance.Audio.PlayCoinRun(coinCountTime);
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    /// <summary>Puts a HUD element over a point in the 3D world (the camera never moves).</summary>
    private void PinToWorld(RectTransform rt, Transform anchor, Vector2 size)
    {
        if (anchor == null || cam == null) return;
        Vector2 screen = cam.WorldToScreenPoint(anchor.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, null, out Vector2 local);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = local;
        rt.sizeDelta = size;
    }

    private static void SetButtonIcon(Button button, Sprite sprite)
    {
        Transform icon = button.transform.Find("Face/Icon");
        if (icon != null) icon.GetComponent<Image>().sprite = sprite;
    }

    /// <summary>Number of the first level that has Freshness (for the compost tag).</summary>
    private static int FirstFreshnessLevel()
    {
        GameManager gm = GameManager.Instance;
        for (int i = 0; i < gm.LevelCount; i++)
            if (gm.GetLevel(i) != null && gm.GetLevel(i).MaxLaps > 0) return i + 1;
        return 0;
    }

    public static string NumberWord(int n) => n == 1 ? "one" : n == 2 ? "two" : n == 3 ? "three" : n.ToString();

    /// <summary>Shows a short message in the middle of the screen, then fades it away.</summary>
    public void ShowCallout(string message)
    {
        if (!isActiveAndEnabled) return;
        calloutText.text = message;
        if (calloutRoutine != null) StopCoroutine(calloutRoutine);
        calloutRoutine = StartCoroutine(CalloutRoutine());
    }

    private IEnumerator CalloutRoutine()
    {
        callout.gameObject.SetActive(true);
        StartCoroutine(UITween.Scale(callout, 0.6f, 1f, calloutFadeTime, true)); // pops in while it fades in
        yield return UITween.Fade(calloutGroup, 0f, 1f, calloutFadeTime);
        yield return new WaitForSecondsRealtime(calloutTime);
        yield return UITween.Fade(calloutGroup, 1f, 0f, calloutFadeTime);
        callout.gameObject.SetActive(false);
        calloutRoutine = null;
    }

    private void SetBanner(string title, Color face, Color lip, bool won)
    {
        resultTitle.text = title;
        if (bannerFace != null) bannerFace.color = face; // code-drawn banner only
        if (bannerLip != null) bannerLip.color = lip;
        // Painted panel: a win shows the sheet's "Level Complete!" ribbon over the title.
        if (winRibbon != null)
        {
            winRibbon.gameObject.SetActive(won);
            resultTitle.gameObject.SetActive(!won);
        }
        if (loseFace != null) loseFace.gameObject.SetActive(!won);
    }

    /// <summary>Plays the mock ad; the extra coins are added only if it is watched to the end.</summary>
    private void WatchAd()
    {
        ad.Play(() =>
        {
            int bonus = GameManager.Instance.ClaimAdReward();
            if (bonus <= 0) return;
            StartCoroutine(UITween.CountUp(resultCoins, lastCoins, lastCoins + bonus, coinCountTime, "+{0}"));
            GameManager.Instance.Audio.PlayCoinRun(coinCountTime);
            UIFactory.SetInteractable(resultAd, false); // one ad per run
            UIFactory.SetLabel(resultAd, "Doubled!");
        });
    }

    private void LayoutResultButtons(bool canGoNext)
    {
        UIFactory.SetInteractable(resultAd, lastCoins > 0);
        UIFactory.SetLabel(resultAd, "2× coins");
        resultNext.gameObject.SetActive(canGoNext);
        PlaceResultButton(resultRestart, canGoNext ? -200f : 0f);
        PlaceResultButton(resultNext, 200f);
    }

    private void PlaceResultButton(Button b, float x) =>
        UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(x, resultButtonsBottom), new Vector2(360f, theme.ButtonHeight));

    private void OpenResult()
    {
        bottomBar.SetActive(false); // no duplicate buttons behind the pop-up
        resultPanel.Show();
    }

    private void SetStarsVisible(bool visible)
    {
        foreach (Image s in stars) s.gameObject.SetActive(visible);
    }

    /// <summary>Earned stars pop in one by one in gold, then the coins count up.</summary>
    private IEnumerator Celebrate(int earned, int coins, bool newUnlock)
    {
        foreach (Image s in stars)
        {
            s.sprite = UISprites.Star; // grey outline-free star until earned
            s.color = theme.Locked;
            s.transform.localScale = Vector3.one;
        }
        yield return new WaitForSecondsRealtime(theme.PanelTime);
        for (int i = 0; i < earned && i < stars.Length; i++)
        {
            // The painted gold star from the sheet, or the code-drawn one tinted gold.
            stars[i].sprite = paintedStar != null ? paintedStar : UISprites.Star;
            stars[i].color = paintedStar != null ? Color.white : theme.Gold;
            GameManager.Instance.Audio.PlayStar(i); // each star a little higher
            yield return UITween.Scale(stars[i].transform, 0.2f, 1f, starDelay * 1.6f, true);
        }
        if (coins > 0) GameManager.Instance.Audio.PlayCoinRun(coinCountTime);
        yield return UITween.CountUp(resultCoins, 0, coins, coinCountTime, "+{0}");
        yield return UITween.Punch(resultCoinRow, 0.15f, 0.2f);
        if (newUnlock) GameManager.Instance.Audio.PlayUnlock(); // the next level just opened
    }

    // =====================================================================
    // Event listeners
    // =====================================================================

    private void OnLoopCountChanged(int used, int capacity)
    {
        loopText.text = $"Loop {used}/{capacity}";
        float k = capacity > 0 ? (float)used / capacity : 0f;
        // Ink while safe, amber near full, red when full: an early warning before a jam.
        Color c = k >= 1f ? theme.Danger : k >= warnFraction ? theme.Warning : theme.Ink;
        loopText.color = c;
        loopIcon.color = k >= warnFraction ? c : theme.Primary;
    }

    private void OnCoinsChanged(int total) => coinText.text = total.ToString();
}
