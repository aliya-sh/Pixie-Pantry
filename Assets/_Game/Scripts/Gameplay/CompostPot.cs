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
    [SerializeField] private TextMesh label;

    [Header("Feedback")]
    [SerializeField] private float receivePop = 0.2f;
    [SerializeField, Min(0.01f)] private float popTime = 0.25f;

    private int limit;
    private float hopTime;
    private float hopHeight;
    private Vector3 bodyBaseScale;
    private Coroutine popRoutine;

    public int Count { get; private set; }

    public void Setup(int limit, bool freshnessOn, float hopTime, float hopHeight)
    {
        this.limit = limit;
        this.hopTime = hopTime;
        this.hopHeight = hopHeight;
        bodyBaseScale = body.localScale;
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
        item.HopTo(receivePoint.position, hopTime, hopHeight, () =>
        {
            Destroy(item.gameObject);
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(Juice.Pop(body, bodyBaseScale, receivePop, popTime));
        });
    }

    private void UpdateLabel()
    {
        if (label != null) label.text = $"Compost\n<b>{Count}/{limit}</b>";
    }
}
