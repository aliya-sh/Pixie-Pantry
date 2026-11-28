using UnityEngine;

/// <summary>
/// One kind of food (Strawberry, Lemon...). Bowls and ingredients compare these assets
/// by reference, so two ingredients "match" when they point at the same IngredientType.
/// </summary>
[CreateAssetMenu(fileName = "Ingredient", menuName = "Pixie Pantry/Ingredient Type")]
public class IngredientType : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Name shown on bowls and in the HUD.")]
    [SerializeField] private string displayName = "Ingredient";

    [Tooltip("Tint for the greybox shape and the bowl that wants this food.")]
    [SerializeField] private Color color = Color.white;

    [Tooltip("Greybox shape used when no model is assigned.")]
    [SerializeField] private PrimitiveType shape = PrimitiveType.Cube;

    [Header("Art (optional)")]
    [Tooltip("Low-poly model. Leave empty to use the greybox shape.")]
    [SerializeField] private GameObject modelPrefab;

    [Tooltip("Model size relative to the greybox size (models look smaller than cubes).")]
    [SerializeField, Min(0.01f)] private float modelScale = 1.25f;

    [Tooltip("Extra rotation so the model faces the top-down camera nicely.")]
    [SerializeField] private Vector3 modelRotation;

    public string DisplayName => displayName;
    public Color Color => color;
    public PrimitiveType Shape => shape;
    public GameObject ModelPrefab => modelPrefab;
    public float ModelScale => modelScale;
    public Vector3 ModelRotation => modelRotation;
}
