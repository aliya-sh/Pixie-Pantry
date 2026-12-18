using System.Collections;
using UnityEngine;

/// <summary>
/// Queen Mirabel, the fairy who watches the pantry (course topic: Animation).
/// Her Animator Controller has four states, built by Pixie Pantry > Build Scene:
///   Idle_A (default, loops)  -  Cheer (level won)  -  Flinch (a crate was refused)  -  Sad (level lost).
/// This script never picks a clip itself: it only sets a trigger parameter, and the
/// Animator's transitions (Any State -> reaction -> back to Idle) do the rest.
/// On a win she also does little happy jumps; those move her Transform, so they work
/// even without a model or animations.
/// </summary>
public class QueenMirabel : MonoBehaviour
{
    // Trigger parameter names, shared with the builder that creates the controller.
    public const string WinTrigger = "Win";
    public const string FlinchTrigger = "Flinch";
    public const string LoseTrigger = "Lose";

    [SerializeField] private Animator animator;

    [Header("Happy jumps")]
    [SerializeField, Min(0)] private int jumps = 3;
    [SerializeField, Min(0f)] private float jumpHeight = 0.5f;
    [SerializeField, Min(0.05f)] private float jumpTime = 0.35f;

    // Hashing the names once is faster than passing strings every time.
    private static readonly int WinHash = Animator.StringToHash(WinTrigger);
    private static readonly int FlinchHash = Animator.StringToHash(FlinchTrigger);
    private static readonly int LoseHash = Animator.StringToHash(LoseTrigger);

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        GameEvents.LevelWon += OnLevelWon;
        GameEvents.LevelLost += OnLevelLost;
        GameEvents.CrateRejected += OnCrateRejected;
    }

    private void OnDisable()
    {
        GameEvents.LevelWon -= OnLevelWon;
        GameEvents.LevelLost -= OnLevelLost;
        GameEvents.CrateRejected -= OnCrateRejected;
    }

    private void OnLevelWon(int stars, float time)
    {
        Trigger(WinHash);
        StartCoroutine(HappyJumps());
    }

    private void OnLevelLost(LoseReason reason) => Trigger(LoseHash);

    /// <summary>A Look from the shop: tints her model towards 'color' (0 = unchanged, 1 = flat colour).</summary>
    public void SetOutfit(Color color, float strength)
    {
        var tint = new TintSet(gameObject); // runtime only: it makes this object's own material copies
        tint.LerpTo(color, strength);
    }

    private void OnCrateRejected(Crate crate) => Trigger(FlinchHash);

    /// <summary>Sets a trigger only if the controller has it (no clip = no parameter = no error).</summary>
    private void Trigger(int hash)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.nameHash == hash)
            {
                animator.SetTrigger(hash);
                return;
            }
        }
    }

    /// <summary>Small hops on the spot: a Hop whose end point is where she already stands.</summary>
    private IEnumerator HappyJumps()
    {
        Vector3 home = transform.position;
        for (int i = 0; i < jumps; i++)
            yield return Juice.Hop(transform, home, jumpTime, jumpHeight, null);
    }
}
