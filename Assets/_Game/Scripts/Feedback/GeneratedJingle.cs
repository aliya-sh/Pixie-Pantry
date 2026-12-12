using UnityEngine;

/// <summary>
/// A short tune made in code: notes played one after another, each a soft bell (a sine
/// plus a quieter octave above, fading out). Used for the win fanfare and the lose jingle.
/// </summary>
public static class GeneratedJingle
{
    private const int SampleRate = 44100;
    private const float Decay = 7f;      // how fast each note rings out
    private const float Overtone = 0.3f; // loudness of the octave above (makes it bell-like)

    public static AudioClip Build(string name, float[] notes, float noteTime, float volume)
    {
        if (notes == null || notes.Length == 0) return null;
        // The last note rings three times longer, so the tune has an ending.
        float length = noteTime * (notes.Length + 2);
        int samples = Mathf.CeilToInt(length * SampleRate);
        var data = new float[samples];
        for (int n = 0; n < notes.Length; n++)
        {
            int start = Mathf.RoundToInt(n * noteTime * SampleRate);
            for (int i = start; i < samples; i++)
            {
                float t = (float)(i - start) / SampleRate;
                float w = 2f * Mathf.PI * notes[n] * t;
                float bell = Mathf.Sin(w) + Overtone * Mathf.Sin(2f * w);
                data[i] += bell * Mathf.Exp(-Decay * t) * volume;
            }
        }
        for (int i = 0; i < samples; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f); // overlapping notes must not clip
        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
