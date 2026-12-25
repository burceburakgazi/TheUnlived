using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared look for the in-game UI: high-resolution rounded glass cards with a hairline edge.
public static class MuseumTheme
{
    public static readonly Color Glass = new Color32(12, 21, 33, 232);
    public static readonly Color Line = new Color32(255, 244, 222, 38);
    public static readonly Color Gold = new Color32(222, 186, 116, 255);
    public static readonly Color Ivory = new Color32(246, 238, 220, 255);
    public static readonly Color Ink = new Color32(48, 36, 30, 255);
    public static readonly Color Mint = new Color32(132, 226, 205, 255);
    public static readonly Color Coral = new Color32(240, 112, 122, 255);

    // Drawn four times larger than shown, so corners stay smooth on high-resolution screens.
    private const int Size = 256, Radius = 72;
    private const float Density = 400f;
    private static Sprite round, ring;

    public static Sprite Round => round ? round : round = Build(0f);
    private static Sprite Ring => ring ? ring : ring = Build(6f);

    private static Sprite Build(float thickness)
    {
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float dx = Mathf.Max(0f, Mathf.Max(Radius - (x + .5f), x + .5f - (Size - Radius)));
            float dy = Mathf.Max(0f, Mathf.Max(Radius - (y + .5f), y + .5f - (Size - Radius)));
            float inside = dx > 0f || dy > 0f ? Radius - Mathf.Sqrt(dx * dx + dy * dy)
                : Mathf.Min(x + .5f, y + .5f, Size - x - .5f, Size - y - .5f);
            float alpha = Mathf.Clamp01(inside + .5f);
            if (thickness > 0f) alpha *= Mathf.Clamp01(thickness - inside + .5f);
            pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, Density, 0,
            SpriteMeshType.FullRect, Vector4.one * (Radius + 8));
    }

    // Slow A-minor theme over rain for the title screen and opening. Sixteen seconds, seamless loop:
    // notes and rain that run past the end wrap round to the start.
    public static AudioClip IntroMusic()
    {
        const int rate = 32000, seconds = 16;
        var data = new float[rate * seconds];

        void Note(float at, float midi, float length, float volume, float attack)
        {
            float hz = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
            int start = (int)(at * rate), count = (int)(length * rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate, phase = 2f * Mathf.PI * hz * t;
                float envelope = Mathf.Clamp01(t / attack) * Mathf.Exp(-2.2f * t / length) *
                                 Mathf.Clamp01((length - t) / (length * .25f));
                float tone = Mathf.Sin(phase) + .35f * Mathf.Sin(phase * 2f) * Mathf.Exp(-2f * t) +
                             .12f * Mathf.Sin(phase * 3f) * Mathf.Exp(-3f * t);
                data[(start + i) % data.Length] += tone * envelope * volume;
            }
        }

        // Am - F - Dm - E, four seconds each: low pad, then broken chord.
        int[][] chords =
        {
            new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 },
            new[] { 38, 57, 62, 65 }, new[] { 40, 56, 59, 64 }
        };
        for (int bar = 0; bar < chords.Length; bar++)
        {
            var chord = chords[bar];
            Note(bar * 4f, chord[0], 5f, .15f, 1.2f);
            Note(bar * 4f, chord[0] + 12, 5f, .06f, 1.6f);
            for (int step = 0; step < 6; step++)
                Note(bar * 4f + step * .62f, chord[1 + (step < 3 ? step : 5 - step)], 1.8f, .07f, .02f);
        }
        float[] melody = { 76, 72, 74, 72, 69, 74, 71, 68 };
        float[] when = { .4f, 2.9f, 4.4f, 6.9f, 8.4f, 10.9f, 12.4f, 14.6f };
        for (int i = 0; i < melody.Length; i++) Note(when[i], melody[i], 2.8f, .13f, .01f);

        // A soft room echo, then rain.
        int delay = (int)(.37f * rate);
        var dry = (float[])data.Clone();
        var random = new System.Random(17);
        float rain = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            data[i] += dry[(i - delay + data.Length) % data.Length] * .28f;
            rain += ((float)random.NextDouble() * 2f - 1f - rain) * .22f;
            data[i] = Mathf.Clamp(data[i] + rain * .05f, -1f, 1f);
        }
        var clip = AudioClip.Create("Intro theme", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Rounded(Image image)
    {
        if (!image) return;
        image.sprite = Round;
        image.type = Image.Type.Sliced;
    }

    public static void Card(Image image, Color fill, Color edge)
    {
        if (!image) return;
        Rounded(image);
        image.color = fill;
        if (image.transform.Find("Edge")) return;
        var line = new GameObject("Edge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        line.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = (RectTransform)line.transform;
        rect.SetParent(image.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var border = line.GetComponent<Image>();
        border.sprite = Ring;
        border.type = Image.Type.Sliced;
        border.color = edge;
        border.raycastTarget = false;
    }

    // Turns the dark inspection panel into a sheet of Lucia's letter paper.
    public static void Letter(GameObject background)
    {
        if (!background) return;
        var content = background.transform.Find("MemoryContent") as RectTransform;
        var paper = Resources.Load<Texture2D>("Menu/Paper");
        if (!content || !paper) return;

        content.sizeDelta = new Vector2(780, 890);
        content.anchoredPosition = new Vector2(0, 34);
        var sheet = content.GetComponent<Image>();
        sheet.sprite = Sprite.Create(paper, new Rect(0, 0, paper.width, paper.height), Vector2.one * .5f);
        sheet.type = Image.Type.Simple;
        sheet.color = Color.white;

        foreach (var name in new[] { "ArtDecoTexture", "ArtDecoFrame", "ArtDecoDivider",
                     "MemoryArchiveHeader", "MemoryClosePrompt" })
        {
            var old = content.Find(name);
            if (old) old.gameObject.SetActive(false);
        }

        Place(content, "MemoryTitle", new Vector2(0, 310), new Vector2(640, 110), 50,
            TextAlignmentOptions.Center);
        Place(content, "MemoryDescription", new Vector2(0, -30), new Vector2(610, 520), 37,
            TextAlignmentOptions.Left);

        var rule = new GameObject("Rule", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        rule.rectTransform.SetParent(content, false);
        rule.rectTransform.anchoredPosition = new Vector2(0, 248);
        rule.rectTransform.sizeDelta = new Vector2(600, 2);
        rule.color = new Color32(112, 88, 62, 200);
        rule.raycastTarget = false;

        var wax = Resources.Load<Texture2D>("Menu/Seal");
        if (!wax) return;
        var seal = new GameObject("Wax seal", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        seal.rectTransform.SetParent(content, false);
        seal.rectTransform.anchoredPosition = new Vector2(235, -325);
        seal.rectTransform.sizeDelta = new Vector2(130, 130);
        seal.texture = wax;
        seal.raycastTarget = false;
    }

    private static void Place(Transform parent, string name, Vector2 at, Vector2 size, float font,
        TextAlignmentOptions align)
    {
        var child = parent.Find(name);
        if (!child) return;
        var rect = (RectTransform)child;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        var text = child.GetComponent<TMP_Text>();
        if (!text) return;
        text.color = Ink;
        text.alignment = align;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24;
        text.fontSizeMax = font;
    }
}
