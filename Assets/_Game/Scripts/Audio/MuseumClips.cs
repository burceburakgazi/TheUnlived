using System;
using UnityEngine;

// Generates the clips MuseumAudio plays, so there are no third-party files to credit.
public static class MuseumClips
{
    private const int Rate = 44100;

    public static AudioClip Clip(string name, float seconds, Func<float, int, float> sample)
    {
        var data = new float[Mathf.RoundToInt(seconds * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = sample(i / (float)Rate, i);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // A shoe on marble: sharp heel strike, softer sole a moment later, then a short room echo.
    public static AudioClip ShoeStep(string name, int seed)
    {
        var random = new System.Random(seed);
        float Vary(float low, float high) => low + (float)random.NextDouble() * (high - low);
        var dry = new float[Mathf.RoundToInt(.32f * Rate)];
        void Hit(float at, float gain, float decay, float smooth, float thud)
        {
            float soft = 0f, rumble = 0f;
            for (int i = Mathf.RoundToInt(at * Rate); i < dry.Length; i++)
            {
                float t = i / (float)Rate - at;
                float white = (float)random.NextDouble() * 2f - 1f;
                soft += (white - soft) * smooth;
                rumble += (soft - rumble) * .06f;
                dry[i] += gain * Mathf.Min(1f, t * 1500f) *
                    ((soft - rumble) * Mathf.Exp(-t / decay) +
                     Mathf.Sin(2f * Mathf.PI * thud * t) * .45f * Mathf.Exp(-t / .022f));
            }
        }
        Hit(0f, Vary(.75f, .9f), Vary(.008f, .014f), Vary(.18f, .28f), Vary(65f, 90f));
        Hit(Vary(.055f, .085f), Vary(.22f, .38f), Vary(.016f, .026f), Vary(.1f, .18f), Vary(80f, 110f));

        var wet = (float[])dry.Clone();
        void Echo(float delay, float gain)
        {
            int shift = Mathf.RoundToInt(delay * Rate);
            for (int i = shift; i < wet.Length; i++) wet[i] += dry[i - shift] * gain;
        }
        Echo(.023f, .08f);
        Echo(.053f, .04f);
        return Clip(name, .32f, (t, i) => Mathf.Clamp(wet[i], -1f, 1f));
    }

    // Soft bell with inharmonic partials, two notes apart.
    public static AudioClip Bell(string name, float first, float second)
    {
        float Note(float t, float hertz) => t < 0f ? 0f :
            Mathf.Min(1f, t * 250f) *
            (Mathf.Sin(2f * Mathf.PI * hertz * t) * Mathf.Exp(-t * 3.5f) +
             Mathf.Sin(2f * Mathf.PI * hertz * 2.76f * t) * .25f * Mathf.Exp(-t * 8f));
        return Clip(name, 1.4f, (t, i) =>
            (Note(t, first) + Note(t - .22f, second)) * .28f * Mathf.Clamp01((1.4f - t) * 4f));
    }

    // Echo's presence: a quiet breathing air sound. The ends are crossfaded so it loops cleanly.
    public static AudioClip Breath()
    {
        const float seconds = 4f;
        const int fade = Rate / 4;
        var random = new System.Random(7);
        var air = new float[Mathf.RoundToInt(seconds * Rate) + fade];
        float soft = 0f, rumble = 0f;
        for (int i = 0; i < air.Length; i++)
        {
            soft += ((float)random.NextDouble() * 2f - 1f - soft) * .12f;
            rumble += (soft - rumble) * .03f;
            air[i] = soft - rumble;
        }
        return Clip("Echo breath", seconds, (t, i) =>
        {
            float sample = i < fade ? Mathf.Lerp(air[air.Length - fade + i], air[i], i / (float)fade) : air[i];
            return sample * (.55f + .45f * Mathf.Sin(2f * Mathf.PI * t / seconds));
        });
    }

    // Villain reveal: sub drone, three brass blows on a tritone, a dark choir,
    // screeching strings that climb, then one final impact as the shot closes in.
    public static AudioClip Entrance()
    {
        const float seconds = 5.6f;
        var random = new System.Random(13);
        float noise = 0f;

        float Saw(float hertz, float t)
        {
            float sum = 0f;
            for (int h = 1; h <= 7; h++) sum += Mathf.Sin(2f * Mathf.PI * hertz * h * t) / h;
            return sum * .6f;
        }
        float Blow(float t, float hertz)
        {
            if (t < 0f) return 0f;
            float envelope = Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 2.4f);
            return (Saw(hertz, t) + Saw(hertz * 1.006f, t) + Saw(hertz * .5f, t)) * envelope * .33f;
        }
        float Drum(float t)
        {
            if (t < 0f) return 0f;
            float pitch = 46f * t + 3f * (1f - Mathf.Exp(-t * 18f));
            return Mathf.Sin(2f * Mathf.PI * pitch) * Mathf.Exp(-t * 4f);
        }

        return Clip("Curator entrance", seconds, (t, i) =>
        {
            noise += ((float)random.NextDouble() * 2f - 1f - noise) * .04f;
            float swell = Mathf.Clamp01(t / 3.6f);
            float drone = (Saw(36.71f, t) + Saw(37.2f, t)) * .22f;
            // D, E flat, A flat: the clashing intervals make it sound hostile.
            float vibrato = .0025f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
            float choir = (Mathf.Sin(2f * Mathf.PI * 146.83f * (t + vibrato)) +
                           Mathf.Sin(2f * Mathf.PI * 155.56f * (t - vibrato)) +
                           Mathf.Sin(2f * Mathf.PI * 207.65f * (t + vibrato))) * swell * .09f;
            float climb = 587f * t + 22f * t * t;
            float screech = (Mathf.Sin(2f * Mathf.PI * climb) + Mathf.Sin(2f * Mathf.PI * climb * 1.414f)) *
                Mathf.Pow(Mathf.Clamp01((t - 1.6f) / 2f), 2f) * (t < 3.6f ? 1f : 0f) *
                (.6f + .4f * Mathf.Sin(2f * Mathf.PI * 13f * t)) * .09f;
            float riser = noise * Mathf.Pow(Mathf.Clamp01((t - 2.4f) / 1.2f), 3f) * (t < 3.6f ? 1.6f : 0f);
            float blows = Blow(t, 73.42f) + Blow(t - 1.2f, 69.3f) + Blow(t - 2.4f, 51.91f) +
                Blow(t - 3.6f, 36.71f) * 1.8f;
            float drums = Drum(t) + Drum(t - 1.2f) + Drum(t - 2.4f) + Drum(t - 3.6f) * 1.5f;
            float mix = drone + choir + screech + riser + blows * .6f + drums * .55f;
            // Soft clipping adds grit and keeps the peaks under control.
            return (float)System.Math.Tanh(mix * 1.15f) * .9f * Mathf.Clamp01((seconds - t) * 1.5f);
        });
    }

    // Charge, then a buzzing beam while the Curator's seal is visible (about .25 - 1.5 s).
    public static AudioClip Beam()
    {
        var random = new System.Random(5);
        float phase = 0f;
        return Clip("Curator beam", 1.7f, (t, i) =>
        {
            float charge = Mathf.Clamp01(t / .25f);
            float body = t < .25f ? charge * charge * .5f : Mathf.Clamp01((1.55f - t) * 3f);
            float hertz = t < .25f ? Mathf.Lerp(200f, 1100f, charge) : 620f - (t - .25f) * 160f;
            phase += 2f * Mathf.PI * hertz / Rate;
            float buzz = Mathf.Sin(phase + Mathf.Sin(phase * .5f) * 2.5f) *
                (.7f + .3f * Mathf.Sin(2f * Mathf.PI * 38f * t));
            float crackle = ((float)random.NextDouble() * 2f - 1f) * .25f;
            float low = Mathf.Sin(2f * Mathf.PI * 70f * t) * .35f;
            return (buzz * .4f + crackle * body + low) * body * .75f;
        });
    }

    // Short rising glassy blip for taking an object.
    public static AudioClip Pickup()
    {
        return Clip("Pickup", .3f, (t, i) =>
        {
            float rise = 520f * t + 900f * t * t;
            float envelope = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 14f);
            return (Mathf.Sin(2f * Mathf.PI * rise) + Mathf.Sin(4f * Mathf.PI * rise) * .3f) * envelope * .5f;
        });
    }

    // Low thump plus filtered noise. A fixed seed keeps every run identical.
    public static AudioClip Footstep(string name, float seconds, float brightness, float pitch, int seed)
    {
        var random = new System.Random(seed);
        float noise = 0f;
        return Clip(name, seconds, (t, i) =>
        {
            noise += ((float)random.NextDouble() * 2f - 1f - noise) * brightness;
            float envelope = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 7f / seconds);
            return (Mathf.Sin(2f * Mathf.PI * pitch * t) * .6f + noise * .8f) * envelope * .7f;
        });
    }

