using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// An on/off switch drawn in the UI kit's style: a pill track (mint when on, grey when
/// off) with a white knob that slides to the "on" side, and the word ON / OFF on the free
/// side so the state is clear without relying on colour. Tapping it calls 'onTap'; the
/// owner changes the setting and then calls SetOn to show the new state.
/// </summary>
public class UISwitch : MonoBehaviour
{
    private Image track;
    private RectTransform knob;
    private TextMeshProUGUI word;

    public bool IsOn { get; private set; }

    public static UISwitch Create(string name, Transform parent, Vector2 size, UnityEngine.Events.UnityAction onTap)
    {
        UITheme theme = UITheme.Active;
        RectTransform root = UIFactory.Rect(name, parent);
        root.sizeDelta = size;
        UISwitch sw = root.gameObject.AddComponent<UISwitch>();

        sw.track = UIFactory.Rounded("Track", root, theme.Track, UIFactory.PillRadius, true);
        UIFactory.Stretch(sw.track.rectTransform);

        Image knobImage = UIFactory.Image("Knob", sw.track.rectTransform, UISprites.Circle, Color.white, false);
        sw.knob = knobImage.rectTransform;
        float k = size.y - 12f;
        sw.knob.sizeDelta = new Vector2(k, k);

        sw.word = UIFactory.Text("Word", sw.track.rectTransform, "OFF", size.y * 0.36f, theme.InkOnColor, TextAlignmentOptions.Center, true);
        sw.word.textWrappingMode = TextWrappingModes.NoWrap;

        Button button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = sw.track;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        root.gameObject.AddComponent<ButtonFeel>(); // same press feel and click sound as every button
        button.onClick.AddListener(onTap);

        sw.SetOn(false);
        return sw;
    }

    public void SetOn(bool on)
    {
        IsOn = on;
        UITheme theme = UITheme.Active;
        track.color = on ? theme.Secondary : theme.Locked;

        float side = on ? 1f : 0f;
        knob.anchorMin = knob.anchorMax = new Vector2(side, 0.5f);
        knob.pivot = new Vector2(side, 0.5f);
        knob.anchoredPosition = new Vector2(on ? -6f : 6f, 0f);

        // The word sits on the half the knob is not covering.
        RectTransform w = word.rectTransform;
        w.anchorMin = new Vector2(on ? 0f : 0.42f, 0f);
        w.anchorMax = new Vector2(on ? 0.58f : 1f, 1f);
        w.offsetMin = w.offsetMax = Vector2.zero;
        word.text = on ? "ON" : "OFF";
    }
}
