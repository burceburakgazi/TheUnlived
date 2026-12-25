using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Drawing only: title screen, pause, settings, letter and intro. State lives in MuseumFlow116.cs.
public sealed partial class MuseumFlow116
{
    static readonly Color Gold = new Color32(222, 186, 116, 255);
    static readonly Color Ivory = new Color32(246, 238, 220, 255);
    static readonly Color Muted = new Color32(154, 170, 178, 255);
    static readonly Color Card = new Color32(10, 20, 30, 240);
    static readonly Color Ink = new Color32(46, 36, 28, 255);
    static readonly Color Paper = new Color32(240, 231, 208, 255);

    Texture2D cover, fog, scrim, spot, beam, paper, seal;
    Font typewriter, script;
    Font serif, sans;
    GUIStyle text;
    readonly Dictionary<string, float> hover = new Dictionary<string, float>();
    readonly HashSet<string> hovered = new HashSet<string>();
    Mode shownMode;
    float shownAt, fade = 1f;

    void LoadMenu()
    {
        if (text != null) return;
        cover = Resources.Load<Texture2D>("Menu/Cover");
        paper = Resources.Load<Texture2D>("Menu/Paper");
        seal = Resources.Load<Texture2D>("Menu/Seal");
        typewriter = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Courier" }, 32);
        script = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Script", "Comic Sans MS" }, 48);
        fog = Resources.Load<Texture2D>("Menu/Fog");
        scrim = Resources.Load<Texture2D>("Menu/Scrim");
        foreach (var t in new[] { cover, scrim })
            if (t) t.wrapMode = TextureWrapMode.Clamp;
        spot = SoftSpot();
        beam = SoftBeam();
        if (fog) fog.wrapMode = TextureWrapMode.Repeat;
        serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 64);
        sans = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
        text = new GUIStyle { wordWrap = true, richText = false };
    }

    Color Faded(Color c) { c.a *= fade; return c; }

    void Fill(Rect r, Color c, float radius = 0, float border = 0)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Faded(c), border, radius);
    }

    void Write(Rect r, string value, int size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter,
        bool title = false)
    {
        text.font = title ? serif : sans;
        text.fontSize = size;
        text.alignment = anchor;
        text.normal.textColor = Faded(c);
        GUI.Label(r, value, text);
    }

    // Round glow used for lamps and fireflies.
    static Texture2D SoftSpot()
    {
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n * .5f) / (n * .5f);
            float a = Mathf.Clamp01(1 - d);
            t.SetPixel(x, y, new Color(1, 1, 1, a * a));
        }
        t.Apply();
        return t;
    }

    // Light shaft: narrow and bright at the top, wide and faint at the bottom.
    static Texture2D SoftBeam()
    {
        const int w = 64, h = 128;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float down = 1f - y / (h - 1f);
            float half = Mathf.Lerp(.12f, 1f, down);
            float side = Mathf.Clamp01(1f - Mathf.Abs(x / (w - 1f) * 2f - 1f) / half);
            float along = Mathf.Clamp01(down * 8f) * (1f - down);
            t.SetPixel(x, y, new Color(1, 1, 1, side * side * along));
        }
        t.Apply();
        return t;
    }

    static void Picture(Rect r, Texture2D t, float alpha)
    {
        Glow(t, r, new Color(1, 1, 1, alpha));
    }

    static void Glow(Texture2D t, Rect r, Color c)
    {
        var previous = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
        GUI.color = previous;
    }

    // The cover painting, with moving light shafts, breathing lamps, mist and fireflies.
    // Positions are in the painting's own pixels (1672 x 941).
    void DrawScene()
    {
        if (!cover) return;
        float now = Time.unscaledTime;
        float scale = Mathf.Max(Screen.width / 1672f, Screen.height / 941f) * (1.03f + .008f * Mathf.Sin(now * .17f));
        Vector2 look = Vector2.zero;
        if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            look = new Vector2(Mathf.Clamp(mouse.x / Screen.width - .5f, -.5f, .5f),
                               Mathf.Clamp(.5f - mouse.y / Screen.height, -.5f, .5f));
        }
        var frame = new Rect((Screen.width - 1672 * scale) * .5f - look.x * 14 * scale,
            (Screen.height - 941 * scale) * .5f - look.y * 8 * scale, 1672 * scale, 941 * scale);
        Vector2 At(float x, float y) => new Vector2(frame.x + x * scale, frame.y + y * scale);
        Rect Around(float x, float y, float w, float h) =>
            new Rect(At(x, y) - new Vector2(w, h) * scale * .5f, new Vector2(w, h) * scale);
        GUI.DrawTexture(frame, cover, ScaleMode.StretchToFill);

        // Shafts of light fanning out of the open door.
        var door = At(1125, 590);
        var matrix = GUI.matrix;
        float[] angles = { -34f, -17f, 0f, 16f, 33f };
        for (int i = 0; i < angles.Length; i++)
        {
            float sway = Mathf.Sin(now * (.23f + i * .05f) + i * 2.1f);
            float strength = .11f + .07f * Mathf.Sin(now * (.6f + i * .13f) + i);
            GUI.matrix = matrix;
            // The beam texture hangs below the pivot, so positive angles lean left.
            GUIUtility.RotateAroundPivot(angles[i] + sway * 4f, door);
            Glow(beam, new Rect(door.x - 75 * scale, door.y, 150 * scale, (330 + i % 2 * 60) * scale),
                new Color(1f, .78f, .44f, strength));
        }
        GUI.matrix = matrix;

        float flame = .85f + .15f * Mathf.PerlinNoise(now * 3f, .5f);
        Glow(spot, Around(1125, 600, 330, 300), new Color(1f, .74f, .40f, .20f * flame));
        Glow(spot, Around(715, 600, 130, 130), new Color(1f, .80f, .48f, .42f * flame));
        Glow(spot, Around(1545, 600, 130, 130), new Color(1f, .80f, .48f, .42f * (1.7f - flame)));
        Glow(spot, Around(1125, 237, 110, 90), new Color(1f, .76f, .42f, .22f + .18f * Mathf.Sin(now * 1.1f)));

        if (fog)
        {
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, .38f);
            var band = new Rect(frame.x, At(0, 690).y, frame.width, 260 * scale);
            GUI.DrawTextureWithTexCoords(band, fog, new Rect(now * .012f, 0, 1.6f, 1));
            band.y += 40 * scale;
            GUI.DrawTextureWithTexCoords(band, fog, new Rect(-now * .018f + .37f, 0, 1.2f, 1));
            GUI.color = previous;
        }

        // Fireflies wander on slow looping paths and blink.
        for (int i = 0; i < 60; i++)
        {
            float a = i * 12.9898f, b = i * 78.233f;
            float x = 420f + Mathf.Repeat(i * 383.3f, 1220f) +
                Mathf.Sin(now * (.21f + i % 5 * .04f) + a) * 46f + Mathf.Sin(now * .53f + b) * 14f;
            float y = 520f + Mathf.Repeat(i * 197.7f, 360f) +
                Mathf.Cos(now * (.17f + i % 7 * .03f) + b) * 34f + Mathf.Sin(now * .71f + a) * 9f;
            float blink = Mathf.Clamp01(.45f + .75f * Mathf.Sin(now * (.9f + i % 4 * .35f) + a));
            float size = 2.6f + i % 3;
            Glow(spot, Around(x, y, size * 7, size * 7), new Color(1f, .82f, .35f, .45f * blink));
            Glow(spot, Around(x, y, size * 2, size * 2), new Color(1f, .97f, .75f, blink));
        }
        Glow(scrim, new Rect(0, 0, Screen.width, Screen.height), new Color(1, 1, 1, .72f));
    }

    // Flat button: an accent bar and a soft highlight slide in on hover.
    bool Button(Rect r, string label, bool centred = false, bool primary = false)
    {
        bool over = r.Contains(Event.current.mousePosition);
        hover.TryGetValue(label, out float h);
        if (Event.current.type == EventType.Repaint)
        {
            h = Mathf.MoveTowards(h, over ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            hover[label] = h;
            bool pressed = over && Mouse.current != null && Mouse.current.leftButton.isPressed;
            var v = r;
            if (pressed) { v.x += 4; v.y += 2; v.width -= 8; v.height -= 4; }
            Color colour;
            if (primary)
            {
                Fill(v, Color.Lerp(Gold, new Color(1f, .89f, .62f), h), 14);
                colour = Card;
            }
            else
            {
                Fill(v, new Color(1f, .96f, .88f, .06f + .10f * h), 14);
                Fill(v, new Color(1f, .96f, .88f, .10f + .30f * h), 14, 1f);
                colour = Color.Lerp(Ivory, Gold, h);
            }
            if (centred) Write(v, label, 27, colour);
            else
            {
                Fill(new Rect(v.x, v.y + v.height * (.5f - .32f * h), 4, v.height * .64f * h), Gold, 2);
                Write(new Rect(v.x + 28 + 12 * h, v.y, v.width - 40, v.height), label, 28, colour,
                    TextAnchor.MiddleLeft);
            }
        }
        if (Event.current.type == EventType.Repaint)
        {
            if (over && hovered.Add(label)) MuseumAudio.Hover();
            else if (!over) hovered.Remove(label);
        }
        if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
        MuseumAudio.Click();
        return true;
    }

    float VolumeRow(float y, string label, float value)
    {
        var track = new Rect(690, y + 22, 340, 6);
        var hit = new Rect(track.x - 14, y, track.width + 28, 50);
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            GUIUtility.hotControl = id;
        if (GUIUtility.hotControl == id)
        {
            if (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
            {
                value = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                e.Use();
            }
            else if (e.type == EventType.MouseUp) { GUIUtility.hotControl = 0; e.Use(); }
        }
        Write(new Rect(440, y, 240, 50), label, 25, Ivory, TextAnchor.MiddleLeft);
        Fill(track, new Color(1, 1, 1, .14f), 3);
        Fill(new Rect(track.x, track.y, track.width * value, track.height), Gold, 3);
        Fill(new Rect(track.x + track.width * value - 11, track.y - 8, 22, 22), Ivory, 11);
        Write(new Rect(1055, y, 105, 50), Mathf.RoundToInt(value * 100) + "%", 24, Muted, TextAnchor.MiddleRight);
        return value;
    }

    // Glassy card with a large soft shadow and a single accent line under the heading.
    void Panel(Rect r, string title)
    {
        for (int i = 4; i > 0; i--)
            Fill(new Rect(r.x - i * 6, r.y - i * 3 + 14, r.width + i * 12, r.height + i * 8),
                new Color(0, 0, 0, .10f), 28 + i * 6);
        Fill(r, new Color32(14, 24, 36, 236), 28);
        Fill(r, new Color(1f, .96f, .88f, .12f), 28, 1f);
        Write(new Rect(r.x + 30, r.y + 40, r.width - 60, 60), title, 42, Ivory, TextAnchor.MiddleCenter, true);
        Fill(new Rect(r.center.x - 28, r.y + 116, 56, 4), Gold, 2);
    }

    void OnGUI()
    {
        if (mode == Mode.Game || resetting) return;
        LoadMenu();
        GUI.depth = -100;
        if (mode != shownMode) { shownMode = mode; shownAt = Time.unscaledTime; }
        float enter = Mathf.SmoothStep(0, 1, (Time.unscaledTime - shownAt) / .35f);

        var previous = GUI.matrix;
        fade = 1f;
        if (mode == Mode.Story)
        {
            DrawStory();
            float unit = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width - 1600 * unit, Screen.height - 900 * unit, 0),
                Quaternion.identity, Vector3.one * unit);
            fade = Mathf.Clamp01(Time.unscaledTime - started - 1f);
            if (Button(new Rect(1340, 836, 220, 46), "Skip   [Space]", true)) Enter(Mode.Intro);
            GUI.matrix = previous;
            fade = 1f;
            return;
        }
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(5, 9, 22, 255));
        if (Event.current.type == EventType.Repaint) DrawScene();
        if (mode != Mode.Title) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.01f, .03f, .06f, .74f));

        float s = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * s) / 2, (Screen.height - 900 * s) / 2, 0),
            Quaternion.identity, Vector3.one * s);
        fade = enter;
        float slide = (1f - enter) * 24f;

        if (mode == Mode.Title) DrawTitle(slide);
        else if (mode == Mode.Pause) DrawPause(slide);
        else if (mode == Mode.Settings) DrawSettings(slide);
        else if (mode == Mode.Offer) DrawOffer(slide);
        else if (mode == Mode.Lost) DrawEnd(slide, "Memory lost", "Some choices refuse to be remembered.", "Try again");
        else if (mode == Mode.Won) DrawEnd(slide, "The End", "You chose how her story closes.", "Play again");
        else DrawIntro(slide);

        GUI.matrix = previous;
        fade = 1f;
    }

    void DrawTitle(float slide)
    {
        float x = 110 - slide;
        Write(new Rect(x, 175, 700, 100), "THE", 62, Ivory, TextAnchor.MiddleLeft, true);
        Write(new Rect(x, 249, 700, 130), "UNLIVED", 104, Gold, TextAnchor.MiddleLeft, true);
        Fill(new Rect(x + 4, 392, 120, 3), Gold, 2);
        Write(new Rect(x, 412, 600, 44), "Every choice leaves a life behind.", 27, Ivory, TextAnchor.MiddleLeft);
        if (Button(new Rect(x, 530, 390, 68), "Begin")) Enter(Mode.Story);
        if (Button(new Rect(x, 614, 390, 68), "Settings")) OpenSettings();
        if (Button(new Rect(x, 698, 390, 68), "Exit")) Quit();
    }

    void DrawPause(float slide)
    {
        var r = new Rect(550, 150 + slide, 500, 590);
        Panel(r, "Paused");
        if (Button(new Rect(600, r.y + 160, 400, 68), "Resume", true, true)) Resume();
        if (Button(new Rect(600, r.y + 250, 400, 68), "Settings", true)) OpenSettings();
        if (Button(new Rect(600, r.y + 340, 400, 68), "Restart from beginning", true)) Restart();
        if (Button(new Rect(600, r.y + 430, 400, 68), "Exit", true)) Quit();
        Write(new Rect(r.x, r.y + 526, r.width, 30), "Esc to return", 18, Muted);
    }

    void DrawEnd(float slide, string title, string line, string again)
    {
        var r = new Rect(550, 180 + slide, 500, 530);
        Panel(r, title);
        Write(new Rect(r.x + 40, r.y + 140, r.width - 80, 70), line, 22, Muted);
        if (Button(new Rect(600, r.y + 236, 400, 68), again + "   [Enter]", true, true)) Restart();
        if (Button(new Rect(600, r.y + 326, 400, 68), "Main menu   [Esc]", true)) MainMenu();
        if (Button(new Rect(600, r.y + 416, 400, 68), "Exit", true)) Quit();
    }

    void DrawSettings(float slide)
    {
        Panel(new Rect(390, 170 + slide, 820, 560), "Settings");
        masterVolume = VolumeRow(350 + slide, "Master volume", masterVolume);
        effectsVolume = VolumeRow(430 + slide, "Sound effects", effectsVolume);
        musicVolume = VolumeRow(510 + slide, "Music", musicVolume);
        ApplyAudio();
        if (Button(new Rect(440, 630 + slide, 330, 64), "Reset defaults", true))
        { masterVolume = 1; effectsVolume = .85f; musicVolume = .7f; ApplyAudio(); }
        if (Button(new Rect(830, 630 + slide, 330, 64), "Back", true, true)) CloseSettings();
    }

    // The publisher's letter: folded paper, letterhead, typewritten text, signature and wax seal.
    void DrawOffer(float slide)
    {
        var sheet = new Rect(481, 34 + slide, 638, 760);
        for (int i = 3; i > 0; i--)
            Fill(new Rect(sheet.x + 8 - i * 7, sheet.y + 18 - i * 3, sheet.width - 16 + i * 14, sheet.height - 16 + i * 8),
                new Color(0, 0, 0, .14f), 14 + i * 6);
        if (paper) Picture(sheet, paper, fade); else Fill(sheet, Paper, 6);

        var faded = new Color32(112, 88, 62, 255);
        Write(new Rect(sheet.x, sheet.y + 58, sheet.width, 46), "W E S T B R I D G E", 34, Ink,
            TextAnchor.MiddleCenter, true);
        text.fontStyle = FontStyle.Italic;
        Write(new Rect(sheet.x, sheet.y + 102, sheet.width, 30), "Publishing House  \u00b7  London", 19, faded,
            TextAnchor.MiddleCenter, true);
        text.fontStyle = FontStyle.Normal;
        Fill(new Rect(sheet.x + 70, sheet.y + 142, sheet.width - 140, 2), faded);
        Fill(new Rect(sheet.x + 70, sheet.y + 147, sheet.width - 140, 1), faded);

        const string greeting = "Dear Lucia,";
        string body = offerText ?? "";
        if (body.StartsWith(greeting)) body = body.Substring(greeting.Length).Trim();
        Typed(new Rect(sheet.x + 70, sheet.y + 198, sheet.width - 140, 40), greeting, 27);
        Typed(new Rect(sheet.x + 70, sheet.y + 258, sheet.width - 140, 240), body, 27);
        Typed(new Rect(sheet.x + 70, sheet.y + 508, 320, 36), "Yours faithfully,", 24);

        text.font = script;
        text.fontSize = 36;
        text.alignment = TextAnchor.UpperLeft;
        text.normal.textColor = Faded(new Color32(38, 52, 92, 255));
        GUI.Label(new Rect(sheet.x + 70, sheet.y + 548, 360, 80), "The Editors", text);
        if (seal) Picture(new Rect(sheet.x + 428, sheet.y + 540, 124, 124), seal, fade);

        if (Button(new Rect(610, 818 + slide, 380, 58), "Put the letter away   [E]", true, true)) FinishOffer();
    }

    void Typed(Rect r, string value, int size)
    {
        text.font = typewriter;
        text.fontSize = size;
        text.alignment = TextAnchor.UpperLeft;
        text.normal.textColor = Faded(Ink);
        GUI.Label(r, value, text);
    }

    void DrawIntro(float slide)
    {
        float age = Time.unscaledTime - started;
        int page = age < 10 ? 0 : age < 20 ? 1 : 2;
        var r = new Rect(360, 140 + slide, 880, 620);
        Panel(r, "Before you enter");
        if (page < 2)
            Write(new Rect(r.x + 80, r.y + 175, r.width - 160, 240), page == 0
                ? "Jason enters a museum of lives that could have been.\n\nLucia's decision changed everything."
                : "Explore both realities. Compare what Lucia left behind.\n\nRestore three memories to reach the final exhibition.",
                29, Ivory);
        else
        {
            var keys = new[] { "WASD", "Move", "SHIFT", "Sprint", "SPACE", "Jump", "E", "Interact",
                "Q", "Anchor", "J", "Journal", "Z", "Zoom", "H", "Echo guide", "ESC", "Pause" };
            for (int i = 0; i < 9; i++)
            {
                float kx = r.x + 75 + i % 3 * 255, ky = r.y + 185 + i / 3 * 76;
                Fill(new Rect(kx, ky, 92, 48), new Color(1, 1, 1, .07f), 8);
                Fill(new Rect(kx, ky, 92, 48), Gold, 8, 1.5f);
                Write(new Rect(kx, ky, 92, 48), keys[i * 2], 21, Gold);
                Write(new Rect(kx + 104, ky, 150, 48), keys[i * 2 + 1], 23, Ivory, TextAnchor.MiddleLeft);
            }
        }
        // Three page markers and the time left.
        for (int i = 0; i < 3; i++)
            Fill(new Rect(752 + i * 36, r.y + 440, 24, 6), i == page ? Gold : new Color(1, 1, 1, .2f), 3);
        Fill(new Rect(r.x + 80, r.y + 478, r.width - 160, 3), new Color(1, 1, 1, .1f));
        Fill(new Rect(r.x + 80, r.y + 478, (r.width - 160) * Mathf.Clamp01(age / 30f), 3), Gold);
        if (Button(new Rect(590, r.y + 510, 420, 68), page < 2 ? "Next   [Space]" : "Begin   [Space]", true, true)) NextIntroPage();
    }
}
