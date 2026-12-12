using TMPro;
using UnityEngine;

/// <summary>
/// Where wilted food goes (the Freshness twist). It counts what it receives and tells
/// everyone through GameEvents; GameplayManager decides when that means "lose".
/// The pot is hidden in levels without Freshness.
/// </summary>
public class CompostPot : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform body;
    [Tooltip("Where wilted food lands.")]
    [SerializeField] private Transform receivePoint;
    [SerializeField] private TMP_Text label;

    [Header("Physics catch")]
    [Tooltip("Radius of the trigger zone that catches wilted food (world units).")]
    [SerializeField, Min(0.01f)] private float catchRadius = 0.25f;

    [Header("Feedback")]
    [SerializeField] private float receivePop = 0.2f;
    [SerializeField, Min(0.01f)] private float popTime = 0.25f;

    private int limit;
    private int maxLaps;     // shown on the label: "Wilts after 3 laps"
    private float hopTime;
    private float hopHeight;
    private Vector3 bodyBaseScale;
    private Coroutine popRoutine;
    private TriggerCatcher catcher;
    // Wilted food on its way to the pot; each one is swallowed once.
    private readonly System.Collections.Generic.HashSet<Ingredient> incoming =
        new System.Collections.Generic.HashSet<Ingredient>();

    public int Count { get; private set; }

    public void Setup(int limit, bool freshnessOn, float hopTime, float hopHeight, int maxLaps = 0)
    {
        this.limit = limit;
        this.maxLaps = maxLaps;
        this.hopTime = hopTime;
        this.hopHeight = hopHeight;
        bodyBaseScale = body.localScale;
        if (catcher == null) // physics: food is swallowed when it touches this trigger zone
        {
            catcher = TriggerCatcher.Add(receivePoint.gameObject, catchRadius);
            catcher.Caught += OnCaught;
        }
        Count = 0;
        UpdateLabel();
        gameObject.SetActive(freshnessOn); // no Freshness = no pot on screen
        GameEvents.RaiseCompostChanged(Count, limit);
    }

    /// <summary>Takes a wilted ingredient that just left the loop.</summary>
    public void Receive(Ingredient item)
    {
        Count++;
        item.ShowWilted();
        UpdateLabel();
        GameEvents.RaiseIngredientWilted(item);
        GameEvents.RaiseCompostChanged(Count, limit);

        // 'item' is a parameter that is never changed, so the lambda can safely use it.
        // The end of the hop is only a safety net: normally the trigger zone catches it first.
        incoming.Add(item);
        item.HopTo(receivePoint.position, hopTime, hopHeight, () => Swallow(item));
    }

    /// <summary>OnTriggerEnter of the catch zone.</summary>
    private void OnCaught(Ingredient item)
    {
        if (!incoming.Contains(item)) return;
        item.Caught();
        Swallow(item);
    }

    private void Swallow(Ingredient item)
    {
        if (item == null || !incoming.Remove(item)) return; // already swallowed
        Destroy(item.gameObject);
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(Juice.Pop(body, bodyBaseScale, receivePop, popTime));
    }

    private void UpdateLabel()
    {
        if (label == null) return;
        // Bold count on top, the Freshness rule underneath in smaller, softer text.
        string rule = maxLaps > 0 ? $"\n<size=70%><color=#{ColorUtility.ToHtmlStringRGB(UITheme.Active.InkSoft)}>Wilts after {maxLaps} laps</color></size>" : "";
        label.text = $"<b>Compost {Count}/{limit}</b>{rule}";
    }
}
