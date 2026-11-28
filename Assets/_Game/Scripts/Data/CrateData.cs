using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The contents of one garden crate inside a level asset.
/// [Serializable] lets Unity save it inside the PuzzleLevel and show it in the Inspector.
/// </summary>
[System.Serializable]
public class CrateData
{
    [Tooltip("Ingredients in this crate, poured onto the loop in this order.")]
    [SerializeField] private List<IngredientType> ingredients = new List<IngredientType>();

    [Tooltip("Leaf-covered: the contents stay hidden until this crate reaches the front.")]
    [SerializeField] private bool covered;

    public IReadOnlyList<IngredientType> Ingredients => ingredients;
    public bool Covered => covered;

    public CrateData(List<IngredientType> ingredients, bool covered)
    {
        this.ingredients = ingredients;
        this.covered = covered;
    }
}
