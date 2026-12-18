using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The menu screens for the extras outside the levels (a second part of MenuUI, so they
/// share its helpers: Screen, Header, ScrollList, WrappedText):
///   - side buttons on the main menu (with a red dot when something is waiting),
///   - the daily gift basket and the Fortune Wheel (pop-ups),
///   - the Sticker Book, the Recipe Book and the Pixie Garden (screens),
///   - the Looks tab in the shop, and the Rush Hour / weekly event cards in Level Select.
/// All rules and saving are in Extras and GameManager; this file only draws and calls them.
/// </summary>
public partial class MenuUI
{
    [Header("Extras")]
    [Tooltip("Size of the round side buttons on the main menu (gift, wheel, stickers...).")]
    [SerializeField, Min(1f)] private float sideButtonSize = 112f;
    [SerializeField, Min(0f)] private float sideButtonGap = 58f;
    [SerializeField] private Vector2 giftPopupSize = new Vector2(900f, 900f);
    [SerializeField] private Vector2 wheelPopupSize = new Vector2(900f, 1180f);
    [SerializeField, Min(1f)] private float wheelSize = 640f;
    [Tooltip("Cards per row in the Pixie Garden.")]
    [SerializeField, Min(1)] private int gardenColumns = 3;
    [SerializeField] private Vector2 gardenCardSize = new Vector2(300f, 400f);
    [Tooltip("Ingredient material for recipe pictures (greybox food without a model).")]
    [SerializeField] private Material ingredientMaterial;

    private const string LooksCategory = "Looks";

    private Extras extras;
    private readonly Dictionary<string, Image> sideDots = new Dictionary<string, Image>();
    private UIPanel giftPopup, wheelPopup;
    private RectTransform giftDays, wheel;
    private TextMeshProUGUI giftTitle, wheelMessage;
    private Button giftButton, wheelButton;
    private RectTransform stickerList, recipeList, gardenGrid;
    private TextMeshProUGUI stickerSummary, gardenSummary;
    private bool spinning;

    /// <summary>Called from Awake: builds the extra screens and pop-ups.</summary>
    private void BuildExtras()
    {
        extras = game.Extras;
        screens[MenuScreen.Stickers] = BuildListScreen("Stickers", "Sticker Book", menuBackground, out stickerList, out stickerSummary);
        screens[MenuScreen.Recipes] = BuildListScreen("Recipes", "Recipe Book", settingsBackground, out recipeList, out _);
        screens[MenuScreen.Garden] = BuildGarden();
    }

    /// <summary>Pop-ups are built last so they are drawn above every screen.</summary>
    private void BuildExtraPopups()
    {
        giftPopup = BuildGiftPopup();
        wheelPopup = BuildWheelPopup();
    }

    /// <summary>Fills an extra screen when it opens (Show calls this).</summary>
    private void FillExtraScreen(MenuScreen screen)
    {
        if (screen == MenuScreen.Stickers) FillStickers();
        if (screen == MenuScreen.Recipes) FillRecipes();
        if (screen == MenuScreen.Garden) FillGarden();
    }

    private void OnExtrasChanged()
    {
        RefreshSideDots();
        if (current == MenuScreen.Stickers) FillStickers();
    }

    private bool AnyExtraPopupOpen =>
        (giftPopup != null && giftPopup.IsVisible) || (wheelPopup != null && wheelPopup.IsVisible);

    private void HideExtraPopups()
    {
        if (giftPopup != null && giftPopup.IsVisible) giftPopup.Hide();
        if (wheelPopup != null && wheelPopup.IsVisible && !spinning) wheelPopup.Hide();
    }

    // =====================================================================
    // Main menu side buttons
    // =====================================================================

    /// <summary>
    /// Round buttons down both sides of the main menu: gift, wheel and stickers on the left,
    /// recipes and garden on the right (under the Daily button). A red dot shows when
    /// something is waiting to be collected.
    /// </summary>
    private void BuildSideButtons(RectTransform root)
    {
        float top = -margin - 8f - 88f - 30f;     // under the stars / coins pills
        float step = sideButtonSize + sideButtonGap;
        SideButton(root, "Gift", "icon_gift", UISprites.Bag, true, top, OpenGift);
        SideButton(root, "Wheel", null, UISprites.Sparkle, true, top - step, OpenWheel);
        SideButton(root, "Stickers", "icon_star", UISprites.Star, true, top - step * 2f, () => Show(MenuScreen.Stickers));
        float rightTop = top - dailyOpenButtonSize.y - 24f; // under the Daily button
        SideButton(root, "Recipes", "icon_heart", UISprites.Hat, false, rightTop, () => Show(MenuScreen.Recipes));
        SideButton(root, "Garden", null, UISprites.Wing, false, rightTop - step, () => Show(MenuScreen.Garden));
    }

    /// <summary>A round button with a painted sheet icon (or a drawn fallback in pink), a name and a red dot.</summary>
    private void SideButton(RectTransform parent, string label, string sheetIcon, Sprite fallback, bool left, float y, UnityEngine.Events.UnityAction onClick)
    {
        Sprite painted = sheetIcon != null ? theme.Sheet(sheetIcon) : null;
        Sprite icon = painted != null ? painted : fallback;
        Vector2 anchor = new Vector2(left ? 0f : 1f, 1f);
        float x = left ? margin + sideButtonSize / 2f : -margin - sideButtonSize / 2f;
        Button b = UIFactory.Button(label, parent, "", ButtonStyle.Light, null);
        UIFactory.Place((RectTransform)b.transform, anchor, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(sideButtonSize, sideButtonSize));
        foreach (Image img in b.GetComponentsInChildren<Image>())
            if (img.type == Image.Type.Sliced) img.gameObject.AddComponent<PillShape>(); // round
        Transform face = b.transform.Find("Face");
        Image pic = UIFactory.Icon("Icon", face != null ? face : b.transform, icon, painted != null ? Color.white : theme.Primary, sideButtonSize * 0.62f);
        UIFactory.Place(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, pic.rectTransform.sizeDelta);
        b.onClick.AddListener(onClick);

        TextMeshProUGUI name = UIFactory.Text("Name", parent, label, theme.SmallSize * 0.85f, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(name.rectTransform, anchor, new Vector2(0.5f, 1f), new Vector2(x, y - sideButtonSize - 2f), new Vector2(sideButtonSize + 70f, 44f));
        UIFactory.Outline(name, Color.white, 0.25f);

        Image dot = UIFactory.Icon("Dot", b.transform, UISprites.Circle, theme.Danger, 34f);
        UIFactory.Place(dot.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -12f), dot.rectTransform.sizeDelta);
        sideDots[label] = dot;
    }

    private void RefreshSideDots()
    {
        if (extras == null) return;
        SetDot("Gift", extras.GiftReady);
        SetDot("Wheel", extras.FreeSpinReady);
        SetDot("Stickers", extras.StickersToClaim > 0);
        SetDot("Recipes", false);
        SetDot("Garden", false);
    }

    private void SetDot(string key, bool on)
    {
        if (sideDots.TryGetValue(key, out Image dot) && dot != null) dot.gameObject.SetActive(on);
    }

    // =====================================================================
    // Daily gift basket
    // =====================================================================

    private UIPanel BuildGiftPopup()
    {
        UIPanel overlay = UIFactory.Overlay("Gift Basket", transform);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Card", overlay.transform);
        UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, giftPopupSize);
        overlay.SetContent(card);

        Image gift = UIFactory.Icon("Basket", face, UIFactory.SheetOr("icon_gift", UISprites.Bag), Color.white, 130f);
        UIFactory.Place(gift.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), gift.rectTransform.sizeDelta);
        StartCoroutine(Breathe(gift.transform));

        giftTitle = UIFactory.Text("Title", face, "Daily Gift Basket", theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(giftTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(780f, 64f));
        TextMeshProUGUI sub = UIFactory.Text("Sub", face, "Come back every day: the baskets get bigger! Miss a day and it starts again.",
            theme.SmallSize * 0.85f, theme.InkSoft, TextAlignmentOptions.Center, false);
        UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -248f), new Vector2(760f, 80f));

        // Seven day tiles: four on the first row, three on the second.
        giftDays = UIFactory.Rect("Days", face);
        UIFactory.Place(giftDays, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(800f, 360f));
        GridLayoutGroup grid = giftDays.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(180f, 170f);
        grid.spacing = new Vector2(16f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        giftButton = UIFactory.Button("Open", face, "Open basket!", ButtonStyle.Gold, UIFactory.SheetOr("icon_gift", UISprites.Bag));
        UIFactory.Place((RectTransform)giftButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(480f, theme.ButtonHeight));
        giftButton.onClick.AddListener(ClaimGift);
        // The painted gift keeps its own colours (buttons tint their icon like their text).
        if (theme.Sheet("icon_gift") != null && giftButton.transform.Find("Face/Icon") is Transform giftIcon)
            giftIcon.GetComponent<Image>().color = Color.white;

        UIFactory.CloseButton(card, overlay.Hide);
        overlay.HideInstant();
        return overlay;
    }

    private void OpenGift()
    {
        FillGiftDays();
        giftPopup.Show();
    }

    private void FillGiftDays()
    {
        ClearList(giftDays);
        ExtrasConfig x = extras.Config;
        int today = extras.GiftIndex;
        bool ready = extras.GiftReady;
        for (int i = 0; i < x.GiftDays.Count; i++)
        {
            bool opened = i < today || (i == today && !ready);
            bool isToday = i == today;
            Color tile = isToday ? Color.Lerp(theme.Primary, Color.white, 0.55f) : opened ? Color.Lerp(theme.Secondary, Color.white, 0.6f) : theme.Panel;
            (RectTransform root, RectTransform face) = UIFactory.Card($"Day {i + 1}", giftDays, tile, theme.PanelShade);

            TextMeshProUGUI day = UIFactory.Text("Day", face, $"Day {i + 1}", theme.SmallSize * 0.85f, theme.Ink, TextAlignmentOptions.Top, true);
            UIFactory.Place(day.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(170f, 40f));

            ExtrasConfig.GiftDay g = x.GiftDays[i];
            bool coins = g.coins > 0;
            Image icon = UIFactory.Icon("Icon", face, opened ? UISprites.Check : coins ? UIFactory.SheetOr("icon_coin", UISprites.Coin) : UISprites.Sparkle,
                opened ? theme.Secondary : coins ? Color.white : theme.Purple, 58f);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), icon.rectTransform.sizeDelta);

            string what = coins ? $"+{g.coins}" : "";
            if (g.blessings > 0) what += (what.Length > 0 ? " " : "") + $"Bless×{g.blessings}";
            TextMeshProUGUI amount = UIFactory.Text("Amount", face, what, theme.SmallSize * 0.8f, theme.Ink, TextAlignmentOptions.Bottom, true);
            UIFactory.Place(amount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(170f, 40f));
            amount.enableAutoSizing = true;
            amount.fontSizeMin = theme.SmallSize * 0.55f;
            amount.fontSizeMax = theme.SmallSize * 0.8f;
            if (isToday && ready) StartCoroutine(Breathe(root));
        }
        UIFactory.SetLabel(giftButton, ready ? "Open basket!" : "See you tomorrow!");
        UIFactory.SetInteractable(giftButton, ready);
    }

    private void ClaimGift()
    {
        ExtrasConfig.GiftDay gift = extras.ClaimGift();
        if (gift == null) return;
        AudioManager.Instance.PlayUnlock();
        giftTitle.text = gift.blessings > 0 && gift.coins > 0 ? $"+{gift.coins} coins and {gift.blessings} Blessings!"
            : gift.blessings > 0 ? $"{gift.blessings} free Blessing{(gift.blessings > 1 ? "s" : "")}!" : $"+{gift.coins} coins!";
        StartCoroutine(UITween.Punch(giftTitle.transform, 0.25f, 0.3f));
        FillGiftDays();
        RefreshCounters();
    }

    // =====================================================================
    // Fortune Wheel
    // =====================================================================

    private UIPanel BuildWheelPopup()
    {
        UIPanel overlay = UIFactory.Overlay("Fortune Wheel", transform);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard("Card", overlay.transform);
        UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, wheelPopupSize);
        overlay.SetContent(card);

        TextMeshProUGUI title = UIFactory.Text("Title", face, "Fairy Fortune Wheel", theme.HeadingSize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(780f, 64f));

        // The wheel: one "pie slice" per prize. Each slice is the circle sprite drawn as a
        // radial fill (fillAmount = 1/n), turned to its own angle.
        ExtrasConfig x = extras.Config;
        int n = Mathf.Max(1, x.WheelPrizes.Count);
        float slice = 360f / n;
        Image rim = UIFactory.Icon("Rim", face, UISprites.Circle, theme.Gold, wheelSize + 36f);
        UIFactory.Place(rim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f - wheelSize / 2f), rim.rectTransform.sizeDelta);
        wheel = UIFactory.Rect("Wheel", rim.rectTransform);
        UIFactory.Place(wheel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wheelSize, wheelSize));
        for (int i = 0; i < n; i++)
        {
            ExtrasConfig.WheelPrize prize = x.WheelPrizes[i];
            Image part = UIFactory.Image($"Slice {i + 1}", wheel, UISprites.Circle, prize.color, false);
            UIFactory.Stretch(part.rectTransform);
            part.type = Image.Type.Filled;
            part.fillMethod = Image.FillMethod.Radial360;
            part.fillOrigin = (int)Image.Origin360.Top;
            part.fillClockwise = true;
            part.fillAmount = 1f / n;
            part.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * slice); // clockwise from the top

            // The label sits in the middle of its slice, reading outwards.
            float middle = (i + 0.5f) * slice * Mathf.Deg2Rad;
            TextMeshProUGUI label = UIFactory.Text("Prize", wheel, prize.label, theme.BodySize, theme.Ink, TextAlignmentOptions.Center, true);
            Vector2 at = new Vector2(Mathf.Sin(middle), Mathf.Cos(middle)) * wheelSize * 0.32f;
            UIFactory.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(170f, 60f));
            label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(i + 0.5f) * slice + 90f);
            label.enableAutoSizing = true;
            label.fontSizeMin = theme.SmallSize * 0.6f;
            label.fontSizeMax = theme.BodySize;
        }
        Image hub = UIFactory.Icon("Hub", wheel, UISprites.Circle, Color.white, wheelSize * 0.2f);
        UIFactory.Place(hub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, hub.rectTransform.sizeDelta);
        Image star = UIFactory.Icon("Star", hub.rectTransform, UISprites.Star, theme.Gold, wheelSize * 0.14f);
        UIFactory.Place(star.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, star.rectTransform.sizeDelta);

        // Pointer at the top, pointing down into the wheel.
        Image pointer = UIFactory.Icon("Pointer", rim.rectTransform, UISprites.Play, theme.Danger, 80f);
        UIFactory.Place(pointer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), pointer.rectTransform.sizeDelta);
        pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);

        wheelMessage = UIFactory.Text("Message", face, "", theme.BodySize, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(wheelMessage.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(780f, 70f));

        wheelButton = UIFactory.Button("Spin", face, "Spin!", ButtonStyle.Primary, UISprites.Play);
        UIFactory.Place((RectTransform)wheelButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(520f, theme.ButtonHeight));
        wheelButton.onClick.AddListener(OnSpinButton);

        UIFactory.CloseButton(card, () => { if (!spinning) overlay.Hide(); });
        overlay.HideInstant();
        return overlay;
    }

    private void OpenWheel()
    {
        wheelMessage.text = "";
        RefreshWheelButton();
        wheelPopup.Show();
    }

    private void RefreshWheelButton()
    {
        if (extras.FreeSpinReady)
        {
            UIFactory.SetLabel(wheelButton, "Free spin!");
            UIFactory.Paint(wheelButton, ButtonStyle.Primary);
            UIFactory.SetInteractable(wheelButton, !spinning);
        }
        else if (extras.AdSpinReady)
        {
            UIFactory.SetLabel(wheelButton, "Spin again (ad)");
            UIFactory.Paint(wheelButton, ButtonStyle.Purple);
            UIFactory.SetInteractable(wheelButton, !spinning);
        }
        else
        {
            UIFactory.SetLabel(wheelButton, "Come back tomorrow");
            UIFactory.SetInteractable(wheelButton, false);
        }
    }

    private void OnSpinButton()
    {
        if (spinning) return;
        if (extras.FreeSpinReady) StartCoroutine(SpinWheel(false));
        else if (extras.AdSpinReady)
        {
            // The second spin is a reward: only after the mock ad has finished (always optional).
            MockAdPanel ad = MockAdPanel.Create(transform);
            ad.Play(() => StartCoroutine(SpinWheel(true)));
        }
    }

    /// <summary>
    /// The prize is chosen first (Extras.Spin pays it), then the wheel turns several times
    /// and slows down so the pointer stops in the middle of that prize's slice.
    /// </summary>
    private IEnumerator SpinWheel(bool withAd)
    {
        int index = extras.Spin(withAd);
        if (index < 0) yield break;
        spinning = true;
        RefreshWheelButton();
        ExtrasConfig x = extras.Config;
        float slice = 360f / x.WheelPrizes.Count;
        float start = wheel.localEulerAngles.z % 360f;
        // Turning the wheel by +a degrees brings the slice at a° (clockwise from the top) under the pointer.
        float jitter = Random.Range(-0.3f, 0.3f) * slice;
        float end = 360f * x.SpinTurns + (index + 0.5f) * slice + jitter;
        float t = 0f, lastTick = start;
        while (t < x.SpinTime)
        {
            t += Time.unscaledDeltaTime;
            float z = Mathf.Lerp(start, end, UITween.EaseOutCubic(Mathf.Clamp01(t / x.SpinTime)));
            wheel.localRotation = Quaternion.Euler(0f, 0f, z);
            if (z - lastTick >= slice) // a tick each time a slice passes the pointer
            {
                lastTick = z;
                AudioManager.Instance.PlaySliderTick();
            }
            yield return null;
        }
        spinning = false;
        ExtrasConfig.WheelPrize prize = x.WheelPrizes[index];
        wheelMessage.text = prize.coins > 0 && prize.blessings > 0 ? $"You won {prize.coins} coins and {prize.blessings} Blessings!"
            : prize.blessings > 0 ? $"You won {prize.blessings} free Blessing{(prize.blessings > 1 ? "s" : "")}!"
            : $"You won {prize.coins} coins!";
        StartCoroutine(UITween.Punch(wheelMessage.transform, 0.25f, 0.3f));
        AudioManager.Instance.PlayUnlock();
        RefreshWheelButton();
        RefreshCounters();
    }

    // =====================================================================
    // Sticker Book and Recipe Book (list screens)
    // =====================================================================

    private UIPanel BuildListScreen(string name, string title, Sprite background, out RectTransform list, out TextMeshProUGUI summary)
    {
        UIPanel panel = Screen(name, background, listVeil, out RectTransform root);
        Header(root, title);
        summary = UIFactory.Text("Summary", root, "", theme.BodySize * 0.9f, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(summary.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 50f));
        UIFactory.Outline(summary, Color.white, 0.22f);
        list = ScrollList(root, name + " List", 210f);
        return panel;
    }

    private void FillStickers()
    {
        ClearList(stickerList);
        int done = 0;
        var stickers = extras.Config.Stickers;
        foreach (ExtrasConfig.Sticker s in stickers)
        {
            if (extras.IsDone(s)) done++;
            StickerCard(s);
        }
        stickerSummary.text = $"{done} of {stickers.Count} stickers collected";
    }

    /// <summary>[sticker] [title / description / progress bar] [collect button]</summary>
    private void StickerCard(ExtrasConfig.Sticker s)
    {
        bool done = extras.IsDone(s), claimed = extras.IsClaimed(s);
        RectTransform card = UIFactory.LayoutCard<HorizontalLayoutGroup>(s.title, stickerList, new RectOffset(22, 22, 22, 22), 20f, out HorizontalLayoutGroup row);
        row.childAlignment = TextAnchor.MiddleLeft;

        RectTransform pictureSlot = UIFactory.Rect("Sticker", card);
        UIFactory.Size(pictureSlot, 120f, 120f, 0f, 120f).minHeight = 120f;
        Image circle = UIFactory.Icon("Circle", pictureSlot, UISprites.Circle, done ? Color.Lerp(theme.Gold, Color.white, 0.45f) : theme.Track, 120f);
        UIFactory.Stretch(circle.rectTransform);
        Image star = UIFactory.Icon("Star", circle.rectTransform, UISprites.Star, done ? theme.Gold : theme.Locked, 80f);
        UIFactory.Place(star.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, star.rectTransform.sizeDelta);

        RectTransform texts = Column("Text", card, 1f);
        TextMeshProUGUI title = UIFactory.Text("Title", texts, s.title, theme.HeadingSize * 0.75f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;
        UIFactory.Size(title, -1f, theme.HeadingSize);
        WrappedText("Description", texts, s.description, theme.SmallSize * 0.85f, theme.InkSoft, false);
        Image fill = UIFactory.Bar("Progress", texts, done ? theme.Secondary : theme.Primary, out RectTransform bar);
        UIFactory.Size(bar, -1f, 22f);
        UIFactory.SetBar(fill, (float)extras.Progress(s) / s.target);
        TextMeshProUGUI count = UIFactory.Text("Count", texts, $"{extras.Progress(s)}/{s.target}", theme.SmallSize * 0.75f, theme.InkSoft, TextAlignmentOptions.TopLeft, true);
        UIFactory.Size(count, -1f, theme.SmallSize);

        RectTransform side = Column("Reward", card, 0f);
        UIFactory.Size(side, 210f, -1f, 0f, 170f);
        Button collect = UIFactory.Button("Collect", side, claimed ? "Done" : s.coins.ToString(),
            claimed ? ButtonStyle.Light : done ? ButtonStyle.Gold : ButtonStyle.Light, claimed ? UISprites.Check : UISprites.Coin, theme.BodySize);
        UIFactory.Size(collect, -1f, 100f);
        if (!claimed && collect.transform.Find("Face/Icon") is Transform coinIcon) coinIcon.GetComponent<Image>().color = Color.white;
        UIFactory.SetInteractable(collect, done && !claimed);
        collect.onClick.AddListener(() =>
        {
            if (!extras.ClaimSticker(s)) return;
            AudioManager.Instance.PlayBuy();
            RefreshCounters();
            FillStickers();
        });
    }

    /// <summary>A vertical layout column inside a card ('flexible' 1 = takes the free width).</summary>
    private static RectTransform Column(string name, Transform card, float flexible)
    {
        RectTransform column = UIFactory.Rect(name, card);
        UIFactory.Size(column, flexible > 0f ? 0f : -1f, -1f, flexible, 0f);
        VerticalLayoutGroup v = column.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return column;
    }

    /// <summary>Every food type used in any level, in the order the levels introduce them.</summary>
    private List<IngredientType> AllFoods()
    {
        var foods = new List<IngredientType>();
        for (int i = 0; i < game.LevelCount; i++)
        {
            PuzzleLevel level = game.GetLevel(i);
            if (level == null) continue;
            foreach (IngredientType t in level.Orders)
                if (t != null && !foods.Contains(t)) foods.Add(t);
        }
        return foods;
    }

    private void FillRecipes()
    {
        ClearList(recipeList);
        foreach (IngredientType food in AllFoods()) RecipeCard(food);
    }

    /// <summary>
    /// One recipe page: the food's picture, its recipe and story once discovered (serve one
    /// to discover it), and up to three stars for serving 10, 50 and 150 of it.
    /// </summary>
    private void RecipeCard(IngredientType food)
    {
        string foodName = food.DisplayName;
        int served = extras.Served(foodName);
        bool found = served > 0;
        ExtrasConfig.Recipe recipe = extras.Config.RecipeFor(foodName);

        RectTransform card = UIFactory.LayoutCard<HorizontalLayoutGroup>(foodName, recipeList, new RectOffset(22, 22, 22, 22), 20f, out HorizontalLayoutGroup row);
        row.childAlignment = TextAnchor.MiddleLeft;

        RectTransform pictureSlot = UIFactory.Rect("Picture", card);
        UIFactory.Size(pictureSlot, 140f, 140f, 0f, 140f).minHeight = 140f;
        Image circle = UIFactory.Icon("Circle", pictureSlot, UISprites.Circle, found ? Color.Lerp(food.Color, Color.white, 0.6f) : theme.Track, 140f);
        UIFactory.Stretch(circle.rectTransform);
        Sprite picture = found ? ModelIcons.Ingredient(food, ingredientMaterial) : null;
        Image icon = UIFactory.Icon("Food", circle.rectTransform, picture != null ? picture : UISprites.Lock, found ? Color.white : theme.InkSoft, found ? 120f : 60f);
        UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, icon.rectTransform.sizeDelta);

        RectTransform texts = Column("Text", card, 1f);
        string title = found ? (recipe != null ? recipe.title : foodName) : "Mystery recipe";
        TextMeshProUGUI t = UIFactory.Text("Title", texts, title, theme.HeadingSize * 0.75f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.enableAutoSizing = true;
        t.fontSizeMin = theme.HeadingSize * 0.5f;
        t.fontSizeMax = theme.HeadingSize * 0.75f;
        UIFactory.Size(t, -1f, theme.HeadingSize);
        string story = found ? (recipe != null ? recipe.story : $"A pantry classic made with {foodName}.")
                             : $"Serve one {foodName} to discover this page.";
        WrappedText("Story", texts, story, theme.SmallSize * 0.85f, theme.InkSoft, false);

        // Stars row + "Served 23 · next star at 50"
        RectTransform starsRow = UIFactory.Rect("Stars", texts);
        UIFactory.Size(starsRow, -1f, 44f);
        HorizontalLayoutGroup h = starsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        int stars = extras.RecipeStars(foodName);
        for (int i = 0; i < extras.Config.RecipeMilestones.Count; i++)
        {
            Image s = UIFactory.Icon($"Star {i + 1}", starsRow, UISprites.Star, i < stars ? theme.Gold : theme.Track, 40f);
            UIFactory.Size(s, 40f, 40f, 0f, 40f);
        }
        int next = extras.NextMilestone(foodName);
        TextMeshProUGUI info = UIFactory.Text("Info", starsRow, next > 0 ? $"Served {served} · next star at {next}" : $"Served {served} · all stars!",
            theme.SmallSize * 0.8f, theme.InkSoft, TextAlignmentOptions.MidlineLeft, true);
        info.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(info, -1f, 40f, 1f);
    }

    // =====================================================================
    // Pixie Garden
    // =====================================================================

    private UIPanel BuildGarden()
    {
        UIPanel panel = Screen("Garden", menuBackground, listVeil, out RectTransform root);
        Header(root, "Pixie Garden");
        gardenSummary = UIFactory.Text("Summary", root, "", theme.BodySize * 0.85f, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(gardenSummary.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(960f, 90f));
        gardenSummary.enableAutoSizing = true;
        gardenSummary.fontSizeMin = theme.SmallSize * 0.7f;
        gardenSummary.fontSizeMax = theme.BodySize * 0.85f;
        UIFactory.Outline(gardenSummary, Color.white, 0.22f);

        RectTransform list = ScrollList(root, "Garden List", 250f);
        gardenGrid = UIFactory.Rect("Grid", list);
        GridLayoutGroup grid = gardenGrid.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = gardenCardSize;
        grid.spacing = new Vector2(22f, 26f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = gardenColumns;
        grid.childAlignment = TextAnchor.UpperCenter;
        return panel;
    }

    private void FillGarden()
    {
        ClearList(gardenGrid);
        ExtrasConfig x = extras.Config;
        foreach (ExtrasConfig.GardenItem item in x.Garden) GardenCard(item);
        gardenSummary.text = $"Planted {extras.PlantCount}/{x.Garden.Count} · every win pays <b>+{extras.GardenBonus}</b> garden coins\n" +
                             $"<size=80%>Each plant adds +{x.GardenCoinsPerPlant} coins to every level you win.</size>";
    }

    /// <summary>A garden card: a picture of the model, its name, and its price or "Planted".</summary>
    private void GardenCard(ExtrasConfig.GardenItem item)
    {
        bool planted = extras.Planted(item);
        (RectTransform card, RectTransform face) = UIFactory.PanelCard(item.name, gardenGrid);
        CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = planted ? 1f : 0.92f;

        Image circle = UIFactory.Icon("Circle", face, UISprites.Circle, planted ? Color.Lerp(theme.Secondary, Color.white, 0.6f) : theme.Track, 200f);
        UIFactory.Place(circle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), circle.rectTransform.sizeDelta);
        Sprite picture = item.model != null ? ModelIcons.Prop(item.model) : null;
        Image pic = UIFactory.Icon("Picture", circle.rectTransform, picture != null ? picture : UISprites.Wing,
            picture != null ? Color.white : theme.Secondary, picture != null ? 190f : 110f);
        UIFactory.Place(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, pic.rectTransform.sizeDelta);
        if (!planted && picture != null) pic.color = new Color(1f, 1f, 1f, 0.55f); // a faded preview until planted

        TextMeshProUGUI name = UIFactory.Text("Name", face, item.name, theme.BodySize * 0.85f, theme.Ink, TextAlignmentOptions.Center, true);
        UIFactory.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -226f), new Vector2(gardenCardSize.x - 20f, 48f));
        name.enableAutoSizing = true;
        name.fontSizeMin = theme.SmallSize * 0.6f;
        name.fontSizeMax = theme.BodySize * 0.85f;

        Button buy = UIFactory.Button("Plant", face, planted ? "Planted" : item.cost.ToString(),
            planted ? ButtonStyle.Light : ButtonStyle.Gold, planted ? UISprites.Check : UISprites.Coin, theme.BodySize * 0.85f);
        UIFactory.Place((RectTransform)buy.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(gardenCardSize.x - 50f, 88f));
        if (!planted && buy.transform.Find("Face/Icon") is Transform coinIcon) coinIcon.GetComponent<Image>().color = Color.white;
        UIFactory.SetInteractable(buy, !planted);
        if (!planted && game.Coins < item.cost) buy.GetComponent<CanvasGroup>().alpha = 0.6f;
        buy.onClick.AddListener(() =>
        {
            if (extras.Plant(item))
            {
                AudioManager.Instance.PlayBuy();
                FillGarden();
            }
            else AudioManager.Instance.PlayError();
        });
    }

    // =====================================================================
    // Looks (a tab in the shop)
    // =====================================================================

    private void FillLooks()
    {
        foreach (ExtrasConfig.Look look in extras.Config.Looks) LookCard(look);
    }

    /// <summary>[colour swatch] [name / what it changes] [buy, wear or worn]</summary>
    private void LookCard(ExtrasConfig.Look look)
    {
        bool owned = extras.OwnsLook(look), worn = extras.IsWorn(look);
        bool ribbon = look.slot == ExtrasConfig.LookSlot.Ribbon;
        RectTransform card = UIFactory.LayoutCard<HorizontalLayoutGroup>(look.name, shopList, new RectOffset(22, 22, 22, 22), 20f, out HorizontalLayoutGroup row);
        row.childAlignment = TextAnchor.MiddleLeft;

        RectTransform swatchSlot = UIFactory.Rect("Swatch", card);
        UIFactory.Size(swatchSlot, shopPictureSize, shopPictureSize, 0f, shopPictureSize).minHeight = shopPictureSize;
        Image swatch = UIFactory.Icon("Colour", swatchSlot, UISprites.Circle, look.color, shopPictureSize);
        UIFactory.Stretch(swatch.rectTransform);
        Image icon = UIFactory.Icon("Icon", swatch.rectTransform, ribbon ? UISprites.Loop : UISprites.Hat, Color.white, shopPictureSize * 0.55f);
        UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, icon.rectTransform.sizeDelta);

        RectTransform texts = Column("Text", card, 1f);
        TextMeshProUGUI name = UIFactory.Text("Name", texts, look.name, theme.HeadingSize * 0.8f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.enableAutoSizing = true;
        name.fontSizeMin = theme.HeadingSize * 0.5f;
        name.fontSizeMax = theme.HeadingSize * 0.8f;
        name.overflowMode = TextOverflowModes.Ellipsis;
        UIFactory.Size(name, -1f, theme.HeadingSize * 1.1f);
        WrappedText("What", texts, ribbon ? "A new colour for the ribbon loop." : "A new gown colour for Queen Mirabel.",
            theme.SmallSize * 0.85f, theme.InkSoft, false);
        WrappedText("Note", texts, "Looks only: no power, just pretty.", theme.SmallSize * 0.75f, theme.InkSoft, false);

        RectTransform side = Column("Price", card, 0f);
        UIFactory.Size(side, shopPriceWidth, -1f, 0f, shopPriceWidth * 0.8f);
        string label = !owned ? look.cost.ToString() : worn ? "Worn" : "Wear";
        ButtonStyle style = !owned ? ButtonStyle.Gold : worn ? ButtonStyle.Primary : ButtonStyle.Secondary;
        Button b = UIFactory.Button("Buy", side, label, style, !owned ? UISprites.Coin : worn ? UISprites.Check : UISprites.Sparkle, theme.BodySize);
        UIFactory.Size(b, -1f, 100f);
        if (!owned && b.transform.Find("Face/Icon") is Transform coinIcon) coinIcon.GetComponent<Image>().color = Color.white;
        if (!owned && game.Coins < look.cost) b.GetComponent<CanvasGroup>().alpha = 0.6f;
        b.onClick.AddListener(() =>
        {
            if (!owned)
            {
                if (extras.BuyLook(look)) AudioManager.Instance.PlayBuy();
                else { AudioManager.Instance.PlayError(); return; }
            }
            else extras.WearLook(look, !worn); // tapping "Worn" takes it off again
            FillShop();
        });
    }

    // =====================================================================
    // Level Select: Rush Hour and the weekly event
    // =====================================================================

    /// <summary>The two special cards at the top of Level Select.</summary>
    private void ModeCards()
    {
        ExtrasConfig x = extras.Config;
        string rushInfo = game.RushBest > 0 ? $"Best: {game.RushBest} bowls · {x.RushCoinsPerBowl} coins per bowl"
                                            : $"Endless orders, faster ribbon · {x.RushCoinsPerBowl} coins per bowl";
        ModeCard("Rush Hour", rushInfo, new Color(0.96f, 0.45f, 0.35f), UISprites.Clock,
            game.RushUnlocked, $"Clear {x.RushUnlockAfter} levels to open", game.PlayRush);

        if (x.WeeklyTwists.Count == 0) return;
        ExtrasConfig.WeeklyTwist twist = game.WeeklyTwist;
        PuzzleLevel level = game.GetLevel(game.WeeklyLevel);
        string info = game.WeeklyDone
            ? $"Done this week! Play again for fun · {(level != null ? level.LevelName : "")}"
            : $"{twist.rule} · {(level != null ? level.LevelName : "")} · +{x.WeeklyBonusCoins} bonus";
        ModeCard($"Weekly: {twist.title}", info, twist.color, UISprites.Sparkle,
            game.WeeklyUnlocked, $"Clear {x.WeeklyUnlockAfter} levels to open", game.PlayWeekly);
    }

    private void ModeCard(string title, string info, Color color, Sprite icon, bool unlocked, string lockText, UnityEngine.Events.UnityAction play)
    {
        (RectTransform card, RectTransform face) = UIFactory.PanelCard(title, levelList);
        card.gameObject.AddComponent<LayoutElement>().preferredHeight = 190f;
        card.gameObject.AddComponent<CanvasGroup>().alpha = unlocked ? 1f : 0.6f;

        Image circle = UIFactory.Icon("Badge", face, UISprites.Circle, unlocked ? color : theme.Locked, 130f);
        UIFactory.Place(circle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), circle.rectTransform.sizeDelta);
        Image pic = UIFactory.Icon("Icon", circle.rectTransform, icon, Color.white, 76f);
        UIFactory.Place(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, pic.rectTransform.sizeDelta);

        // Text between the badge and the play button, stretched so it never runs under either.
        TextMeshProUGUI name = UIFactory.Text("Name", face, title, theme.HeadingSize * 0.9f, theme.Ink, TextAlignmentOptions.TopLeft, true);
        StretchBetween(name.rectTransform, 190f, 180f, -28f, 56f);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.enableAutoSizing = true;
        name.fontSizeMin = theme.HeadingSize * 0.5f;
        name.fontSizeMax = theme.HeadingSize * 0.9f;
        name.overflowMode = TextOverflowModes.Ellipsis;
        TextMeshProUGUI detail = UIFactory.Text("Info", face, unlocked ? info : lockText, theme.SmallSize * 0.85f, theme.InkSoft, TextAlignmentOptions.TopLeft, false);
        StretchBetween(detail.rectTransform, 190f, 180f, -90f, 80f);
        detail.enableAutoSizing = true;
        detail.fontSizeMin = theme.SmallSize * 0.6f;
        detail.fontSizeMax = theme.SmallSize * 0.85f;

        if (unlocked)
        {
            Button b = UIFactory.Button("Play", face, "", ButtonStyle.Primary, UISprites.Play, 44f);
            UIFactory.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(130f, 130f));
            b.onClick.AddListener(play);
        }
        else
        {
            Image lockIcon = UIFactory.Icon("Locked", face, UISprites.Lock, theme.InkSoft, 70f);
            UIFactory.Place(lockIcon.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-58f, 0f), lockIcon.rectTransform.sizeDelta);
        }
    }

    /// <summary>Stretches a text across the card from 'left' to 'right' px from the edges, at 'top' (height h).</summary>
    private static void StretchBetween(RectTransform rt, float left, float right, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, top - height);
        rt.offsetMax = new Vector2(-right, top);
    }
}
