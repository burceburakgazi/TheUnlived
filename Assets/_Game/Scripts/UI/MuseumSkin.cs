using UnityEngine;
using UnityEngine.UI;

// Restyles a pop-up that was built from flat rectangles: rounded corners and a soft fade-in.
// Layout, text and puzzle logic are left as they are.
[DisallowMultipleComponent]
public sealed class MuseumSkin : MonoBehaviour
{
    private CanvasGroup group;
    private bool fade, styled;
    private float shownAt;

    public static void Apply(GameObject popup, bool fadeIn = true)
    {
        if (!popup || popup.GetComponent<MuseumSkin>()) return;
        var skin = popup.AddComponent<MuseumSkin>();
        skin.fade = fadeIn;
        skin.Show();
    }

    private void OnEnable()
    {
        if (styled) Show();
    }

    private void Show()
    {
        styled = true;
        Round();
        if (!fade) return;
        if (!group) group = GetComponent<CanvasGroup>();
        if (!group) group = gameObject.AddComponent<CanvasGroup>();
        shownAt = Time.unscaledTime;
        group.alpha = 0f;
    }

    private void Update()
    {
        if (fade && group && group.alpha < 1f)
            group.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - shownAt) / .25f);
    }

    private void Round()
    {
        foreach (var image in GetComponentsInChildren<Image>(true))
        {
            if (image.sprite) continue;
            var size = image.rectTransform.rect.size;
            // Skip hairlines and ticks, and full-screen backdrops which must reach the edges.
            if (Mathf.Min(size.x, size.y) < 40f || (size.x > 1780f && size.y > 1000f)) continue;
            MuseumTheme.Rounded(image);
        }
    }
}
