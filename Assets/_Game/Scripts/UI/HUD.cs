using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The on-screen interface: top bar (level, timer, loop count, compost, orders), the hint,
/// Restart / Next buttons and the win/lose result screen.
/// It sits on the Canvas and builds its own UI in Awake, so the scene only needs a Canvas
/// with this component. Layout numbers are reference pixels for a 1080x1920 CanvasScaler.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameplayManager manager;
    [Tooltip("Empty = Unity's built-in font.")]
    [SerializeField] private Font font;

    [Header("Colours")]
    [SerializeField] private Color barColor = new Color(0.17f, 0.14f, 0.31f, 0.95f);
    [SerializeField] private Color barTextColor = Color.white;
    [SerializeField] private Color barSubtleColor = new Color(0.82f, 0.78f, 0.95f); // orders line
    [SerializeField] private Color warnColor = new Color(1f, 0.75f, 0.2f);  // loop at 80% or more
    [SerializeField] private Color fullColor = new Color(1f, 0.35f, 0.35f); // loop full
    [SerializeField] private Color hintColor = new Color(0.25f, 0.2f, 0.35f);
    [SerializeField] private Color buttonColor = new Color(0.93f, 0.45f, 0.62f);
    [SerializeField] private Color buttonTextColor = Color.white;
    [SerializeField] private Color overlayColor = new Color(0.1f, 0.06f, 0.2f, 0.7f);
    [SerializeField] private Color panelColor = new Color(1f, 0.97f, 0.91f);
    [SerializeField] private Color panelTextColor = new Color(0.2f, 0.16f, 0.3f);
    [SerializeField] private Color winHeaderColor = new Color(0.93f, 0.45f, 0.62f);
    [SerializeField] private Color loseHeaderColor = new Color(0.45f, 0.36f, 0.62f);
    [SerializeField] private Color starOnColor = new Color(1f, 0.78f, 0.2f);
    [SerializeField] private Color starOffColor = new Color(0.86f, 0.82f, 0.76f);

    [Header("Top bar (reference pixels)")]
    [SerializeField, Min(0)] private float barHeight = 250f;
    [SerializeField, Min(0)] private float margin = 36f;
    [SerializeField] private float titleRowY = 26f;   // distance from the top of the bar
    [SerializeField] private float statusRowY = 100f;
    [SerializeField] private float ordersRowY = 172f;
    [SerializeField, Min(1)] private int titleSize = 46;   // biggest + bold: what level am I on?
    [SerializeField, Min(1)] private int timerSize = 46;
    [SerializeField, Min(1)] private int statusSize = 38;  // loop / compost: the danger meters
    [SerializeField, Min(1)] private int ordersSize = 32;  // smallest: extra information
    [SerializeField, Min(1)] private float timerWidth = 220f;
    [Tooltip("Loop count turns amber at this fraction of capacity.")]
    [SerializeField, Range(0f, 1f)] private float warnFraction = 0.8f;

    [Header("Hint and buttons")]
    [SerializeField] private float hintY = 180f;
    [SerializeField, Min(1)] private float hintWidth = 1000f;
    [SerializeField, Min(1)] private int hintSize = 34;
    [SerializeField] private Vector2 buttonSize = new Vector2(320f, 110f);
    [SerializeField, Min(0)] private float buttonMargin = 40f;
    [SerializeField, Min(1)] private int buttonTextSize = 42;

    [Header("Result screen")]
    [SerializeField] private Vector2 panelSize = new Vector2(880f, 820f);
    [SerializeField, Min(1)] private float headerHeight = 150f;
    [SerializeField, Min(1)] private int resultTitleSize = 66;
    [SerializeField, Min(1)] private int resultSubtitleSize = 36;
    [SerializeField, Min(1)] private int resultBodySize = 42;
    [SerializeField, Min(1)] private int resultTipSize = 34;
    [SerializeField, Min(1)] private float starSize = 150f;
    [SerializeField, Min(0)] private float starGap = 190f;
    [Tooltip("Seconds between each star popping in.")]
    [SerializeField, Min(0)] private float starDelay = 0.25f;
    [SerializeField, Min(0.01f)] private float starPopTime = 0.3f;
    [Tooltip("Restart/Next sit this far left/right of the panel centre.")]
    [SerializeField] private float resultButtonOffset = 200f;
    [SerializeField] private float resultButtonBottom = 50f;

    private Text levelText, timerText, loopText, compostText, ordersText, hintText;
    private GameObject bottomButtons;
    private GameObject resultPanel;
    private Image resultHeader;
    private Text resultTitle, resultSubtitle, resultBody, resultTip;
    private Image[] stars;
    private Button resultRestart, resultNext;
    private Button bottomNext;
    private string levelTitle = "";

    private void Awake()
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (manager == null)
        {
            Debug.LogError("HUD: the GameplayManager reference is empty, so the buttons can't work.", this);
            enabled = false;
            return;
        }
        BuildTopBar();
        BuildBottom();
        BuildResultPanel();
    }

    private void OnEnable()
    {
        GameEvents.LoopCountChanged += OnLoopCountChanged;
        GameEvents.CompostChanged += OnCompostChanged;
    }

    private void OnDisable()
    {
        GameEvents.LoopCountChanged -= OnLoopCountChanged;
        GameEvents.CompostChanged -= OnCompostChanged;
    }

    // ---------- Building the UI ----------

    private void BuildTopBar()
    {
        Image bar = UIBuilder.CreateImage("Top Bar", transform, barColor, false);
        RectTransform rt = bar.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, barHeight);

        // Three rows, biggest first (visual hierarchy):
        //   1. level name (bold)                     timer (bold)
        //   2. Loop 7/9                              Compost 1/3
        //   3. Orders left ... Next ...  (smaller, softer colour)
        Vector2 left = new Vector2(0f, 1f), right = new Vector2(1f, 1f);
        float fullWidth = 1080f - 2f * margin;
        float halfWidth = fullWidth / 2f;

        levelText = BarLabel("Level", bar.transform, titleSize, FontStyle.Bold, TextAnchor.UpperLeft, left,
            new Vector2(margin, -titleRowY), new Vector2(fullWidth - timerWidth, titleSize + 14f), barTextColor);
        timerText = BarLabel("Timer", bar.transform, timerSize, FontStyle.Bold, TextAnchor.UpperRight, right,
            new Vector2(-margin, -titleRowY), new Vector2(timerWidth, timerSize + 14f), barTextColor);
        loopText = BarLabel("Loop", bar.transform, statusSize, FontStyle.Bold, TextAnchor.UpperLeft, left,
            new Vector2(margin, -statusRowY), new Vector2(halfWidth, statusSize + 14f), barTextColor);
        compostText = BarLabel("Compost", bar.transform, statusSize, FontStyle.Bold, TextAnchor.UpperRight, right,
            new Vector2(-margin, -statusRowY), new Vector2(halfWidth, statusSize + 14f), barTextColor);
        ordersText = BarLabel("Orders", bar.transform, ordersSize, FontStyle.Normal, TextAnchor.UpperLeft, left,
            new Vector2(margin, -ordersRowY), new Vector2(fullWidth, ordersSize + 14f), barSubtleColor);
    }

    /// <summary>A single-line bar label: it never wraps, so it can't spill into the row below.</summary>
    private Text BarLabel(string name, Transform parent, int size, FontStyle style, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 boxSize, Color color)
    {
        Text t = UIBuilder.CreateText(name, parent, font, size, color, align);
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        UIBuilder.Place(t.rectTransform, anchor, anchor, pos, boxSize);
        return t;
    }

    private void BuildBottom()
    {
        // The hint's bottom edge sits at hintY, just above the buttons, so they never overlap.
        hintText = UIBuilder.CreateText("Hint", transform, font, hintSize, hintColor, TextAnchor.LowerCenter);
        UIBuilder.Place(hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, hintY), new Vector2(hintWidth, 120f));

        // One parent for both buttons, so they can be hidden together behind the result screen.
        bottomButtons = new GameObject("Bottom Buttons", typeof(RectTransform));
        bottomButtons.transform.SetParent(transform, false);
        UIBuilder.Stretch((RectTransform)bottomButtons.transform);

        Button restart = MakeButton("Restart Button", bottomButtons.transform, "Restart");
        UIBuilder.Place((RectTransform)restart.transform, Vector2.zero, Vector2.zero,
            new Vector2(buttonMargin, buttonMargin), buttonSize);
        restart.onClick.AddListener(manager.Restart);

        Button next = MakeButton("Next Button", bottomButtons.transform, "Next level");
        bottomNext = next;
        UIBuilder.Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-buttonMargin, buttonMargin), buttonSize);
        next.onClick.AddListener(manager.NextLevel);
    }

    private Button MakeButton(string name, Transform parent, string label)
    {
        Button b = UIBuilder.CreateButton(name, parent, font, label, buttonTextSize, buttonColor, buttonTextColor);
        b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
        return b;
    }

    private void BuildResultPanel()
    {
        // Full-screen dark overlay. It DOES catch taps, so nothing behind it can be pressed.
        Image overlay = UIBuilder.CreateImage("Result Screen", transform, overlayColor, true);
        UIBuilder.Stretch(overlay.rectTransform);
        resultPanel = overlay.gameObject;

        Image box = UIBuilder.CreateImage("Box", overlay.transform, panelColor, true);
        UIBuilder.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

        // Coloured header band with the big title.
        resultHeader = UIBuilder.CreateImage("Header", box.transform, winHeaderColor, false);
        UIBuilder.Place(resultHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(panelSize.x, headerHeight));
        resultTitle = PanelText("Title", resultHeader.transform, resultTitleSize, FontStyle.Bold, Color.white);
        UIBuilder.Stretch(resultTitle.rectTransform);

        float y = -headerHeight - 30f; // working down from the header
        resultSubtitle = PanelText("Level Name", box.transform, resultSubtitleSize, FontStyle.Normal, panelTextColor);
        PlaceInBox(resultSubtitle.rectTransform, y, resultSubtitleSize + 20f);
        y -= resultSubtitleSize + 40f;

        // Three stars in a row (hidden on a loss).
        stars = new Image[3];
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = UIBuilder.CreateImage($"Star {i + 1}", box.transform, starOffColor, false);
            stars[i].sprite = StarSprite.Get();
            stars[i].preserveAspect = true;
            UIBuilder.Place(stars[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2((i - 1) * starGap, y), new Vector2(starSize, starSize));
        }
        float bodyY = y - starSize - 30f;

        resultBody = PanelText("Body", box.transform, resultBodySize, FontStyle.Bold, panelTextColor);
        PlaceInBox(resultBody.rectTransform, bodyY, resultBodySize * 2.6f);

        resultTip = PanelText("Tip", box.transform, resultTipSize, FontStyle.Normal, panelTextColor);
        PlaceInBox(resultTip.rectTransform, bodyY - resultBodySize * 2.6f - 10f, resultTipSize * 2.6f);

        resultRestart = MakeButton("Restart", box.transform, "Restart");
        resultRestart.onClick.AddListener(manager.Restart);
        resultNext = MakeButton("Next", box.transform, "Next level");
        resultNext.onClick.AddListener(manager.NextLevel);

        resultPanel.SetActive(false);
    }

    private Text PanelText(string name, Transform parent, int size, FontStyle style, Color color)
    {
        Text t = UIBuilder.CreateText(name, parent, font, size, color, TextAnchor.MiddleCenter);
        t.fontStyle = style;
        return t;
    }

    /// <summary>Full-width (minus padding) row in the result box, 'top' pixels below its top edge.</summary>
    private void PlaceInBox(RectTransform rt, float top, float height)
    {
        UIBuilder.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top),
            new Vector2(panelSize.x - 2f * margin, height));
    }

    private void PlaceResultButton(Button b, float x)
    {
        UIBuilder.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(x, resultButtonBottom), buttonSize);
    }

    // ---------- Called by GameplayManager ----------

    /// <param name="canGoNext">False while the next level is still locked: the Next button greys out.</param>
    public void Init(string title, string hint, bool showCompost, bool canGoNext)
    {
        bottomNext.interactable = canGoNext;
        levelTitle = title;
        levelText.text = title;
        hintText.text = hint;
        compostText.gameObject.SetActive(showCompost);
        SetTime(0f);
    }

    public void SetTime(float seconds) => timerText.text = $"{seconds:0.0}s";

    public void SetOrders(int remaining, string next) =>
        ordersText.text = remaining > 0
            ? $"Orders left: {remaining}   Next: {next}"
            : "Last orders: everything is in the bowls!";

    public void ShowWin(int stars, float time, int wilted, int coins, bool canGoNext)
    {
        resultHeader.color = winHeaderColor;
        resultTitle.text = "Order complete!";
        resultSubtitle.text = levelTitle;
        resultBody.text = $"+{coins} coins\nTime {time:0.0}s   Wilted {wilted}";
        resultTip.text = stars < 3 ? "Faster serving earns more stars." : "A perfect feast!";
        SetStarsVisible(true);
        resultNext.gameObject.SetActive(canGoNext); // hidden after the last level
        PlaceResultButton(resultRestart, canGoNext ? -resultButtonOffset : 0f);
        PlaceResultButton(resultNext, resultButtonOffset);
        OpenResult();
        StartCoroutine(PopStars(stars));
    }

    public void ShowLose(LoseReason reason, string message, int coins)
    {
        resultHeader.color = loseHeaderColor;
        resultTitle.text = "Oh no!";
        resultSubtitle.text = levelTitle;
        resultBody.text = $"{message}\n+{coins} coins";
        resultTip.text = reason == LoseReason.CompostFull
            ? "Tip: serve food before it rides 3 laps."
            : "Tip: release only what the open bowls need.";
        SetStarsVisible(false);
        resultNext.gameObject.SetActive(false); // must clear the level to move on
        PlaceResultButton(resultRestart, 0f);   // so Restart moves to the centre
        OpenResult();
    }

    private void OpenResult()
    {
        bottomButtons.SetActive(false); // no duplicate buttons showing behind the panel
        hintText.gameObject.SetActive(false);
        resultPanel.SetActive(true);
    }

    private void SetStarsVisible(bool visible)
    {
        foreach (Image s in stars) s.gameObject.SetActive(visible);
    }

    /// <summary>Earned stars pop in one after another in gold; the others stay grey.</summary>
    private IEnumerator PopStars(int earned)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].color = starOffColor;
            stars[i].transform.localScale = Vector3.one;
        }
        for (int i = 0; i < earned && i < stars.Length; i++)
        {
            yield return new WaitForSeconds(starDelay);
            stars[i].color = starOnColor;
            yield return Juice.Pop(stars[i].transform, Vector3.one, 0.35f, starPopTime);
        }
    }

    // ---------- Event listeners ----------

    private void OnLoopCountChanged(int used, int capacity)
    {
        loopText.text = $"Loop {used}/{capacity}";
        if (used >= capacity) loopText.color = fullColor;
        else if (used >= capacity * warnFraction) loopText.color = warnColor;
        else loopText.color = barTextColor;
    }

    private void OnCompostChanged(int count, int limit) => compostText.text = $"Compost {count}/{limit}";
}
