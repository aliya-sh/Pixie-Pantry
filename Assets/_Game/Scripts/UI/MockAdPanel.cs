using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A fake rewarded ad (no ad SDK): a full-screen card with a 3-second countdown.
/// The reward is given only if the countdown finishes. The Close button is ALWAYS visible
/// and closing early simply gives no reward; nothing else happens (the player is never
/// punished for saying no). The ad only opens when the player presses "Watch ad".
/// </summary>
public class MockAdPanel : MonoBehaviour
{
    [Tooltip("How long the fake ad plays, in seconds.")]
    [SerializeField, Min(0.5f)] private float adLength = 3f;

    private UIPanel panel;
    private TextMeshProUGUI countdown;
    private Image bar;
    private System.Action onFinished;
    private Coroutine playing;

    /// <summary>Builds the ad screen under a canvas (called once by the screen that owns it).</summary>
    public static MockAdPanel Create(Transform canvas)
    {
        UITheme theme = UITheme.Active;
        UIPanel overlay = UIFactory.Overlay("Mock Ad", canvas, UIFactory.AdOrder); // over the result pop-up
        MockAdPanel ad = overlay.gameObject.AddComponent<MockAdPanel>();
        ad.panel = overlay;

        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Ad Card", overlay.transform);
        UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 980f));
        overlay.SetContent(card);

        TextMeshProUGUI tag = UIFactory.Text("Sponsored", face, "AD · Pretend sponsor", theme.SmallSize, theme.InkSoft, TextAlignmentOptions.Center, true);
        UIFactory.Place(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 44f));

        Image sparkle = UIFactory.Icon("Sparkle", face, UISprites.Sparkle, theme.Gold, 260f);
        UIFactory.Place(sparkle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -270f), sparkle.rectTransform.sizeDelta);

        TextMeshProUGUI pitch = UIFactory.Text("Pitch", face, "Moonbeam Honey Tea\n<size=70%>Brewed by pixies, sipped by queens.</size>",
            theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(pitch.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(760f, 140f));

        ad.bar = UIFactory.Bar("Progress", face, theme.Gold, out RectTransform track);
        UIFactory.Place(track, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(620f, 26f));

        ad.countdown = UIFactory.Text("Countdown", face, "", theme.BodySize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(ad.countdown.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(700f, 50f));

        // Always visible, so the player can say no at any moment.
        Button close = UIFactory.Button("Close", face, "Close (no reward)", ButtonStyle.Light, UISprites.Close, theme.SmallSize + 4f);
        UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(520f, 110f));
        close.onClick.AddListener(ad.Skip);
        UIFactory.CloseButton(card, ad.Skip); // the same X as every other pop-up

        overlay.HideInstant();
        return ad;
    }

    /// <summary>Plays the ad; onFinished runs only when the full countdown is watched.</summary>
    public void Play(System.Action finished)
    {
        onFinished = finished;
        panel.Show();
        if (playing != null) StopCoroutine(playing);
        playing = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // Unscaled time: the ad plays even when the game behind it is frozen.
        for (float t = 0f; t < adLength; t += Time.unscaledDeltaTime)
        {
            UIFactory.SetBar(bar, t / adLength);
            countdown.text = $"Reward in {Mathf.CeilToInt(adLength - t)}…";
            yield return null;
        }
        UIFactory.SetBar(bar, 1f);
        countdown.text = "Reward earned!";
        yield return new WaitForSecondsRealtime(0.5f);
        panel.Hide();
        onFinished?.Invoke(); // the reward is given only here, after the whole ad
        onFinished = null;
    }

    private void Skip()
    {
        if (playing != null) StopCoroutine(playing);
        onFinished = null; // closed early: no reward, and no penalty either
        panel.Hide();
    }
}
