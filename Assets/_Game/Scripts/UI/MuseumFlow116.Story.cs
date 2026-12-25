using System;
using UnityEngine;

// Opening sequence after "Begin": four paintings with a slow camera move, then the guide pages.
public sealed partial class MuseumFlow116
{
    const float ShotSeconds = 6f, ShotFade = 1.2f;
    const int ShotCount = 4;

    // Zoom at the start and end of each shot, and the point of the painting it closes in on (0..1).
    static readonly Vector4[] Shots =
    {
        new Vector4(1.02f, 1.14f, .34f, .36f), // looking up at the museum
        new Vector4(1.04f, 1.18f, .62f, .46f), // climbing the steps
        new Vector4(1.16f, 1.02f, .60f, .45f), // opening the door
        new Vector4(1.01f, 1.17f, .55f, .52f)  // walking into the hall
    };

    Texture2D[] shots;
    AudioSource introMusic;

    void LoadStory()
    {
        if (shots != null) return;
        shots = new Texture2D[ShotCount];
        for (int i = 0; i < ShotCount; i++)
        {
            shots[i] = Resources.Load<Texture2D>("Menu/Story" + (i + 1));
            if (shots[i]) shots[i].wrapMode = TextureWrapMode.Clamp;
        }
    }

    // Plays from the title screen until the game starts. A file at Resources/Music/Intro replaces
    // the composed theme.
    void UpdateIntroMusic()
    {
        bool wanted = mode == Mode.Title || mode == Mode.Story || mode == Mode.Intro ||
                      (mode == Mode.Settings && settingsReturn == Mode.Title);
        if (!introMusic)
        {
            if (!wanted) return;
            introMusic = gameObject.AddComponent<AudioSource>();
            introMusic.playOnAwake = false;
            introMusic.loop = true;
            introMusic.ignoreListenerPause = true;
            introMusic.clip = Resources.Load<AudioClip>("Music/Intro");
            if (!introMusic.clip) introMusic.clip = MuseumTheme.IntroMusic();
            introMusic.volume = 0f;
        }
        float target = wanted ? musicVolume * .8f : 0f;
        introMusic.volume = Mathf.MoveTowards(introMusic.volume, target, Time.unscaledDeltaTime * .5f);
        if (wanted && !introMusic.isPlaying) introMusic.Play();
        else if (!wanted && introMusic.volume <= 0f && introMusic.isPlaying) introMusic.Stop();
    }

    void DrawStory()
    {
        LoadStory();
        float age = Time.unscaledTime - started;
        var screen = new Rect(0, 0, Screen.width, Screen.height);
        Fill(screen, Color.black);

        int current = Mathf.Min(ShotCount - 1, (int)(age / ShotSeconds));
        float local = age - current * ShotSeconds;
        // The previous shot stays underneath while the next one fades in.
        if (current > 0 && local < ShotFade) DrawShot(current - 1, ShotSeconds + local, 1f);
        DrawShot(current, local, Mathf.Clamp01(local / ShotFade));

        // Cinema bars, then black at the very beginning and end.
        float bar = Screen.height * .065f;
        Fill(new Rect(0, 0, Screen.width, bar), Color.black);
        Fill(new Rect(0, Screen.height - bar, Screen.width, bar), Color.black);
        float total = ShotSeconds * ShotCount;
        float dark = Mathf.Max(1f - age, 1f - (total - age));
        if (dark > 0f) Fill(screen, new Color(0, 0, 0, Mathf.Clamp01(dark)));
    }

    void DrawShot(int index, float time, float alpha)
    {
        var painting = shots[index];
        if (!painting) return;
        var shot = Shots[index];
        float progress = Mathf.SmoothStep(0f, 1f, time / (ShotSeconds + ShotFade));
        float zoom = Mathf.Lerp(shot.x, shot.y, progress);
        float cover = Mathf.Max(Screen.width / (float)painting.width, Screen.height / (float)painting.height);
        float width = painting.width * cover * zoom, height = painting.height * cover * zoom;
        // Zooming about the focus point never uncovers an edge.
        float x = (Screen.width - painting.width * cover) * .5f - (width - painting.width * cover) * shot.z;
        float y = (Screen.height - painting.height * cover) * .5f - (height - painting.height * cover) * shot.w;
        Picture(new Rect(x, y, width, height), painting, alpha);
        if (index < 2) Rain(alpha);
        Glow(spot, new Rect(x + width * .3f, y + height * .15f, width * .7f, height * .8f),
            new Color(1f, .7f, .3f, alpha * (.04f + .025f * Mathf.Sin(Time.unscaledTime * 2.3f))));
    }

    void Rain(float alpha)
    {
        float unit = Screen.height / 900f, now = Time.unscaledTime;
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(14f, new Vector2(Screen.width, Screen.height) * .5f);
        for (int i = 0; i < 130; i++)
        {
            float x = Mathf.Repeat(i * 97.13f, 1f) * Screen.width * 1.3f - Screen.width * .15f;
            float speed = 1.1f + i % 5 * .16f;
            float y = Mathf.Repeat(i * .6180339f + now * speed, 1f) * (Screen.height * 1.3f) - Screen.height * .15f;
            Fill(new Rect(x, y, 1.4f * unit, (18 + i % 4 * 9) * unit), new Color(.75f, .85f, 1f, .16f * alpha));
        }
        GUI.matrix = matrix;
    }
}
