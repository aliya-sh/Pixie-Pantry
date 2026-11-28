using UnityEngine;

/// <summary>
/// Placeholder so LoopConveyor compiles in step A3-2. It never accepts anything.
/// The real Bowl script replaces this file in step A3-4.
/// </summary>
public class Bowl : MonoBehaviour
{
    public float ServeDistance { get; set; }
    public Transform ReceivePoint => transform;
    public bool TryAccept(Ingredient item) => false;
    public void Land(Ingredient item) { }
}
