using UnityEngine;

/// <summary>
/// Settings for a simple sound made in code: a sine wave that slides from one pitch to
/// another and fades out. Used when no real AudioClip is assigned, so the game always
/// has sound feedback even before the sound files are imported.
/// </summary>
[System.Serializable]
public class GeneratedTone
{
    [Tooltip("Pitch at the start (Hz).")]
    [SerializeField, Min(20f)] private float startHz = 600f;
    [Tooltip("Pitch at the end (Hz).")]
    [SerializeField, Min(20f)] private float endHz = 900f;
    [Tooltip("Length in seconds.")]
    [SerializeField, Min(0.01f)] private float duration = 0.2f;
    [Tooltip("How fast it fades out (bigger = shorter ring).")]
    [SerializeField, Min(0f)] private float decay = 8f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

    private const int SampleRate = 44100; // CD quality: samples per second

    public GeneratedTone(float startHz, float endHz, float duration, float decay, float volume)
    {
        this.startHz = startHz;
        this.endHz = endHz;
        this.duration = duration;
        this.decay = decay;
        this.volume = volume;
    }

    /// <summary>Fills an AudioClip with the sweep.</summary>
    public AudioClip Build(string name)
    {
        int samples = Mathf.CeilToInt(duration * SampleRate);
        var data = new float[samples];
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float hz = Mathf.Lerp(startHz, endHz, t / duration);
            // Add up the phase instead of using sin(2*pi*hz*t): with a changing pitch
            // that formula makes clicks; adding a small step each sample stays smooth.
            phase += 2f * Mathf.PI * hz / SampleRate;
            data[i] = Mathf.Sin(phase) * volume * Mathf.Exp(-decay * t);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
