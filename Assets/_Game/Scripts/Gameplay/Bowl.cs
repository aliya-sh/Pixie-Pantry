using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A recipe bowl on the counter. It wants one IngredientType at a time (its order).
/// The conveyor asks TryAccept() when food passes; matching food hops in. When
/// bowlSize pieces have LANDED, the bowl is served and takes the next order.
/// </summary>
public class Bowl : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The visible bowl (model or cylinder). It gets tinted and popped.")]
    [SerializeField] private Transform body;
    [Tooltip("Where food lands, just above the body.")]
    [SerializeField] private Transform receivePoint;
    [SerializeField] private TMP_Text label;

    [Header("Look")]
    [Tooltip("Colour of a bowl with no orders left.")]
    [SerializeField] private Color closedColor = new Color(0.55f, 0.55f, 0.55f);
    [Tooltip("How strongly the bowl takes the colour of its order (0-1).")]
    [SerializeField, Range(0f, 1f)] private float orderTint = 0.8f;
    [Tooltip("Landed food sits in a ring of this radius.")]
    [SerializeField, Min(0f)] private float ringRadius = 0.3f;
    [SerializeField] private float landPop = 0.12f;
    [SerializeField, Min(0.01f)] private float popTime = 0.2f;
    [Tooltip("Size of each 'look at me' pulse at the start of a level with fewer bowls.")]
    [SerializeField] private float pulseAmount = 0.3f;
    [SerializeField, Min(0.01f)] private float pulseTime = 0.35f;
    [SerializeField, Min(0f)] private float pulseGap = 0.15f;

    [Header("Physics catch")]
    [Tooltip("Radius of the trigger zone at the receive point that catches food (world units).")]
    [SerializeField, Min(0.01f)] private float catchRadius = 0.2f;

    [Header("Timing")]
    [Tooltip("Pause after the last piece lands, so the player sees a full bowl.")]
    [SerializeField, Min(0f)] private float serveDelay = 0.25f;

    private OrderQueue orders;
    private TintSet tint;
    private Vector3 bodyBaseScale;
    private bool serving;
    private Coroutine popRoutine;
    private readonly List<Ingredient> contents = new List<Ingredient>();
    // Food that was accepted and is still in the air. Only these may land, so food
    // passing near the zone by chance is ignored.
    private readonly HashSet<Ingredient> incoming = new HashSet<Ingredient>();

    /// <summary>Where this bowl sits along the loop (set by GameplayManager).</summary>
    public float ServeDistance { get; set; }
    public Transform ReceivePoint => receivePoint;
    public IngredientType Order { get; private set; }
    public int Accepted { get; private set; } // counted when food starts its hop
    public int Landed { get; private set; }   // counted when it arrives
    public bool IsClosed { get; private set; }
    /// <summary>Open = has an order and isn't in the middle of being served.</summary>
    public bool IsOpen => !IsClosed && !serving;

    /// <summary>Gives the bowl the shared order list and takes the first order.</summary>
    public void Setup(OrderQueue orders)
    {
        this.orders = orders;
        bodyBaseScale = body.localScale;
        tint = new TintSet(body.gameObject);
        // Physics: a trigger zone on the landing point. Food lands when it touches it.
        TriggerCatcher.Add(receivePoint.gameObject, catchRadius).Caught += OnCaught;
        TakeNextOrder();
    }

    private void TakeNextOrder()
    {
        Accepted = 0;
        Landed = 0;
        if (orders.TryNext(out IngredientType next))
        {
            Order = next;
            IsClosed = false;
            tint.LerpTo(next.Color, orderTint);
        }
        else
        {
            Order = null;
            IsClosed = true;
            tint.LerpTo(closedColor, 1f);
        }
        UpdateLabel();
    }

    /// <summary>
    /// Called by the conveyor as food passes. Accepts only the same IngredientType
    /// (reference compare of the assets), only while open and not yet full.
    /// </summary>
    public bool TryAccept(Ingredient item)
    {
        if (!IsOpen || item.Type != Order || Accepted >= orders.BowlSize) return false;

        Accepted++;
        incoming.Add(item);
        GameEvents.RaiseIngredientServed(item, this);
        if (Accepted >= orders.BowlSize)
        {
            serving = true; // closed to new food until it is served
            StartCoroutine(ServeWhenLanded());
        }
        return true;
    }

    /// <summary>OnTriggerEnter of the catch zone: food we are waiting for has arrived.</summary>
    private void OnCaught(Ingredient item)
    {
        if (!incoming.Contains(item)) return; // not ours (or already landed)
        item.Caught(); // stop its hop where it is
        Land(item);
    }

    /// <summary>
    /// The food has arrived: keep it in the bowl, arranged in a ring. Normally the trigger
    /// zone calls this; the end of the hop also calls it as a safety net, so food can never
    /// get stuck in the air. 'incoming' makes sure each piece lands only once.
    /// </summary>
    public void Land(Ingredient item)
    {
        if (item == null || !incoming.Remove(item)) return;
        float angle = Landed * Mathf.PI * 2f / orders.BowlSize;
        Landed++;
        contents.Add(item);
        item.transform.SetParent(transform, true);
        item.transform.localPosition = receivePoint.localPosition +
            new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ringRadius;
        UpdateLabel();

        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(Juice.Pop(body, bodyBaseScale, landPop, popTime));
    }

    /// <summary>
    /// Pulses the bowl a few times to draw the eye (playtest: a player missed that only
    /// two bowls were open). Uses the same coroutine slot as the landing pop, so the two
    /// never fight over the bowl's scale.
    /// </summary>
    public void Pulse(int times)
    {
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(PulseRoutine(times));
    }

    private IEnumerator PulseRoutine(int times)
    {
        for (int i = 0; i < times; i++)
        {
            yield return Juice.Pop(body, bodyBaseScale, pulseAmount, pulseTime);
            yield return new WaitForSeconds(pulseGap);
        }
    }

    private IEnumerator ServeWhenLanded()
    {
        // Wait for every piece to arrive, not just to be accepted (they are still flying).
        yield return new WaitUntil(() => Landed >= orders.BowlSize);
        yield return new WaitForSeconds(serveDelay);

        foreach (Ingredient item in contents)
            if (item != null) Destroy(item.gameObject);
        contents.Clear();

        TakeNextOrder();
        serving = false;
        // Raised LAST: the win check reads the bowls, so they must already show the new state.
        GameEvents.RaiseBowlServed(this);
    }

    private void UpdateLabel()
    {
        if (label == null) return;
        // Rich text: the count is bold because it's what the player checks most.
        label.text = IsClosed ? "<b>Done</b>" : $"{Order.DisplayName}\n<b>{Landed}/{orders.BowlSize}</b>";
    }
}
