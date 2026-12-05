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
    private AudioClip click, coin, buy, error;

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
        click = new GeneratedTone(900f, 700f, 0.06f, 30f, 0.35f).Build("Click");
        coin = new GeneratedTone(1200f, 1800f, 0.15f, 14f, 0.4f).Build("Coin");
        buy = new GeneratedTone(700f, 1400f, 0.3f, 7f, 0.45f).Build("Buy");
        error = new GeneratedTone(260f, 180f, 0.18f, 10f, 0.45f).Build("Error");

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
        if (mixer != null)
        {
            mixer.SetFloat(MusicParam, ToDecibels(gm.MusicVolume));
            mixer.SetFloat(SfxParam, ToDecibels(gm.SfxVolume));
        }
        else
        {
            // No mixer assigned yet: fall back to the sources' own volume.
            music.volume = gm.MusicVolume;
            AudioListener.volume = Mathf.Max(gm.SfxVolume, 0.0001f);
        }
    }

    private void PlayClick() => ui.PlayOneShot(click);
    public void PlayCoin() => ui.PlayOneShot(coin);
    public void PlayBuy() => ui.PlayOneShot(buy);
    public void PlayError() => ui.PlayOneShot(error);
}
