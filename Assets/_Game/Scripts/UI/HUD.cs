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
///
/// Layout works on every screen shape: the top bar, Order Board and bottom bar sit inside a
/// SafeArea (clear of notches and the gesture bar), stretch across its width and use layout
/// groups, so nothing is placed for one particular resolution. Pop-ups have their own
/// canvas sorting order, so they are always in front.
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
    [Tooltip("Top of the Order Board, measured down from the top of the safe area.")]
    [SerializeField, Min(0f)] private float boardTop = 136f;
    [SerializeField, Min(1f)] private float portraitSize = 76f;
    [SerializeField, Min(0f)] private float boardPadding = 16f;
    [Tooltip("Height of Pip's hint box. The text shrinks (auto size) to fit it.")]
    [SerializeField, Min(1f)] private float speechHeight = 84f;
    [SerializeField, Min(0f)] private float speechGap = 10f;
    [SerializeField, Min(1f)] private float nextIconSize = 40f;
    [SerializeField, Min(1f)] private float bottomButtonHeight = 112f;
    [SerializeField, Min(0f)] private float bottomButtonGap = 20f;

    [Header("Timer")]
    [Tooltip("The countdown turns red and pulses for this many final seconds.")]
    [SerializeField, Min(0f)] private float hurryTime = 10f;
    [Tooltip("Room kept for the clock and \"1:15\" at the right of the Order Board.")]
    [SerializeField, Min(1f)] private float timerWidth = 170f;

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
    [Tooltip("Where the X sits on a painted panel, from its top-right corner. The panel's top\n" +
             "includes the ribbon, so the X goes lower and further in, onto the wooden board.")]
    [SerializeField] private Vector2 paintedCloseInset = new Vector2(-56f, -150f);
    [Tooltip("Centre of the title on the painted ribbon, from the panel's top edge.")]
    [SerializeField, Min(0f)] private float ribbonTitleY = 62f;
    [SerializeField] private Vector2 winRibbonSize = new Vector2(800f, 298f);
    [SerializeField, Min(1f)] private float loseFaceSize = 220f;

    private UITheme theme;
    private Camera cam;
    private Canvas canvas;
    private RectTransform safe; // everything that must stay clear of notches goes in here

    // top bar
    private RectTransform topBar, badge, loopPill, coinPill;
    private Image badgeFace, badgeLip, loopIcon;
    private TextMeshProUGUI badgeText, loopText, coinText;
    // order board
    private RectTransform board, speech, nextIcons, ordersRow;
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

    private void Awake()
    {
        theme = UITheme.Active;
        cam = Camera.main; // found once, never in Update
        canvas = GetComponentInParent<Canvas>();
        UIFactory.ConfigureCanvas(canvas, UIFactory.HudOrder); // same scaling as every other canvas
        safe = UIFactory.SafeAreaRoot(transform);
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
        (RectTransform root, RectTransform faceRect) = UIFactory.Card(name, topBar, face, shade, false);
        // A huge corner radius is clamped to half the height, which gives round ends.
        foreach (Image img in root.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>();
        return (root, faceRect);
    }

    private void BuildTopBar()
    {
        // One row across the top of the safe area: badge · Loop · coins · (space) · pause.
        // A Horizontal Layout Group places them, so they never overlap; if a narrow screen
        // can't fit their full widths, the pills shrink (down to minWidth) and their text
        // auto-sizes, and the pause button keeps its place on the right edge.
        topBar = UIFactory.Rect("Top Bar", safe);
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(0.5f, 1f);
        float barHeight = pillHeight + 4f;
        topBar.offsetMin = new Vector2(margin, -topY - barHeight);
        topBar.offsetMax = new Vector2(-margin, -topY);
        HorizontalLayoutGroup row = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = pillGap;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        // Level badge (its width is set in Init when the text is known)
        (RectTransform badgeRoot, RectTransform badgeFaceRect) = Pill("Level Badge", theme.Ink, Color.Lerp(theme.Ink, Color.black, 0.35f));
        badge = badgeRoot;
        badgeFace = badgeFaceRect.GetComponent<Image>();
        badgeLip = badge.Find("Lip").GetComponent<Image>();
        badgeText = UIFactory.Text("Text", badgeFaceRect, "Level 1", theme.SmallSize + 4f, theme.InkOnColor, TextAlignmentOptions.Center, true);
        UIFactory.Stretch(badgeText.rectTransform);
        badgeText.rectTransform.offsetMin = new Vector2(16f, 0f);
        badgeText.rectTransform.offsetMax = new Vector2(-16f, 0f);
        FitOneLine(badgeText);

        // Loop pill: loop icon + "Loop 0/12"
        (RectTransform loopRoot, RectTransform loopFace) = Pill("Loop Pill", theme.Panel, theme.PanelShade);
        loopPill = loopRoot;
        loopIcon = UIFactory.Icon("Icon", loopFace, UISprites.Loop, theme.Primary, 40f);
        UIFactory.Place(loopIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), loopIcon.rectTransform.sizeDelta);
        loopText = UIFactory.Text("Text", loopFace, "Loop 0/0", theme.SmallSize + 2f, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        UIFactory.Stretch(loopText.rectTransform);
        loopText.rectTransform.offsetMin = new Vector2(70f, 0f);
        loopText.rectTransform.offsetMax = new Vector2(-14f, 0f);
        FitOneLine(loopText);

        // Coins pill: coin + total coins
        (RectTransform coinRoot, RectTransform coinFace) = Pill("Coins Pill", theme.Panel, theme.PanelShade);
        coinPill = coinRoot;
        coinText = UIFactory.CoinLabel("Coins", coinFace, theme.SmallSize + 2f, theme.Ink);
        RectTransform coinLabel = (RectTransform)coinText.transform.parent;
        UIFactory.Stretch(coinLabel);
        coinLabel.offsetMin = new Vector2(20f, 0f);
        coinLabel.offsetMax = new Vector2(-14f, 0f);
        FitOneLine(coinText);
        coinText.text = GameManager.Instance.Coins.ToString();

        // Free space between the pills and the pause button (takes whatever is left).
        RectTransform spacer = UIFactory.Rect("Spacer", topBar);
        UIFactory.Size(spacer, 0f, -1f, 1f, 0f);

        // Pause button (square-ish, purple), always at the right edge of the safe area
        Button pause = UIFactory.Button("Pause", topBar, "", ButtonStyle.Purple, UISprites.Pause, 36f);
        LayoutElement pauseSize = UIFactory.Size(pause, barHeight, barHeight, 0f, barHeight);
        pauseSize.minHeight = barHeight;
        pause.onClick.AddListener(manager.Pause);
    }

    /// <summary>One line of text that shrinks (never below 60 %) instead of spilling out.</summary>
    private static void FitOneLine(TMP_Text t)
    {
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = t.fontSize * 0.6f;
        t.overflowMode = TextOverflowModes.Ellipsis;
    }

    /// <summary>Tells the top bar how wide each pill would like to be (their text sets it).</summary>
    private void LayoutPills()
    {
        foreach (RectTransform pill in new[] { badge, loopPill, coinPill })
        {
            float width = PillWidth(pill);
            UIFactory.Size(pill, width, pillHeight, 0f, width * 0.6f);
        }
    }

    private float PillWidth(RectTransform pill)
    {
        // GetPreferredValues measures at the full font size (auto size off for the measure).
        if (pill == badge) return Measure(badgeText, badgeText.text) + 56f;
        if (pill == loopPill) return Measure(loopText, "Loop 00/00") + 96f; // room for 2-digit counts
        return Measure(coinText, "00000") + 96f;
    }

    private static float Measure(TMP_Text t, string text)
    {
        bool auto = t.enableAutoSizing;
        t.enableAutoSizing = false;
        float size = t.fontSize;
        t.fontSize = t.fontSizeMax > 0f ? t.fontSizeMax : size;
        float width = t.GetPreferredValues(text).x;
        t.fontSize = size;
        t.enableAutoSizing = auto;
        return width;
    }

    private void BuildBoard()
    {
        // The Order Board stretches across the safe area (left and right margins), so it is
        // never wider than the screen. Inside, one row holds three parts that each get their
        // own space from a Horizontal Layout Group:
        //   [Pip]  [level name / orders + next foods]  [clock 1:15]
        // The middle part takes what is left, so a long level name shrinks or ends in "..."
        // and can never push the timer off the screen.
        (RectTransform boardRoot, RectTransform face) = UIFactory.PanelCard("Order Board", safe);
        board = boardRoot;
        board.anchorMin = new Vector2(0f, 1f);
        board.anchorMax = new Vector2(1f, 1f);
        board.pivot = new Vector2(0.5f, 1f);

        RectTransform header = UIFactory.Rect("Header", face);
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.offsetMin = new Vector2(boardPadding, -boardPadding - portraitSize);
        header.offsetMax = new Vector2(-boardPadding, -boardPadding);
        HorizontalLayoutGroup row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 16f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        // Pip's portrait in a lilac circle
        Image ring = UIFactory.Icon("Pip Circle", header, UISprites.Circle, ModelIcons.PortraitBackground, portraitSize);
        ring.gameObject.AddComponent<Mask>(); // the square photo is cut to the circle's shape
        UIFactory.Size(ring, portraitSize, portraitSize, 0f, portraitSize);
        // Pip is the painted fairy from the UI sheet; without the sheet, a photo of the queen.
        Sprite fairy = theme.Sheet("fairy_portrait");
        Sprite pip = fairy != null ? fairy : ModelIcons.Portrait(pipModel);
        Image portrait = UIFactory.Icon("Pip", ring.rectTransform, pip != null ? pip : UISprites.Hat,
            pip != null ? Color.white : theme.Purple, portraitSize * (fairy != null ? 1.15f : pip != null ? 1f : 0.7f));
        UIFactory.Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, portrait.rectTransform.sizeDelta);

        // Middle: level name (bold, the biggest text) over the orders line
        RectTransform info = UIFactory.Rect("Info", header);
        UIFactory.Size(info, 0f, portraitSize, 1f, 0f); // takes all the width that is left
        VerticalLayoutGroup column = info.gameObject.AddComponent<VerticalLayoutGroup>();
        column.childAlignment = TextAnchor.MiddleLeft;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        column.spacing = 2f;

        boardTitle = UIFactory.Text("Level Name", info, "", theme.HeadingSize * 0.85f, theme.Ink, TextAlignmentOptions.MidlineLeft, true);
        FitOneLine(boardTitle);
        UIFactory.Size(boardTitle, -1f, portraitSize * 0.55f);

        ordersRow = UIFactory.Rect("Orders Row", info);
        UIFactory.Size(ordersRow, -1f, nextIconSize);
        HorizontalLayoutGroup orders = ordersRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        orders.spacing = 8f;
        orders.childAlignment = TextAnchor.MiddleLeft;
        orders.childControlWidth = true;
        orders.childControlHeight = true;
        orders.childForceExpandWidth = false;
        orders.childForceExpandHeight = false;

        boardSubtitle = UIFactory.Text("Orders", ordersRow, "", theme.SmallSize, theme.InkSoft, TextAlignmentOptions.MidlineLeft, false);
        FitOneLine(boardSubtitle);
        UIFactory.Size(boardSubtitle, -1f, nextIconSize, 0f, 120f);

        nextIcons = UIFactory.Rect("Next Icons", ordersRow);
        HorizontalLayoutGroup icons = nextIcons.gameObject.AddComponent<HorizontalLayoutGroup>();
        icons.spacing = 4f;
        icons.childAlignment = TextAnchor.MiddleLeft;
        icons.childControlWidth = true;
        icons.childControlHeight = true;
        icons.childForceExpandWidth = false;
        icons.childForceExpandHeight = false;

        // Right: countdown, clock icon + "1:15", in a fixed-width slot inside the board
        RectTransform timerSlot = UIFactory.Rect("Timer", header);
        UIFactory.Size(timerSlot, timerWidth, portraitSize, 0f, timerWidth * 0.8f);
        HorizontalLayoutGroup timerRow = timerSlot.gameObject.AddComponent<HorizontalLayoutGroup>();
        timerRow.spacing = 6f;
        timerRow.childAlignment = TextAnchor.MiddleRight;
        timerRow.childControlWidth = true;
        timerRow.childControlHeight = true;
        timerRow.childForceExpandWidth = false;
        timerRow.childForceExpandHeight = false;
        timerIcon = UIFactory.Icon("Clock", timerSlot, UISprites.Clock, theme.Primary, 44f);
        UIFactory.Size(timerIcon, 44f, 44f, 0f, 44f);
        timerText = UIFactory.Text("Timer", timerSlot, "", theme.HeadingSize * 0.85f, theme.Ink, TextAlignmentOptions.MidlineRight, true);
        FitOneLine(timerText);
        UIFactory.Size(timerText, 0f, 54f, 1f, 0f);

        // Pip's speech line: the level hint in a soft lilac box under the row. Its height is
        // fixed; the text wraps and shrinks (auto size) to fit, so the board stays compact.
        Image box = UIFactory.Rounded("Pip Says", face, Color.Lerp(theme.Purple, Color.white, 0.86f), theme.CornerRadius * 0.7f, false);
        speech = box.rectTransform;
        speechText = UIFactory.Text("Text", speech, "", theme.SmallSize, theme.Ink, TextAlignmentOptions.MidlineLeft, false);
        UIFactory.Stretch(speechText.rectTransform);
        speechText.rectTransform.offsetMin = new Vector2(20f, 8f);
        speechText.rectTransform.offsetMax = new Vector2(-20f, -8f);
        speechText.textWrappingMode = TextWrappingModes.Normal;
        speechText.enableAutoSizing = true;
        speechText.fontSizeMax = theme.SmallSize;
        speechText.fontSizeMin = theme.SmallSize * 0.7f;
        speechText.overflowMode = TextOverflowModes.Ellipsis; // a very long hint ends in "..."
    }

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
        // A bar stretched across the bottom of the safe area (above the gesture bar). Its
        // Horizontal Layout Group gives the three buttons equal widths (force expand +
        // flexible width 1 each) with the same gap between them, on any screen width.
        RectTransform bar = UIFactory.Rect("Bottom Buttons", safe);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.offsetMin = new Vector2(margin, margin);
        bar.offsetMax = new Vector2(-margin, margin + bottomButtonHeight);
        bottomBar = bar.gameObject;
        HorizontalLayoutGroup row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = bottomButtonGap;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = true;

        float textSize = theme.SmallSize + 4f;
        Button restart = UIFactory.Button("Restart", bar, "Restart", ButtonStyle.Light, UISprites.Restart, textSize);
        UIFactory.Size(restart, 0f, bottomButtonHeight, 1f, 0f);
        restart.onClick.AddListener(manager.Restart);

        // Queen's Blessing booster: sends the food waiting at the gate back into a crate.
        blessingButton = UIFactory.Button("Blessing", bar, "Bless", ButtonStyle.Purple, UISprites.Sparkle, textSize);
        UIFactory.Size(blessingButton, 0f, bottomButtonHeight, 1f, 0f);
        blessingButton.onClick.AddListener(manager.UseBlessing);

        // Enchanted Shelf: park food that no bowl wants, then send it back.
        shelfButton = UIFactory.Button("Shelf", bar, "Shelf", ButtonStyle.Light, UISprites.Shelf, textSize);
        UIFactory.Size(shelfButton, 0f, bottomButtonHeight, 1f, 0f);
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
        Button close = UIFactory.CloseButton(card, () => { pausePanel.Hide(); manager.Resume(); }); // X = Resume
        if (painted != null) ((RectTransform)close.transform).anchoredPosition = paintedCloseInset;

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
        // Rush Hour and the weekly event are not numbered levels: the badge just names the mode.
        if (GameManager.Instance.Mode != RunMode.Normal) badgeText.text = puzzle.BadgeLabel;
        Color badgeColor = puzzle.BadgeColor.a > 0f ? puzzle.BadgeColor : theme.Ink;
        badgeFace.color = badgeColor;
        badgeLip.color = Color.Lerp(badgeColor, Color.black, 0.35f);
        LayoutPills();

        // Order Board: name in the header row, then Pip's hint in a fixed-height box under
        // it (only when the level has a hint and "Show tips" is on in Settings).
        boardTitle.text = puzzle.LevelName;
        float headerHeight = boardPadding * 2f + portraitSize;
        float boardHeight = headerHeight;
        bool hasHint = !string.IsNullOrEmpty(puzzle.Hint) && GameManager.Instance.ShowTips;
        speech.gameObject.SetActive(hasHint);
        if (hasHint)
        {
            speechText.text = $"<b>Pip:</b> {puzzle.Hint}";
            float top = boardPadding + portraitSize + speechGap;
            speech.anchorMin = new Vector2(0f, 1f);
            speech.anchorMax = new Vector2(1f, 1f);
            speech.pivot = new Vector2(0.5f, 1f);
            speech.offsetMin = new Vector2(boardPadding, -top - speechHeight);
            speech.offsetMax = new Vector2(-boardPadding, -top);
            boardHeight += speechGap + speechHeight;
        }
        // Stretched between the margins (never wider than the screen), boardTop below the
        // top of the safe area.
        board.offsetMin = new Vector2(margin, -boardTop - boardHeight - theme.ShadeDepth);
        board.offsetMax = new Vector2(-margin, -boardTop);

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
        SetButtonIcon(shelfButton, unlocked ? UISprites.Shelf : UISprites.Lock);
        UIFactory.SetLocked(shelfButton, !unlocked, ButtonStyle.Light); // grey, same size and place
    }

    /// <summary>Queen's Blessing button: "Bless ×2", or locked until bought.</summary>
    public void SetBlessings(bool unlocked, int left)
    {
        UIFactory.SetLabel(blessingButton, unlocked ? $"Bless ×{left}" : "Locked");
        SetButtonIcon(blessingButton, unlocked ? UISprites.Sparkle : UISprites.Lock);
        UIFactory.SetLocked(blessingButton, !unlocked, ButtonStyle.Purple);
        if (unlocked && left == 0) UIFactory.SetInteractable(blessingButton, false); // used up: faded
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
        // The orders row's layout group puts the pictures right after the text.
        foreach (IngredientType type in next)
        {
            Image icon = UIFactory.Icon(type.DisplayName, nextIcons, ModelIcons.Ingredient(type, ingredientMaterial), Color.white, nextIconSize);
            UIFactory.Size(icon, nextIconSize, nextIconSize, 0f, nextIconSize);
        }
    }

    /// <summary>Rush Hour: "Bowls 12 · Best 30 · Next:" plus pictures of the next orders.</summary>
    public void SetRushScore(int bowls, int best, IReadOnlyList<IngredientType> next)
    {
        for (int i = nextIcons.childCount - 1; i >= 0; i--) Destroy(nextIcons.GetChild(i).gameObject);
        boardSubtitle.text = $"Bowls {bowls} · Best {Mathf.Max(best, bowls)} · Next:";
        foreach (IngredientType type in next)
        {
            Image icon = UIFactory.Icon(type.DisplayName, nextIcons, ModelIcons.Ingredient(type, ingredientMaterial), Color.white, nextIconSize);
            UIFactory.Size(icon, nextIconSize, nextIconSize, 0f, nextIconSize);
        }
    }

    /// <summary>The end of a Rush Hour run: the score, the best score and the coins.</summary>
    public void ShowRushOver(int bowls, int best, bool newBest, int coins)
    {
        // Rush has no "level" to complete, so the painted "Level Complete!" ribbon stays hidden
        // (won = false shows the title text) and the sad face is hidden again: it is not a loss.
        SetBanner(newBest ? "New best!" : "Rush over!", newBest ? theme.Primary : theme.Purple,
            newBest ? theme.PrimaryShade : theme.PurpleShade, false);
        if (loseFace != null) loseFace.gameObject.SetActive(false);
        resultLevel.text = "Rush Hour";
        resultStats.text = $"You filled <b>{bowls}</b> bowl{(bowls == 1 ? "" : "s")}!";
        resultTip.text = newBest ? "That's your best rush yet!" : $"Your best: {best} bowls. Release what the bowls need first!";
        resultCoins.text = "+0";
        lastCoins = coins;
        resultLose.gameObject.SetActive(false);
        SetStarsVisible(false);
        LayoutResultButtons(false);
        OpenResult();
        StartCoroutine(UITween.CountUp(resultCoins, 0, coins, coinCountTime, "+{0}"));
        if (coins > 0) GameManager.Instance.Audio.PlayCoinRun(coinCountTime);
    }

    public void ShowPause() => pausePanel.Show();

    public void ShowWin(int starCount, float time, int wilted, int coins, bool canGoNext, bool newUnlock = false)
    {
        SetBanner("Order complete!", theme.Primary, theme.PrimaryShade, true);
        resultLevel.text = level != null ? level.LevelName : "";
        resultStats.text = $"Time {time:0.0}s   ·   Wilted {wilted}";
        resultTip.text = starCount < 3 ? "Serve faster to earn more stars." : "A perfect feast!";
        int daily = GameManager.Instance.LastDailyBonus;
        if (daily > 0) resultTip.text = GameManager.Instance.Mode == RunMode.Weekly
            ? $"Weekly event complete! +{daily} bonus coins"
            : $"Daily challenge complete! +{daily} bonus coins";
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
        if (!isActiveAndEnabled || !GameManager.Instance.ShowTips) return; // Settings > Show tips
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
