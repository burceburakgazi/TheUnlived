using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Easter egg found" card sliding in at the top right. Has its own canvas so it also shows over pop-ups.
public sealed class MuseumEggPanel : MonoBehaviour
{
    const float Seconds = 6.5f;
    readonly Queue<string[]> queue = new Queue<string[]>();
    RectTransform card;
    CanvasGroup group;
    TMP_Text header, title, line;
    float shownAt = -100f;

    public void Show(string count, string name, string detail)
    {
        // Pressing again while the same card is up or waiting must not stack copies.
        if (Time.unscaledTime - shownAt < Seconds && title.text == name) return;
        foreach (var waiting in queue)
            if (waiting[1] == name) return;
        queue.Enqueue(new[] { count, name, detail });
    }

    public void Build(TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
    {
        var canvas = new GameObject("Easter egg canvas", typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(transform, false);
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 200;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        card = Box(canvas.transform, "Card", new Vector2(520, 190), Color.white);
        card.anchorMin = card.anchorMax = card.pivot = Vector2.one;
        MuseumTheme.Card(card.GetComponent<Image>(), MuseumTheme.Glass, MuseumTheme.Line);
        group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        var accent = Box(card, "Accent", new Vector2(5, 138), MuseumTheme.Gold);
        accent.anchoredPosition = new Vector2(-238, 0);
        header = Write(bodyFont, 62, 18, MuseumTheme.Gold);
        title = Write(titleFont, 24, 32, MuseumTheme.Ivory);
        line = Write(bodyFont, -38, 21, new Color(.78f, .82f, .84f));
        line.rectTransform.sizeDelta = new Vector2(440, 76);
    }

    static RectTransform Box(Transform parent, string name, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    TMP_Text Write(TMP_FontAsset font, float y, float size, Color color)
    {
        var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(card, false);
        text.rectTransform.anchoredPosition = new Vector2(12, y);
        text.rectTransform.sizeDelta = new Vector2(440, 40);
        if (font) text.font = font;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14;
        text.fontSizeMax = size;
        text.raycastTarget = false;
        return text;
    }

    void Update()
    {
        if (!card) return;
        float age = Time.unscaledTime - shownAt;
        if (age > Seconds && queue.Count > 0 && !MuseumFlow116.Protected)
        {
            var next = queue.Dequeue();
            header.text = "EASTER EGG FOUND    " + next[0];
            title.text = next[1];
            line.text = next[2];
            shownAt = Time.unscaledTime;
            age = 0f;
            MuseumFlow116.Sound("Shimmer", .7f);
        }
        float shown = Mathf.SmoothStep(0, 1, age / .45f) * Mathf.SmoothStep(0, 1, (Seconds - age) / .45f);
        group.alpha = shown;
        // Sits below the hearts.
        card.anchoredPosition = new Vector2(Mathf.Lerp(540f, -32f, shown), -150f);
    }
}
