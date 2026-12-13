using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the game's UI pieces in code, all in the same style (UITheme): TextMeshPro text,
/// rounded cards with a soft shadow and a darker bottom "lip", chunky buttons, icons and
/// progress bars. Screens call these instead of styling things one by one.
/// Every text has raycastTarget = false, so labels never block taps.
/// </summary>
public static class UIFactory
{
    private static UITheme Theme => UITheme.Active;

    /// <summary>Pass this (or more) as a radius to get fully round ends (a pill).</summary>
    public const float PillRadius = 999f;

    // ---------- layout helpers ----------

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>anchor + pivot (0..1), position and size in reference pixels.</summary>
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    /// <summary>Fills the parent, leaving 'padding' pixels on every side.</summary>
    public static void Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    // ---------- text ----------

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align, bool bold)
    {
        RectTransform rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Theme.Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false; // labels must never eat taps meant for the crates or buttons
        return t;
    }

    private static readonly System.Collections.Generic.Dictionary<string, Material> Outlines =
        new System.Collections.Generic.Dictionary<string, Material>();

    /// <summary>
    /// Gives a text a thick outline (and a soft drop shadow) for titles over busy pictures.
    /// One shared material per colour/width, so many titles don't each create a material.
    /// </summary>
    public static void Outline(TMP_Text text, Color outline, float width)
    {
        // A bold title is drawn from the separate Fredoka-Bold font asset (weight 700), and
        // only that asset's material would be used. So switch the text to that font directly
        // and outline ITS material.
        if ((text.fontStyle & FontStyles.Bold) != 0 && text.font != null)
        {
            TMP_FontAsset bold = text.font.fontWeightTable[7].regularTypeface;
            if (bold != null)
            {
                text.font = bold;
                text.fontStyle &= ~FontStyles.Bold;
            }
        }
        string key = $"{text.font.name}_{ColorUtility.ToHtmlStringRGBA(outline)}_{width:0.00}";
        if (!Outlines.TryGetValue(key, out Material mat) || mat == null)
        {
            mat = new Material(text.font.material) { name = "Outline " + key };
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, width * 0.6f);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.2f, 0.1f, 0.3f, 0.35f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.4f);
            Outlines[key] = mat;
        }
        text.fontSharedMaterial = mat;
    }

    // ---------- images ----------

    public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool blocksTaps)
    {
        RectTransform rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = blocksTaps;
        img.preserveAspect = sprite != null && sprite.border == Vector4.zero; // icons keep their shape
        return img;
    }

    /// <summary>Rounded rectangle of any size; 'radius' is the corner radius in pixels.</summary>
    public static Image Rounded(string name, Transform parent, Color color, float radius, bool blocksTaps)
    {
        Image img = Image(name, parent, UISprites.Rounded, color, blocksTaps);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        // The sprite's corner is 48 px; a multiplier scales the corner to the radius we want.
        img.pixelsPerUnitMultiplier = UISprites.RoundedRadius / Mathf.Max(1f, radius);
        img.preserveAspect = false;
        if (radius >= PillRadius) img.gameObject.AddComponent<PillShape>(); // always round ends
        return img;
    }

    public static Image Icon(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        Image img = Image(name, parent, sprite, color, false);
        img.rectTransform.sizeDelta = new Vector2(size, size);
        return img;
    }

    // ---------- cards ----------

    /// <summary>
    /// A card: soft shadow, a darker lip along the bottom and the face on top.
    /// Returns the root (to place it) and the face (to put content in).
    /// </summary>
    public static (RectTransform root, RectTransform face) Card(string name, Transform parent, Color face,
        Color shade, bool shadow = true)
    {
        RectTransform root = Rect(name, parent);
        float r = Theme.CornerRadius;

        if (shadow)
        {
            Image s = Image("Shadow", root, UISprites.SoftShadow, Theme.Shadow, false);
            s.type = UnityEngine.UI.Image.Type.Sliced;
            Stretch(s.rectTransform, -22f); // the blur spreads past the card's edge
            s.rectTransform.anchoredPosition = Theme.ShadowOffset;
        }

        Image lip = Rounded("Lip", root, shade, r, false);
        Stretch(lip.rectTransform);

        Image faceImg = Rounded("Face", root, face, r, false);
        Stretch(faceImg.rectTransform);
        faceImg.rectTransform.offsetMin = new Vector2(0f, Theme.ShadeDepth); // raised above the lip
        return (root, faceImg.rectTransform);
    }

    public static (RectTransform root, RectTransform face) PanelCard(string name, Transform parent) =>
        Card(name, parent, Theme.Panel, Theme.PanelShade);

    // ---------- buttons ----------

    public static (Color face, Color shade, Color text) Colors(ButtonStyle style)
    {
        UITheme t = Theme;
        switch (style)
        {
            case ButtonStyle.Secondary: return (t.Secondary, t.SecondaryShade, t.InkOnColor);
            case ButtonStyle.Gold: return (t.Gold, t.GoldShade, t.Ink);
            case ButtonStyle.Purple: return (t.Purple, t.PurpleShade, t.InkOnColor);
            case ButtonStyle.Light: return (t.Panel, t.PanelShade, t.Ink);
            default: return (t.Primary, t.PrimaryShade, t.InkOnColor);
        }
    }

    /// <summary>
    /// A chunky button with a lip, a press animation (ButtonFeel) and an optional icon.
    /// With an empty label the icon sits in the middle (round icon buttons).
    /// </summary>
    public static Button Button(string name, Transform parent, string label, ButtonStyle style,
        Sprite icon = null, float textSize = 0f)
    {
        (Color face, Color shade, Color text) = Colors(style);
        (RectTransform root, RectTransform faceRect) = Card(name, parent, face, shade);
        root.gameObject.AddComponent<CanvasGroup>(); // lets SetInteractable fade the whole button

        // One invisible image on the root catches the tap for the whole button (shadow excluded).
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;

        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = faceRect.GetComponent<Image>();
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.highlightedColor = new Color(1.04f, 1.04f, 1.04f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        root.gameObject.AddComponent<ButtonFeel>();

        AddIconAndLabel(faceRect, label, icon, text, textSize > 0f ? textSize : Theme.ButtonTextSize);
        return button;
    }

    /// <summary>
    /// Icon on the left and label in the game font, laid out the same way on every button,
    /// so buttons of the same size line up exactly.
    /// </summary>
    private static void AddIconAndLabel(RectTransform faceRect, string label, Sprite icon, Color color, float size)
    {
        bool hasLabel = !string.IsNullOrEmpty(label);
        if (icon != null)
        {
            Image ic = Icon("Icon", faceRect, icon, color, size * 1.25f);
            Place(ic.rectTransform, new Vector2(hasLabel ? 0f : 0.5f, 0.5f), new Vector2(hasLabel ? 0f : 0.5f, 0.5f),
                hasLabel ? new Vector2(size * 0.7f, 0f) : Vector2.zero, ic.rectTransform.sizeDelta);
        }
        if (hasLabel)
        {
            TextMeshProUGUI t = Text("Label", faceRect, label, size, color, TextAlignmentOptions.Center, true);
            Stretch(t.rectTransform);
            if (icon != null) t.rectTransform.offsetMin = new Vector2(size * 1.7f, 0f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; // long words shrink instead of spilling out of the button
            t.fontSizeMin = size * 0.6f;
            t.fontSizeMax = size;
        }
    }

    /// <summary>
    /// A painted wooden plank (Art/UI/btn_plank.png, one shape for every menu button) tinted to
    /// 'tint', with the icon and label drawn live in the game font. All planks share the shape,
    /// so they line up exactly; only the colour and words change.
    /// </summary>
    public static Button PlankButton(string name, Transform parent, Sprite plank, Color tint,
        string label, Sprite icon, Color textColor, float textSize)
    {
        Image img = Image(name, parent, plank, tint, true);
        img.preserveAspect = false; // fills the shared box exactly
        img.gameObject.AddComponent<CanvasGroup>();
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        img.gameObject.AddComponent<ButtonFeel>();

        // Icon and word sit side by side as one group, centred on the plank, like the painted
        // sheet buttons. A HorizontalLayoutGroup measures the word, so long and short labels
        // both stay centred and never touch the icon.
        RectTransform group = Rect("Content", img.transform);
        Stretch(group);
        group.offsetMin = new Vector2(Theme.PlankInset, 0f);
        group.offsetMax = new Vector2(-Theme.PlankInset, -4f); // a touch up: the plank's lower edge is its shadow
        var row = group.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = textSize * 0.35f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        if (icon != null)
        {
            Image ic = Icon("Icon", group, icon, textColor, textSize * 1.35f);
            var fit = ic.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = fit.preferredHeight = textSize * 1.35f;
        }
        TextMeshProUGUI t = Text("Label", group, label, textSize, textColor, TextAlignmentOptions.Center, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    /// <summary>
    /// A button that is one picture from the UI sheet (e.g. the painted "Play" button), with
    /// the same press animation and click sound as the kit buttons. The picture keeps its shape.
    /// </summary>
    public static Button SpriteButton(string name, Transform parent, Sprite sprite)
    {
        Image img = Image(name, parent, sprite, Color.white, true);
        img.preserveAspect = true;
        img.gameObject.AddComponent<CanvasGroup>();
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        img.gameObject.AddComponent<ButtonFeel>();
        return button;
    }

    /// <summary>
    /// A painted panel from the UI sheet, 9-sliced so it stretches to any size: the corners
    /// (flowers, ribbon ends) keep their shape and only the middle stretches. 'cornerScale'
    /// draws the corners bigger than the sheet's pixels (2 = twice as big).
    /// Returns null if the sheet isn't sliced, so the caller can use a code-drawn card instead.
    /// </summary>
    public static Image SheetPanel(string name, Transform parent, string spriteName, float cornerScale, bool blocksTaps)
    {
        Sprite sprite = Theme.Sheet(spriteName);
        if (sprite == null) return null;
        Image img = Image(name, parent, sprite, Color.white, blocksTaps);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, cornerScale);
        return img;
    }

    /// <summary>The UI sheet's sprite with this name, or 'fallback' if the sheet isn't sliced.</summary>
    public static Sprite SheetOr(string spriteName, Sprite fallback)
    {
        Sprite s = Theme.Sheet(spriteName);
        return s != null ? s : fallback;
    }

    /// <summary>Greys a button out (half transparent) and turns off taps, or brings it back.</summary>
    public static void SetInteractable(Button button, bool on)
    {
        button.interactable = on;
        CanvasGroup g = button.GetComponent<CanvasGroup>();
        if (g != null) g.alpha = on ? 1f : 0.45f;
    }

    /// <summary>Changes a kit button's label text.</summary>
    public static void SetLabel(Button button, string label)
    {
        TMP_Text t = button.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = label;
    }

    // ---------- bars ----------

    /// <summary>A rounded progress bar. Use SetBar to change how full it is.</summary>
    public static Image Bar(string name, Transform parent, Color fillColor, out RectTransform root)
    {
        Image track = Rounded(name, parent, Theme.Track, 999f, false);
        root = track.rectTransform;
        Image fill = Rounded("Fill", root, fillColor, 999f, false);
        Stretch(fill.rectTransform);
        return fill;
    }

    /// <summary>0 = empty, 1 = full. Moves the fill's right edge, so the round ends stay round.</summary>
    public static void SetBar(Image fill, float value)
    {
        RectTransform rt = fill.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        fill.enabled = value > 0.001f; // an empty bar shows only the track
    }

    // ---------- whole-screen pieces ----------

    /// <summary>
    /// The one backdrop every pop-up in the game uses, so they all look and behave the same:
    /// a blurred copy of the screen behind (BackdropBlur), a black dim on top that catches
    /// taps, and a UIPanel to show/hide it. Cards and buttons are added as children after it.
    /// </summary>
    public static UIPanel Overlay(string name, Transform parent)
    {
        RectTransform root = Rect(name, parent);
        Stretch(root);

        RawImage blur = Rect("Blur", root).gameObject.AddComponent<RawImage>();
        Stretch(blur.rectTransform);
        blur.gameObject.AddComponent<BackdropBlur>();

        Image dim = Image("Dim", root, null, Theme.Overlay, true);
        Stretch(dim.rectTransform);

        root.gameObject.AddComponent<CanvasGroup>();
        return root.gameObject.AddComponent<UIPanel>();
    }

    /// <summary>
    /// The round X in a pop-up's top-right corner. Every pop-up the player may leave has one,
    /// in the same place and size, so it is always found without thinking.
    /// </summary>
    public static Button CloseButton(RectTransform card, UnityEngine.Events.UnityAction onClick)
    {
        Sprite painted = Theme.Sheet("icon_close");
        Button b = painted != null
            ? SpriteButton("Close X", card, painted)
            : Button("Close X", card, "", ButtonStyle.Light, UISprites.Close, 40f);
        float size = Theme.CloseButtonSize;
        Place((RectTransform)b.transform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Theme.CloseButtonInset, new Vector2(size, size));
        b.onClick.AddListener(onClick);
        return b;
    }

    /// <summary>A coin icon followed by a number, e.g. the coin counter.</summary>
    public static TextMeshProUGUI CoinLabel(string name, Transform parent, float size, Color textColor)
    {
        RectTransform root = Rect(name, parent);
        Image coin = Icon("Coin", root, SheetOr("icon_coin", UISprites.Coin), Color.white, size * 1.15f);
        Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, coin.rectTransform.sizeDelta);
        TextMeshProUGUI t = Text("Amount", root, "0", size, textColor, TextAlignmentOptions.Left, true);
        Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(size * 1.4f, 0f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }
}
