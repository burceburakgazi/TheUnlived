using UnityEngine;

// The two in-game loops, written as notes. Notes that run past the end wrap to the start.
public static class ProceduralMusic
{
    const int Rate = 32000;

    static void Note(float[] data, float at, float midi, float length, float volume, float attack, float decay)
    {
        float hz = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
        int start = (int)(at * Rate), count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate, phase = 2f * Mathf.PI * hz * t;
            float envelope = Mathf.Clamp01(t / attack) * Mathf.Exp(-decay * t / length) *
                             Mathf.Clamp01((length - t) / (length * .25f));
            data[(start + i) % data.Length] += (Mathf.Sin(phase) + .25f * Mathf.Sin(phase * 2f)) * envelope * volume;
        }
    }

    static AudioClip Clip(string name, float[] data)
    {
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Wide, slow chords with a few high bells.
    public static AudioClip Calm()
    {
        var data = new float[Rate * 24];
        int[][] chords = { new[] { 45, 52, 60 }, new[] { 43, 50, 59 }, new[] { 41, 48, 57 }, new[] { 40, 47, 56 } };
        for (int bar = 0; bar < 4; bar++)
            foreach (int midi in chords[bar])
                Note(data, bar * 6f, midi, 8f, .09f, 2.5f, 1.2f);
        float[] bells = { 76, 79, 72, 74, 71 };
        float[] when = { 2f, 7.5f, 13f, 17f, 21f };
        for (int i = 0; i < bells.Length; i++) Note(data, when[i], bells[i], 3.5f, .05f, .01f, 3f);
        return Clip("Museum calm", data);
    }

    // A quick low ostinato with a rising semitone on top.
    public static AudioClip Tension()
    {
        var data = new float[Rate * 8];
        for (int i = 0; i < 32; i++)
        {
            Note(data, i * .25f, i % 8 < 6 ? 38 : 39, .22f, .22f, .005f, 3f);
            if (i % 4 == 0) Note(data, i * .25f, 26, .9f, .25f, .01f, 4f);
        }
        for (int bar = 0; bar < 4; bar++) Note(data, bar * 2f, 62 + bar % 2, 2.2f, .07f, .8f, .5f);
        return Clip("Curator tension", data);
    }
}
