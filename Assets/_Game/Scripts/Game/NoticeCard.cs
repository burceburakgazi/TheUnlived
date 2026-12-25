using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A small card that fades in and out; used for area names and the throw prompt.
public sealed class NoticeCard : MonoBehaviour
{
    CanvasGroup group;
    TMP_Text text;
    float until;

    public static NoticeCard Create(Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, TMP_FontAsset font)
    {
        var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvas.transform.SetParent(parent, false);
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 30;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var back = new GameObject("Back", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = back.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        back.raycastTarget = false;
        MuseumTheme.Card(back, MuseumTheme.Glass, MuseumTheme.Line);

        var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.sizeDelta = size - new Vector2(40, 16);
        if (font) label.font = font;
        label.alignment = TextAlignmentOptions.Center;
        label.color = MuseumTheme.Ivory;
        label.fontSize = 30;
        label.raycastTarget = false;

        var card = canvas.AddComponent<NoticeCard>();
        card.group = canvas.GetComponent<CanvasGroup>();
        card.group.alpha = 0f;
        card.text = label;
        return card;
    }

    public void Show(string value, float seconds)
    {
        text.text = value;
        until = Time.unscaledTime + seconds;
    }

    public void Hide() => until = 0f;

    void Update()
    {
        bool visible = Time.unscaledTime < until && !MuseumFlow116.Protected && Time.timeScale > 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 3f);
    }
}
