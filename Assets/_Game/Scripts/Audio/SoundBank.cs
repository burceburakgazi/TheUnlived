using System;
using UnityEngine;

// Short generated sounds: interface clicks, the brass coin, the piano keys and the ending themes.
public static class SoundBank
{
    const int Rate = 44100;
    static AudioSource flat;
    static AudioClip take, land, warm, press, shimmer;
    static readonly AudioClip[] keys = new AudioClip[11];

    public static AudioClip CoinTake => take ? take : take = Make("Coin taken", .45f, t =>
        Ring(t, 2350f, 11f) * .5f + Ring(t - .07f, 3140f, 13f) * .42f);

    // A heavier, lower clang that bounces twice before it settles.
    // A file at Resources/Music/CoinLand replaces the generated clang.
    public static AudioClip CoinLand => land ? land : land = Own("CoinLand") ? Own("CoinLand") : Make("Coin landing", 1.3f, t =>
        Ring(t, 1180f, 6f) * .6f + Ring(t - .19f, 1240f, 7f) * .36f + Ring(t - .31f, 1310f, 9f) * .2f +
        Ring(t - .38f, 1350f, 12f) * .12f);

    // Resources/Music/EndingAccept and EndingStay replace the generated waltz.
    public static AudioClip Ending(int side)
    {
        var own = Own(side > 0 ? "EndingStay" : "EndingAccept");
        return own ? own : WarmTheme();
    }

    // "Press" is a soft key click; "Shimmer" is a rising chime for discoveries.
    public static AudioClip Interface(string name) => name == "Shimmer" ? Shimmer : Press;

    static AudioClip Press => press ? press : press = Make("Press", .12f, t =>
        Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-t * 55f) * .5f * Mathf.Min(1f, t * 900f) +
        Ring(t, 1900f, 90f) * .2f);

    static AudioClip Shimmer => shimmer ? shimmer : shimmer = Make("Shimmer", 1.8f, t =>
        Bell(t, 783.99f) + Bell(t - .09f, 987.77f) + Bell(t - .18f, 1174.66f) + Bell(t - .27f, 1567.98f));

    static float Bell(float t, float hertz) => t < 0f ? 0f :
        (Mathf.Sin(2f * Mathf.PI * hertz * t) + Mathf.Sin(2f * Mathf.PI * hertz * 2f * t) * .25f) *
        Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 3.2f) * .16f;

    static AudioClip Own(string name) => Resources.Load<AudioClip>("Music/" + name);

    public static void Coin() => Play(CoinTake, .55f);

    // Pentatonic, so any order of keys sounds pleasant.
    public static void Piano(int step)
    {
        step = Mathf.Clamp(step, 0, keys.Length - 1);
        if (!keys[step])
        {
            int[] scale = { 0, 2, 4, 7, 9 };
            float hertz = 261.63f * Mathf.Pow(2f, (step / 5 * 12 + scale[step % 5]) / 12f);
            keys[step] = Make("Piano " + step, 1.1f, t => Key(t, hertz) * .5f);
        }
        Play(keys[step], .7f);
    }

    // A slow waltz in F major: soft bass, rolled chords and a small melody.
    public static AudioClip WarmTheme()
    {
        if (warm) return warm;
        const float beat = .5f;
        var data = new float[Mathf.RoundToInt(Rate * beat * 24)];
        void Note(float at, float midi, float length, float volume)
        {
            float hertz = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
            int start = (int)(at * beat * Rate), count = (int)(length * beat * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((count - i) / (Rate * .15f));
                // Notes that run past the end wrap to the start, so the loop has no seam.
                data[(start + i) % data.Length] += Key(t, hertz) * volume * fade;
            }
        }
        int[][] chords =
        {
            new[] { 41, 57, 60, 65 }, new[] { 38, 57, 62, 65 }, new[] { 46, 58, 62, 65 }, new[] { 36, 55, 60, 64 },
            new[] { 41, 57, 60, 65 }, new[] { 46, 58, 62, 65 }, new[] { 36, 55, 58, 64 }, new[] { 41, 57, 60, 65 }
        };
        for (int bar = 0; bar < chords.Length; bar++)
        {
            float at = bar * 3f;
            Note(at, chords[bar][0], 3.5f, .2f);
            for (int beatInBar = 1; beatInBar < 3; beatInBar++)
                for (int n = 1; n < 4; n++) Note(at + beatInBar + n * .03f, chords[bar][n], 1.4f, .07f);
        }
        int[] melody = { 72, 69, 72, 74, 77, 74, 70, 74, 77, 76, 72, 67, 69, 72, 77, 77, 74, 70, 72, 76, 79, 77 };
        float[] when = { 0, 2, 3, 5, 6, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 23.5f };
        for (int i = 0; i < melody.Length; i++) Note(when[i], melody[i], 2f, .2f);
        for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i]) * .85f;
        warm = AudioClip.Create("Home theme", data.Length, 1, Rate, false);
        warm.SetData(data, 0);
        return warm;
    }

    static float Key(float t, float hertz)
    {
        float tone = Mathf.Sin(2f * Mathf.PI * hertz * t) * Mathf.Exp(-t * 2.6f) +
                     Mathf.Sin(2f * Mathf.PI * hertz * 2.002f * t) * .4f * Mathf.Exp(-t * 4.5f) +
                     Mathf.Sin(2f * Mathf.PI * hertz * 3.01f * t) * .18f * Mathf.Exp(-t * 7f);
        return tone * Mathf.Min(1f, t * 250f) * .65f;
    }

    // Struck metal: partials that are not whole multiples of each other.
    static float Ring(float t, float hertz, float decay)
    {
        if (t < 0f) return 0f;
        float tone = Mathf.Sin(2f * Mathf.PI * hertz * t) +
                     Mathf.Sin(2f * Mathf.PI * hertz * 1.48f * t) * .6f +
                     Mathf.Sin(2f * Mathf.PI * hertz * 2.41f * t) * .35f * Mathf.Exp(-t * decay);
        return tone * .5f * Mathf.Min(1f, t * 2000f) * Mathf.Exp(-t * decay);
    }

    static AudioClip Make(string name, float seconds, Func<float, float> sample)
    {
        var data = new float[Mathf.RoundToInt(seconds * Rate)];
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f) *
                      Mathf.Clamp01((data.Length - i) / (Rate * .05f));
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float volume)
    {
        if (!flat)
        {
            flat = new GameObject("Audio - Sound bank").AddComponent<AudioSource>();
            flat.playOnAwake = false;
            flat.spatialBlend = 0f;
        }
        flat.PlayOneShot(clip, volume * MuseumFlow116.Effects);
    }
}
