using UnityEngine;

/// <summary>
/// Queen Mirabel, the fairy who watches the pantry. She idles, and cheers when a level is won.
/// If her model or animation clips are missing, every call is skipped and she just stands still.
/// </summary>
public class QueenMirabel : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Animator state played normally.")]
    [SerializeField] private string idleState = "Idle_A";
    [Tooltip("Animator state played on a win (the rig has no Cheer clip, Interact looks happy).")]
    [SerializeField] private string cheerState = "Interact";

    private int idleHash;
    private int cheerHash;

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

        // A clip that finished (normalizedTime >= 1) goes back to idle. This also keeps
        // idle going if its clip was not imported with Loop Time ticked.
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.normalizedTime >= 1f && !animator.IsInTransition(0))
            animator.Play(idleHash, 0, 0f);
    }

    private void OnLevelWon(int stars, float time)
    {
        if (CanPlay(cheerHash)) animator.Play(cheerHash, 0, 0f);
    }

    /// <summary>HasState guard: Play() on a missing state would log an error.</summary>
    private bool CanPlay(int stateHash) =>
        animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, stateHash);
}
