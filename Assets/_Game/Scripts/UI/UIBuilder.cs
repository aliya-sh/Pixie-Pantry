using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small helpers that create uGUI objects in code (used by the HUD and the number pops).
/// Every label gets raycastTarget = false, so text never blocks taps on the crates.
/// </summary>
public static class UIBuilder
{
    /// <summary>Places a RectTransform: anchor + pivot (0..1), position and size in reference pixels.</summary>
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    /// <summary>Makes a RectTransform fill its parent completely.</summary>
    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(string name, Transform parent, Color color, bool blocksTaps)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = blocksTaps;
        return img;
    }

    public static Text CreateText(string name, Transform parent, Font font, int size, Color color, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false; // labels must never eat taps meant for the crates
        return t;
    }

    /// <summary>A coloured button with a centred label. Only the button's Image catches taps.</summary>
    public static Button CreateButton(string name, Transform parent, Font font, string label,
        int fontSize, Color buttonColor, Color textColor)
    {
        Image img = CreateImage(name, parent, buttonColor, true);
        Button button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;

        Text text = CreateText("Label", img.transform, font, fontSize, textColor, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.text = label;
        return button;
    }
}
