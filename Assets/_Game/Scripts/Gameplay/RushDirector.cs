using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rush Hour's "kitchen": it invents new orders and new crates forever. A plain C# class
/// (no position, no Update): the GameplayManager asks it for the next order, the next
/// crate and the belt speed.
///
/// Fairness rule: every order adds exactly bowlSize pieces of its food to a supply list,
/// and crates are filled only from that supply. So the crates always hold what the orders
/// need, just like a hand-made level that passes Validate, only without an end.
/// </summary>
public class RushDirector
{
    private readonly List<IngredientType> types;
    private readonly int bowlSize;
    private readonly int crateSize;
    private readonly float startSpeed, speedPerMinute, maxSpeed;
    private readonly Queue<IngredientType> planned = new Queue<IngredientType>(); // orders made, not yet shown
    private readonly List<IngredientType> supply = new List<IngredientType>();    // food owed to the crates
    private IngredientType lastOrder;
    private int sameInARow;

    public RushDirector(List<IngredientType> types, int bowlSize, int crateSize,
        float startSpeed, float speedPerMinute, float maxSpeed)
    {
        this.types = types;
        this.bowlSize = bowlSize;
        this.crateSize = crateSize;
        this.startSpeed = startSpeed;
        this.speedPerMinute = speedPerMinute;
        this.maxSpeed = maxSpeed;
    }

    /// <summary>The next order for the OrderQueue (one planned earlier, or a new one).</summary>
    public IngredientType NextOrder() => planned.Count > 0 ? planned.Dequeue() : Plan();

    /// <summary>The food for one new crate, taken from the supply the orders created.</summary>
    public List<IngredientType> NextCrate()
    {
        while (supply.Count < crateSize) planned.Enqueue(Plan()); // plan ahead so crates are never short
        var crate = new List<IngredientType>();
        for (int i = 0; i < crateSize; i++)
        {
            // Mostly in order, with a little shuffle: pick from the first few pieces owed.
            int pick = Random.Range(0, Mathf.Min(supply.Count, bowlSize + 2));
            crate.Add(supply[pick]);
            supply.RemoveAt(pick);
        }
        return crate;
    }

    /// <summary>Belt speed after 'seconds' of play: a little faster every minute, up to a limit.</summary>
    public float SpeedAt(float seconds) => Mathf.Min(maxSpeed, startSpeed + speedPerMinute * seconds / 60f);

    /// <summary>Makes a new order (never three of the same food in a row) and owes its food to the crates.</summary>
    private IngredientType Plan()
    {
        IngredientType type = types[Random.Range(0, types.Count)];
        if (type == lastOrder && sameInARow >= 2 && types.Count > 1)
            type = types[(types.IndexOf(type) + 1 + Random.Range(0, types.Count - 1)) % types.Count];
        sameInARow = type == lastOrder ? sameInARow + 1 : 1;
        lastOrder = type;
        for (int i = 0; i < bowlSize; i++) supply.Add(type);
        return type;
    }
}