    // Frequencies and the slow swell complete whole cycles, so the loop has no click.
    public static AudioClip Drone(string name, float seconds, float low, float high, float grit)
    {
        float Whole(float hertz) => Mathf.Round(hertz * seconds) / seconds;
        float a = Whole(low), b = Whole(high), c = Whole(low * 3.01f);
        return Clip(name, seconds, (t, i) =>
        {
            float swell = .8f + .2f * Mathf.Sin(2f * Mathf.PI * t / seconds);
            float tone = Mathf.Sin(2f * Mathf.PI * a * t) * .45f +
                         Mathf.Sin(2f * Mathf.PI * b * t) * .3f +
                         Mathf.Sin(2f * Mathf.PI * c * t) * grit;
            return tone * swell * .6f;
        });
    }

    // Two clashing rising tones announce the start of a chase.
    public static AudioClip Sting()
    {
        const float seconds = 1.2f;
        return Clip("Chase sting", seconds, (t, i) =>
        {
            float envelope = Mathf.Min(1f, t * 30f) * Mathf.Clamp01((seconds - t) * 2f);
            float rise = 180f * t + 45f * t * t;
            return (Mathf.Sin(2f * Mathf.PI * rise) + Mathf.Sin(2f * Mathf.PI * rise * 1.414f)) *
                   envelope * .3f;
        });
    }
}
