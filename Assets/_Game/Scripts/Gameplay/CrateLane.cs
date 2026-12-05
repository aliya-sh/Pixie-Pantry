using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A column of crates. Row 0 (local z = 0, nearest the loop) is the front crate.
/// When the front crate is released, the others slide one row forward.
/// </summary>
public class CrateLane : MonoBehaviour
{
    [Tooltip("Distance between crate rows.")]
    [SerializeField, Min(0.1f)] private float rowGap = 1.2f;
    [Tooltip("Seconds a crate takes to slide one row forward.")]
    [SerializeField, Min(0f)] private float slideTime = 0.2f;

    private readonly List<Crate> crates = new List<Crate>();

    public Crate Front => crates.Count > 0 ? crates[0] : null;
    public int CrateCount => crates.Count;

    /// <summary>Called by GameplayManager so the numbers come from its Inspector.</summary>
    public void Setup(float rowGap, float slideTime)
    {
        this.rowGap = rowGap;
        this.slideTime = slideTime;
    }

    private Vector3 RowPosition(int row) => new Vector3(0f, 0f, row * rowGap);

    /// <summary>Adds a crate at the back. It starts in the back row so it never flies across the shelf.</summary>
    public void Add(Crate crate, bool instant)
    {
        crate.Lane = this;
        crate.transform.SetParent(transform, false);
        crate.transform.localPosition = RowPosition(crates.Count);
        crates.Add(crate);
        Layout(instant);
    }

    /// <summary>Queen's Blessing: puts a crate back at the FRONT of the lane.</summary>
    public void AddFront(Crate crate)
    {
        crate.Lane = this;
        crate.transform.SetParent(transform, false);
        crate.transform.localPosition = RowPosition(0);
        crates.Insert(0, crate);
        Layout(false);
    }

    /// <summary>Removes the (now empty) front crate and moves the rest forward.</summary>
    public void RemoveFront()
    {
        if (crates.Count == 0) return;
        Destroy(crates[0].gameObject);
        crates.RemoveAt(0);
        Layout(false);
    }

    /// <summary>Puts row i at z = i * rowGap and tells each crate whether it is at the front.</summary>
    public void Layout(bool instant)
    {
        for (int i = 0; i < crates.Count; i++)
        {
            if (instant) crates[i].transform.localPosition = RowPosition(i);
            else crates[i].SlideTo(RowPosition(i), slideTime);
            crates[i].SetFront(i == 0);
        }
    }
}
