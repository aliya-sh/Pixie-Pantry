using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The on-screen interface: top bar (level, timer, loop count, compost, orders), the hint,
/// Restart / Next buttons and the win/lose result panel.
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
    [SerializeField] private Color barColor = new Color(0.17f, 0.14f, 0.31f, 0.85f);
    [SerializeField] private Color barTextColor = Color.white;
    [SerializeField] private Color warnColor = new Color(1f, 0.75f, 0.2f);  // loop at 80% or more
    [SerializeField] private Color fullColor = new Color(1f, 0.35f, 0.35f); // loop full
    [SerializeField] private Color hintColor = new Color(0.25f, 0.2f, 0.35f);
    [SerializeField] private Color buttonColor = new Color(0.93f, 0.45f, 0.62f);
    [SerializeField] private Color buttonTextColor = Color.white;
    [SerializeField] private Color overlayColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color panelColor = new Color(1f, 0.97f, 0.91f);
    [SerializeField] private Color panelTextColor = new Color(0.2f, 0.16f, 0.3f);

    [Header("Top bar")]
    [SerializeField, Min(0)] private float barHeight = 250f;
    [SerializeField, Min(0)] private float margin = 30f;
    [SerializeField, Min(0)] private float firstRowY = 20f;
    [SerializeField, Min(0)] private float rowGap = 75f;
    [SerializeField, Min(1)] private int titleSize = 42;
    [SerializeField, Min(1)] private int ordersSize = 34;
    [Tooltip("Loop count turns amber at this fraction of capacity.")]
    [SerializeField, Range(0f, 1f)] private float warnFraction = 0.8f;

    [Header("Hint and buttons")]
    [SerializeField] private float hintY = 180f;
    [SerializeField, Min(1)] private float hintWidth = 1000f;
    [SerializeField, Min(1)] private int hintSize = 34;
    [SerializeField] private Vector2 buttonSize = new Vector2(320f, 110f);
    [SerializeField, Min(0)] private float buttonMargin = 40f;
    [SerializeField, Min(1)] private int buttonTextSize = 40;

    [Header("Result panel")]
    [SerializeField] private Vector2 panelSize = new Vector2(880f, 640f);
    [SerializeField, Min(1)] private int resultTitleSize = 64;
    [SerializeField, Min(1)] private int resultBodySize = 40;
    [Tooltip("Restart/Next sit this far left/right of the panel centre.")]
    [SerializeField] private float resultButtonOffset = 200f;
    [SerializeField] private float resultButtonBottom = 50f;

    private Text levelText, timerText, loopText, compostText, ordersText, hintText;
    private Text resultTitle, resultBody;
    private GameObject resultPanel;
    private Button resultRestart, resultNext;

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

        Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f);
        Vector2 half = new Vector2(500f, 70f); // each label box is half the screen wide

        // Three rows: firstRowY, then rowGap lower each time (20, 95, 170 px down).
        levelText = Label("Level", bar.transform, titleSize, TextAnchor.UpperLeft, topLeft, new Vector2(margin, -firstRowY), half);
        timerText = Label("Timer", bar.transform, titleSize, TextAnchor.UpperRight, topRight, new Vector2(-margin, -firstRowY), half);
        loopText = Label("Loop", bar.transform, titleSize, TextAnchor.UpperLeft, topLeft, new Vector2(margin, -firstRowY - rowGap), half);
        compostText = Label("Compost", bar.transform, titleSize, TextAnchor.UpperRight, topRight, new Vector2(-margin, -firstRowY - rowGap), half);
        ordersText = Label("Orders", bar.transform, ordersSize, TextAnchor.UpperLeft, topLeft,
            new Vector2(margin, -firstRowY - 2f * rowGap), new Vector2(2f * half.x, 60f));
    }

    private Text Label(string name, Transform parent, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        Text t = UIBuilder.CreateText(name, parent, font, size, barTextColor, align);
        UIBuilder.Place(t.rectTransform, anchor, anchor, pos, boxSize);
        return t;
    }

    private void BuildBottom()
    {
        // The hint's bottom edge sits at hintY, just above the buttons, so they never overlap.
        hintText = UIBuilder.CreateText("Hint", transform, font, hintSize, hintColor, TextAnchor.LowerCenter);
        UIBuilder.Place(hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, hintY), new Vector2(hintWidth, 120f));

        Button restart = UIBuilder.CreateButton("Restart Button", transform, font, "Restart",
            buttonTextSize, buttonColor, buttonTextColor);
        UIBuilder.Place((RectTransform)restart.transform, Vector2.zero, Vector2.zero,
            new Vector2(buttonMargin, buttonMargin), buttonSize);
        restart.onClick.AddListener(manager.Restart);

        Button next = UIBuilder.CreateButton("Next Button", transform, font, "Next level",
            buttonTextSize, buttonColor, buttonTextColor);
        UIBuilder.Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-buttonMargin, buttonMargin), buttonSize);
        next.onClick.AddListener(manager.NextLevel);
    }

    private void BuildResultPanel()
    {
        // Full-screen dark overlay. It DOES catch taps, so nothing behind it can be pressed.
        Image overlay = UIBuilder.CreateImage("Result Panel", transform, overlayColor, true);
        UIBuilder.Stretch(overlay.rectTransform);
        resultPanel = overlay.gameObject;

        Image box = UIBuilder.CreateImage("Box", overlay.transform, panelColor, true);
        UIBuilder.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

        resultTitle = UIBuilder.CreateText("Title", box.transform, font, resultTitleSize, panelTextColor, TextAnchor.MiddleCenter);
        resultTitle.fontStyle = FontStyle.Bold;
        UIBuilder.Place(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -60f), new Vector2(panelSize.x - 80f, 100f));

        resultBody = UIBuilder.CreateText("Body", box.transform, font, resultBodySize, panelTextColor, TextAnchor.MiddleCenter);
        UIBuilder.Place(resultBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 30f), new Vector2(panelSize.x - 80f, 200f));

        resultRestart = UIBuilder.CreateButton("Restart", box.transform, font, "Restart",
            buttonTextSize, buttonColor, buttonTextColor);
        resultRestart.onClick.AddListener(manager.Restart);

        resultNext = UIBuilder.CreateButton("Next", box.transform, font, "Next level",
            buttonTextSize, buttonColor, buttonTextColor);
        resultNext.onClick.AddListener(manager.NextLevel);

        resultPanel.SetActive(false);
    }

    private void PlaceResultButton(Button b, float x)
    {
        UIBuilder.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(x, resultButtonBottom), buttonSize);
    }

    // ---------- Called by GameplayManager ----------

    public void Init(string title, string hint, bool showCompost)
    {
        levelText.text = title;
        hintText.text = hint;
        compostText.gameObject.SetActive(showCompost);
        SetTime(0f);
    }

    public void SetTime(float seconds) => timerText.text = $"{seconds:0.0}s";

    public void SetOrders(int remaining, string next) =>
        ordersText.text = string.IsNullOrEmpty(next)
            ? $"Orders left: {remaining}"
            : $"Orders left: {remaining}   Next: {next}";

    public void ShowWin(int stars, float time, int wilted)
    {
        resultTitle.text = "Order complete!";
        resultBody.text = $"Stars: {stars} / 3\nTime {time:0.0}s   Wilted {wilted}";
        resultNext.gameObject.SetActive(true);
        PlaceResultButton(resultRestart, -resultButtonOffset);
        PlaceResultButton(resultNext, resultButtonOffset);
        resultPanel.SetActive(true);
    }

    public void ShowLose(string message)
    {
        resultTitle.text = "Oh no!";
        resultBody.text = message;
        resultNext.gameObject.SetActive(false); // must clear the level to move on
        PlaceResultButton(resultRestart, 0f);   // so Restart moves to the centre
        resultPanel.SetActive(true);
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
