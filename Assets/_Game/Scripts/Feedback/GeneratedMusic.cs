using UnityEngine;

/// <summary>
/// Background music made in code: a cosy 8-bar loop in C major (chords C – Am – F – G).
/// A soft chord "pad" holds each chord for a bar while a plucked melody plays notes from the
/// C-major pentatonic scale on top. Pentatonic notes never clash with each other, so a
/// simple pattern always sounds pleasant. The clip loops seamlessly because it is exactly
/// 8 whole bars long.
/// </summary>
public static class GeneratedMusic
{
    private const int SampleRate = 44100;

    // Each bar's chord as three note frequencies (Hz): C, Am, F, G — twice for 8 bars.
    private static readonly float[][] Chords =
    {
        new[] { 261.6f, 329.6f, 392.0f }, new[] { 220.0f, 261.6f, 329.6f },
        new[] { 174.6f, 220.0f, 261.6f }, new[] { 196.0f, 246.9f, 293.7f },
        new[] { 261.6f, 329.6f, 392.0f }, new[] { 220.0f, 261.6f, 329.6f },
        new[] { 174.6f, 220.0f, 261.6f }, new[] { 196.0f, 246.9f, 293.7f },
    };

    // Melody: index into the pentatonic scale per eighth note (-1 = rest). 8 per bar.
    private static readonly float[] Pentatonic = { 523.3f, 587.3f, 659.3f, 784.0f, 880.0f, 1046.5f };
    private static readonly int[] Melody =
    {
        2, -1, 3, 2, 1, -1, 0, -1,   0, -1, 1, 2, 4, -1, 3, -1,
        3, -1, 2, 1, 0, -1, 1, -1,   1, 2, 3, -1, 2, -1, -1, -1,
        2, -1, 3, 4, 5, -1, 4, -1,   4, -1, 3, 2, 1, -1, 2, -1,
        0, -1, 1, 2, 3, -1, 2, -1,   1, -1, 0, -1, -1, -1, -1, -1,
    };

    /// <param name="bpm">Tempo in beats per minute.</param>
    public static AudioClip Build(float bpm = 96f, float volume = 0.5f)
    {
        float beat = 60f / bpm;
        float bar = beat * 4f;
        int total = Mathf.RoundToInt(bar * Chords.Length * SampleRate);
        var data = new float[total];

        // Pad: soft sine chords with a slow fade in and out per bar.
        for (int b = 0; b < Chords.Length; b++)
        {
            int start = Mathf.RoundToInt(b * bar * SampleRate);
            int length = Mathf.RoundToInt(bar * SampleRate);
            for (int i = 0; i < length && start + i < total; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Min(1f, t / 0.25f) * Mathf.Min(1f, (bar - t) / 0.25f); // no clicks between bars
                float s = 0f;
                foreach (float f in Chords[b]) s += Mathf.Sin(2f * Mathf.PI * f * 0.5f * t); // an octave lower: warmer
                data[start + i] += s / 3f * 0.22f * env;
            }
        }

        // Melody: plucked notes (sine + a little overtone) that fade quickly.
        float eighth = beat / 2f;
        for (int n = 0; n < Melody.Length; n++)
        {
            if (Melody[n] < 0) continue;
            float f = Pentatonic[Melody[n]];
            int start = Mathf.RoundToInt(n * eighth * SampleRate);
            int length = Mathf.RoundToInt(eighth * 1.8f * SampleRate);
            for (int i = 0; i < length && start + i < total; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 6f) * Mathf.Min(1f, t / 0.005f);
                float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t);
                data[start + i] += s * 0.28f * env;
            }
        }

        for (int i = 0; i < total; i++) data[i] = Mathf.Clamp(data[i] * volume, -1f, 1f);
        AudioClip clip = AudioClip.Create("Pixie Pantry Theme", total, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
