using System.Collections.Generic;

/// <summary>
/// The list of recipe orders still to cook, shared by all bowls. A plain C# class
/// (not a MonoBehaviour) because it has no position, no Update and nothing to show.
/// </summary>
public class OrderQueue
{
    private readonly Queue<IngredientType> queue;

    /// <summary>How many ingredients fill one bowl.</summary>
    public int BowlSize { get; }

    /// <summary>Orders not yet taken by a bowl.</summary>
    public int Remaining => queue.Count;

    public OrderQueue(IEnumerable<IngredientType> orders, int bowlSize)
    {
        queue = new Queue<IngredientType>(orders);
        BowlSize = bowlSize;
    }

    /// <summary>
    /// Rush Hour: called whenever the queue runs short, so it never empties. It returns the
    /// next new order. Null (normal levels) = the queue simply runs out.
    /// </summary>
    public System.Func<IngredientType> Refill { get; set; }

    /// <summary>Rush Hour keeps at least this many orders waiting (for the HUD preview).</summary>
    public int RefillKeep { get; set; } = 3;

    /// <summary>Takes the next order. False when there are none left.</summary>
    public bool TryNext(out IngredientType type)
    {
        while (Refill != null && queue.Count < RefillKeep) queue.Enqueue(Refill());
        if (queue.Count == 0)
        {
            type = null;
            return false;
        }
        type = queue.Dequeue();
        return true;
    }

    /// <summary>The next n orders (for the HUD's coloured order chips).</summary>
    public List<IngredientType> Peek(int n)
    {
        var next = new List<IngredientType>();
        foreach (IngredientType type in queue)
        {
            if (next.Count >= n) break;
            next.Add(type);
        }
        return next;
    }

    /// <summary>Names of the next n orders, for the HUD ("Blueberry, Lemon").</summary>
    public string Preview(int n)
    {
        var names = new List<string>();
        foreach (IngredientType type in queue)
        {
            if (names.Count >= n) break;
            names.Add(type.DisplayName);
        }
        return string.Join(", ", names);
    }
}
