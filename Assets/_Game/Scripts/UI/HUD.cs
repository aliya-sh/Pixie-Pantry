using UnityEngine;

/// <summary>
/// Placeholder so GameplayManager compiles in step A3-5. It only writes to the Console.
/// The real HUD (top bar, buttons, result panel) replaces this file in step A3-6.
/// </summary>
public class HUD : MonoBehaviour
{
    public void Init(string title, string hint, bool showCompost) => Debug.Log($"HUD: {title}\n{hint}");
    public void SetTime(float seconds) { }
    public void SetOrders(int remaining, string next) { }
    public void ShowWin(int stars, float time, int wilted) => Debug.Log($"HUD: WIN {stars} stars, {time:0.0}s, wilted {wilted}");
    public void ShowLose(string message) => Debug.Log($"HUD: LOSE - {message}");
}
