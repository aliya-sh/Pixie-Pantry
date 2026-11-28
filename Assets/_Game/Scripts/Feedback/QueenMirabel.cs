using System.Collections;
using UnityEngine;

/// <summary>
/// Queen Mirabel, the fairy who watches the pantry. She idles, and when a level is won she
/// cheers (plays the cheer clip a few times) and does little happy jumps.
/// If her model or animation clips are missing, the animation part is skipped; the jumps
/// still work because they only move her Transform.
/// </summary>
public class QueenMirabel : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Animator state played normally.")]
    [SerializeField] private string idleState = "Idle_A";
    [Tooltip("Animator state played on a win (the rig has no Cheer clip, Interact looks happy).")]
    [SerializeField] private string cheerState = "Interact";
    [Tooltip("How many times the cheer clip plays in a row.")]
    [SerializeField, Min(1)] private int cheerRepeats = 3;

    [Header("Happy jumps")]
    [SerializeField, Min(0)] private int jumps = 3;
    [SerializeField, Min(0f)] private float jumpHeight = 0.5f;
    [SerializeField, Min(0.05f)] private float jumpTime = 0.35f;

    private int idleHash;
    private int cheerHash;
    private int cheersLeft;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        idleHash = Animator.StringToHash(idleState);
        cheerHash = Animator.StringToHash(cheerState);
    }

    private void OnEnable() => GameEvents.LevelWon += OnLevelWon;
    private void OnDisable() => GameEvents.LevelWon -= OnLevelWon;

    private void Update()
    {
        if (!CanPlay(idleHash)) return;

        // When a clip finishes (normalizedTime >= 1): cheer again if repeats are left,
        // otherwise go back to idle. Replaying idle also keeps it going if Loop Time is off.
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.normalizedTime < 1f || animator.IsInTransition(0)) return;

        if (cheersLeft > 0 && CanPlay(cheerHash))
        {
            cheersLeft--;
            animator.Play(cheerHash, 0, 0f);
        }
        else
        {
            animator.Play(idleHash, 0, 0f);
        }
    }

    private void OnLevelWon(int stars, float time)
    {
        if (CanPlay(cheerHash))
        {
            cheersLeft = cheerRepeats - 1; // the first one starts now
            animator.Play(cheerHash, 0, 0f);
        }
        StartCoroutine(HappyJumps());
    }

    /// <summary>Small hops on the spot: a Hop whose end point is where she already stands.</summary>
    private IEnumerator HappyJumps()
    {
        Vector3 home = transform.position;
        for (int i = 0; i < jumps; i++)
            yield return Juice.Hop(transform, home, jumpTime, jumpHeight, null);
    }

    /// <summary>HasState guard: Play() on a missing state would log an error.</summary>
    private bool CanPlay(int stateHash) =>
        animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, stateHash);
}
