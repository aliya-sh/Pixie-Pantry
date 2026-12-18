using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Ribbon Loop belt (the hardest mechanic).
///
/// The belt is a ring of evenly spaced SLOTS that slide along the LoopPath. Slot k sits at
/// path distance  k * spacing + beltOffset  (wrapped). Each slot holds at most one
/// ingredient, so food can never overlap. Released food waits in a queue above the
/// Drop Gate and only enters when an EMPTY slot passes the gate (distance 0).
///
/// Every frame we compare each slot's distance last frame ('before') with this frame
/// ('now'). If a bowl's serve distance lies between them, the slot just passed that bowl.
/// If now < before, the slot wrapped past 0, i.e. it passed the Drop Gate (one lap).
/// </summary>
public class LoopConveyor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LoopPath path;

    [Header("Movement")]
    [Tooltip("How fast food moves towards its slot or queue point (units/s).")]
    [SerializeField, Min(0.1f)] private float followSpeed = 14f;
    [Tooltip("Vertical gap between waiting ingredients stacked above the gate.")]
    [SerializeField, Min(0f)] private float queueSpacing = 0.5f;
    [Tooltip("Height of food above the belt.")]
    [SerializeField, Min(0f)] private float rideHeight = 0.35f;

    private Ingredient[] slots = new Ingredient[0];
    private readonly Queue<Ingredient> waiting = new Queue<Ingredient>();
    private readonly List<Bowl> bowls = new List<Bowl>();
    private CompostPot compost;

    private float spacing;      // path distance between two slots
    private float beltSpeed;
    private float beltOffset;   // how far the whole belt has moved (wrapped)
    private int maxLaps;
    private float hopTime;
    private float hopHeight;
    private bool running;

    public int Capacity => slots.Length;
    public int OnLoop { get; private set; }
    public int Waiting => waiting.Count;
    public int Used => OnLoop + Waiting;
    public int FreeSlots => Capacity - Used;
    public bool IsFull => OnLoop >= Capacity;
    public float LapTime => beltSpeed > 0f ? path.Length / beltSpeed : 0f;
    /// <summary>Units per second. Rush Hour raises it while playing; levels set it once in Setup.</summary>
    public float BeltSpeed
    {
        get => beltSpeed;
        set => beltSpeed = Mathf.Max(0.1f, value);
    }
    /// <summary>Seconds since food last entered or left the loop (used by the jam check).</summary>
    public float TimeSinceChange { get; private set; }
    public float FollowSpeed => followSpeed;

    /// <summary>Starts the belt for a level. activeBowls = only the open bowls.</summary>
    /// <param name="extraSlots">Woven Ribbon upgrade: slots added to the level's loop.</param>
    public void Setup(PuzzleLevel level, IList<Bowl> activeBowls, CompostPot compost,
        float hopTime, float hopHeight, int extraSlots = 0)
    {
        path.Build();
        slots = new Ingredient[level.LoopSlots + extraSlots];
        spacing = path.Length / slots.Length;
        beltSpeed = level.BeltSpeed;
        maxLaps = level.MaxLaps;
        bowls.Clear();
        bowls.AddRange(activeBowls);
        this.compost = compost;
        this.hopTime = hopTime;
        this.hopHeight = hopHeight;

        waiting.Clear();
        OnLoop = 0;
        beltOffset = 0f;
        TimeSinceChange = 0f;
        running = true;
        RaiseCount();
    }

    /// <summary>Freezes the belt (on win or lose).</summary>
    public void Stop() => running = false;

    /// <summary>Released crate contents go into the queue above the Drop Gate.</summary>
    public void Enqueue(IEnumerable<Ingredient> items)
    {
        foreach (Ingredient item in items)
        {
            item.SetQueued(QueuePoint(waiting.Count));
            waiting.Enqueue(item);
        }
        RaiseCount();
    }

    /// <summary>Queue points stack upwards above the gate, so waiting food is visible.</summary>
    private Vector3 QueuePoint(int i) =>
        path.GatePoint + Vector3.up * (rideHeight + queueSpacing * (i + 1));

    private void Update()
    {
        if (!running) return;

        float prevOffset = beltOffset;
        beltOffset = path.Wrap(beltOffset + beltSpeed * Time.deltaTime);
        TimeSinceChange += Time.deltaTime;
        bool changed = false;

        for (int k = 0; k < slots.Length; k++)
        {
            float before = path.Wrap(k * spacing + prevOffset);
            float now = path.Wrap(k * spacing + beltOffset);
            bool passedGate = now < before; // the distance wrapped back past 0
            Ingredient item = slots[k];

            // 1) Serve: did this slot just pass a bowl that wants this food?
            if (item != null)
            {
                for (int b = 0; b < bowls.Count; b++)
                {
                    Bowl bowl = bowls[b];
                    if (!Crossed(before, now, bowl.ServeDistance) || !bowl.TryAccept(item)) continue;

                    // Copy into a new local first. The lambda below captures the VARIABLE,
                    // and 'item' is set to null on the next lines, so capturing 'item'
                    // would hand null to Land() later. (A real bug we hit.)
                    Ingredient served = item;
                    slots[k] = null;
                    item = null;
                    OnLoop--;
                    TimeSinceChange = 0f;
                    changed = true;
                    served.HopTo(bowl.ReceivePoint.position, hopTime, hopHeight, () => bowl.Land(served));
                    break;
                }
            }

            // 2) Lap: passing the gate counts a lap; too many laps and the food wilts.
            if (item != null && passedGate)
            {
                item.AddLap();
                if (maxLaps > 0 && item.Laps >= maxLaps)
                {
                    slots[k] = null;
                    OnLoop--;
                    TimeSinceChange = 0f;
                    changed = true;
                    compost.Receive(item);
                    item = null;
                }
            }

            // 3) Entry: an empty slot passing the gate picks up the next waiting food.
            if (item == null && passedGate && waiting.Count > 0)
            {
                item = waiting.Dequeue();
                slots[k] = item;
                item.EnterLoop();
                OnLoop++;
                TimeSinceChange = 0f;
                changed = true;
            }

            // 4) Tell the food where its slot is now.
            if (item != null)
                item.SetTarget(path.PointAt(now) + Vector3.up * rideHeight);
        }

        // Waiting food moves down the stack as the queue empties.
        int i = 0;
        foreach (Ingredient w in waiting)
            w.SetTarget(QueuePoint(i++));

        if (changed) RaiseCount();
    }

    /// <summary>
    /// True if distance d was passed while moving from b to n this frame.
    /// If n &lt; b the slot wrapped past 0, so the passed range is (b..end] plus [0..n].
    /// </summary>
    public static bool Crossed(float b, float n, float d) =>
        n >= b ? (d > b && d <= n) : (d > b || d <= n);

    private void RaiseCount() => GameEvents.RaiseLoopCountChanged(Used, Capacity);

    // ---------- used by the upgrades (A4) ----------

    /// <summary>Queen's Blessing: takes back all food still waiting at the gate.</summary>
    public List<Ingredient> TakeWaiting()
    {
        var taken = new List<Ingredient>(waiting);
        waiting.Clear();
        RaiseCount();
        return taken;
    }

    /// <summary>
    /// Enchanted Shelf: lifts up to 'max' pieces off the loop whose type no open bowl wants,
    /// freeing their slots. The caller decides where the parked food goes.
    /// </summary>
    public List<Ingredient> ParkUnwanted(int max, System.Predicate<IngredientType> wanted)
    {
        var parked = new List<Ingredient>();
        for (int k = 0; k < slots.Length && parked.Count < max; k++)
        {
            Ingredient item = slots[k];
            if (item == null || wanted(item.Type)) continue;
            slots[k] = null;
            OnLoop--;
            parked.Add(item);
        }
        if (parked.Count > 0)
        {
            TimeSinceChange = 0f; // the loop changed, so the jam timer starts again
            RaiseCount();
        }
        return parked;
    }

    /// <summary>Pixie Helper: the piece on the loop that has ridden the most laps (or null).</summary>
    public Ingredient Stalest()
    {
        Ingredient best = null;
        foreach (Ingredient item in slots)
            if (item != null && item.Laps > 0 && (best == null || item.Laps > best.Laps)) best = item;
        return best;
    }
}
