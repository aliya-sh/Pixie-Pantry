using UnityEngine;

/// <summary>
/// Every menu and event sound in one asset, so they can be swapped in the Inspector.
/// An empty clip falls back to a sound made in code (GeneratedTone), so the game is never
/// silent. Gameplay sounds (release, serve chime, wilt) stay on GameFeedback in the level.
/// </summary>
[CreateAssetMenu(fileName = "SoundBank", menuName = "Pixie Pantry/Sound Bank")]
public class SoundBank : ScriptableObject
{
    [Header("Buttons")]
    [Tooltip("Every button press.")]
    [SerializeField] private AudioClip click;
    [Tooltip("Moving a volume slider (a preview of the new volume).")]
    [SerializeField] private AudioClip sliderTick;

    [Header("Coins and shop")]
    [Tooltip("One coin while the coin counter counts up (played several times, rising).")]
    [SerializeField] private AudioClip coin;
    [SerializeField] private AudioClip buy;
    [Tooltip("Tapping Buy without enough coins.")]
    [SerializeField] private AudioClip error;

    [Header("Result screens")]
    [Tooltip("Each earned star popping in (pitch rises per star).")]
    [SerializeField] private AudioClip star;
    [Tooltip("A new level unlocked by this win.")]
    [SerializeField] private AudioClip unlock;
    [Tooltip("Each of the last seconds of a level with a time limit.")]
    [SerializeField] private AudioClip timerTick;

    [Header("Jingles made in code (played over the win / lose sounds)")]
    [Tooltip("Notes of the 'level complete' fanfare, in Hz (C5 E5 G5 C6).")]
    [SerializeField] private float[] winNotes = { 523.25f, 659.25f, 783.99f, 1046.5f };
    [Tooltip("Notes of the 'level failed' jingle, in Hz (falling).")]
    [SerializeField] private float[] loseNotes = { 392f, 349.23f, 311.13f, 261.63f };
    [SerializeField, Min(0.03f)] private float noteTime = 0.13f;
    [SerializeField, Range(0f, 1f)] private float jingleVolume = 0.35f;

    public AudioClip Click => click;
    public AudioClip SliderTick => sliderTick;
    public AudioClip Coin => coin;
    public AudioClip Buy => buy;
    public AudioClip Error => error;
    public AudioClip Star => star;
    public AudioClip Unlock => unlock;
    public AudioClip TimerTick => timerTick;
    public float[] WinNotes => winNotes;
    public float[] LoseNotes => loseNotes;
    public float NoteTime => noteTime;
    public float JingleVolume => jingleVolume;
}
