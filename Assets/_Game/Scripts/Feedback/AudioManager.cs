using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Music and menu sounds for the whole session. It lives on the GameManager's object
/// (DontDestroyOnLoad), so the music keeps playing smoothly between scenes.
/// Volumes go through an AudioMixer: the Settings sliders set the mixer's exposed
/// "MusicVolume" and "SFXVolume" parameters. Every sound source is routed to the Music or
/// SFX group, so one slider controls a whole group at once.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public const string MusicParam = "MusicVolume";
    public const string SfxParam = "SFXVolume";
    private const float SilentDb = -80f; // the mixer's "off"

    private AudioMixer mixer;
    private AudioSource music;
    private AudioSource ui;
    private AudioSource pitched; // its pitch changes (rising coins / stars), so it is separate
    private AudioClip click, sliderTick, coin, buy, error, star, unlock, timerTick, winJingle, loseJingle;
    private Coroutine coinRun;
    private float lastSliderTick = -1f;

    [Tooltip("Smallest gap between slider ticks while dragging (seconds).")]
    [SerializeField, Min(0f)] private float sliderTickGap = 0.09f;

    [Header("Coin count-up")]
    [Tooltip("Seconds between coin sounds while the coin number counts up.")]
    [SerializeField, Min(0.02f)] private float coinInterval = 0.07f;
    [Tooltip("Pitch rise over a count-up (1 = none), so it sounds like coins piling up.")]
    [SerializeField, Min(1f)] private float coinPitchRise = 1.5f;
    [Tooltip("Pitch step per earned star (semitones).")]
    [SerializeField, Min(0f)] private float starSemitones = 4f;

    public AudioMixerGroup MusicGroup { get; private set; }
    public AudioMixerGroup SfxGroup { get; private set; }

    public static AudioManager Instance => GameManager.Instance.Audio;

    public void Init(GameConfig config)
    {
        mixer = config != null ? config.Mixer : null;
        if (mixer != null)
        {
            AudioMixerGroup[] music = mixer.FindMatchingGroups("Music");
            AudioMixerGroup[] sfx = mixer.FindMatchingGroups("SFX");
            MusicGroup = music.Length > 0 ? music[0] : null;
            SfxGroup = sfx.Length > 0 ? sfx[0] : null;
        }

        this.music = gameObject.AddComponent<AudioSource>();
        this.music.clip = GeneratedMusic.Build();
        this.music.loop = true;
        this.music.outputAudioMixerGroup = MusicGroup;
        this.music.Play();

        ui = gameObject.AddComponent<AudioSource>();
        ui.playOnAwake = false;
        ui.outputAudioMixerGroup = SfxGroup;
        pitched = gameObject.AddComponent<AudioSource>();
        pitched.playOnAwake = false;
        pitched.outputAudioMixerGroup = SfxGroup;

        // A clip from the SoundBank when there is one, else a tone made in code.
        SoundBank bank = config != null ? config.Sounds : null;
        click = Pick(bank?.Click, new GeneratedTone(900f, 700f, 0.06f, 30f, 0.35f), "Click");
        sliderTick = Pick(bank?.SliderTick, new GeneratedTone(1000f, 1000f, 0.04f, 40f, 0.3f), "Slider");
        coin = Pick(bank?.Coin, new GeneratedTone(1200f, 1800f, 0.15f, 14f, 0.4f), "Coin");
        buy = Pick(bank?.Buy, new GeneratedTone(700f, 1400f, 0.3f, 7f, 0.45f), "Buy");
        error = Pick(bank?.Error, new GeneratedTone(260f, 180f, 0.18f, 10f, 0.45f), "Error");
        star = Pick(bank?.Star, new GeneratedTone(880f, 1760f, 0.25f, 8f, 0.4f), "Star");
        unlock = Pick(bank?.Unlock, new GeneratedTone(600f, 1200f, 0.4f, 5f, 0.4f), "Unlock");
        timerTick = Pick(bank?.TimerTick, new GeneratedTone(1500f, 1500f, 0.05f, 30f, 0.35f), "Tick");
        if (bank != null)
        {
            winJingle = GeneratedJingle.Build("Win Jingle", bank.WinNotes, bank.NoteTime, bank.JingleVolume);
            loseJingle = GeneratedJingle.Build("Lose Jingle", bank.LoseNotes, bank.NoteTime * 1.6f, bank.JingleVolume);
        }

        ButtonFeel.AnyClicked += PlayClick; // one click sound for every button in the game
        ApplyVolumes();
        GameManager.Instance.VolumesChanged += ApplyVolumes;
    }

    private void OnDestroy() => ButtonFeel.AnyClicked -= PlayClick; // the manager is going away with us

    /// <summary>
    /// Slider value (0..1) → decibels. Loudness is logarithmic, so 20·log10(v) makes the
    /// slider feel even: halfway sounds half as loud. 0 becomes -80 dB (silent).
    /// </summary>
    public static float ToDecibels(float volume) =>
        volume > 0.0001f ? 20f * Mathf.Log10(volume) : SilentDb;

    public void ApplyVolumes()
    {
        GameManager gm = GameManager.Instance;
        // "Effective" = 0 while muted; the slider keeps its value for when it is unmuted.
        // The browser (WebGL) build has no AudioMixer support, so there the volumes are set
        // on the sources instead, like when no mixer is assigned.
        if (mixer != null && Application.platform != RuntimePlatform.WebGLPlayer)
        {
            mixer.SetFloat(MusicParam, ToDecibels(gm.EffectiveMusicVolume));
            mixer.SetFloat(SfxParam, ToDecibels(gm.EffectiveSfxVolume));
        }
        else
        {
            // No mixer: the listener volume sets the sound effects, and the music source is
            // divided by it again so the music slider still works on its own.
            float listener = Mathf.Max(gm.EffectiveSfxVolume, 0.0001f);
            AudioListener.volume = listener;
            music.volume = Mathf.Clamp01(gm.EffectiveMusicVolume / listener);
        }
    }

    private static AudioClip Pick(AudioClip clip, GeneratedTone fallback, string name) =>
        clip != null ? clip : fallback.Build(name);

    private void PlayClick() => ui.PlayOneShot(click);
    /// <summary>A soft tick while a volume slider moves (at most every sliderTickGap seconds).</summary>
    public void PlaySliderTick()
    {
        if (Time.unscaledTime - lastSliderTick < sliderTickGap) return; // dragging fires every frame
        lastSliderTick = Time.unscaledTime;
        ui.PlayOneShot(sliderTick);
    }
    public void PlayCoin() => ui.PlayOneShot(coin);
    public void PlayBuy() => ui.PlayOneShot(buy);
    public void PlayError() => ui.PlayOneShot(error);
    public void PlayUnlock() => ui.PlayOneShot(unlock);
    public void PlayTimerTick() => ui.PlayOneShot(timerTick);
    public void PlayWinJingle() { if (winJingle != null) ui.PlayOneShot(winJingle); }
    public void PlayLoseJingle() { if (loseJingle != null) ui.PlayOneShot(loseJingle); }

    /// <summary>Star number 'index' (0, 1, 2) popping in: each one a few semitones higher.</summary>
    public void PlayStar(int index)
    {
        pitched.pitch = Mathf.Pow(2f, index * starSemitones / 12f); // 12 semitones = double pitch
        pitched.PlayOneShot(star);
    }

    /// <summary>
    /// Coins piling up for 'duration' seconds (while a coin number counts up): quick coin
    /// sounds whose pitch slowly rises. Runs here, on the object that survives scene loads.
    /// </summary>
    public void PlayCoinRun(float duration)
    {
        if (coinRun != null) StopCoroutine(coinRun);
        coinRun = StartCoroutine(CoinRun(duration));
    }

    private IEnumerator CoinRun(float duration)
    {
        for (float t = 0f; t < duration; t += coinInterval)
        {
            pitched.pitch = Mathf.Lerp(1f, coinPitchRise, t / duration);
            pitched.PlayOneShot(coin, 0.6f);
            yield return new WaitForSecondsRealtime(coinInterval); // works while the game is paused
        }
        pitched.pitch = coinPitchRise;
        pitched.PlayOneShot(coin); // a last, fuller coin
        coinRun = null;
    }
}
