using UnityEngine;

/// <summary>
/// Placeholder so LoopConveyor compiles in step A3-2. It just removes wilted food.
/// The real CompostPot script replaces this file in step A3-4.
/// </summary>
public class CompostPot : MonoBehaviour
{
    public void Receive(Ingredient item)
    {
        if (item != null) Destroy(item.gameObject);
    }
}
