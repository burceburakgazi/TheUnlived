using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Full-screen fade used when the Curator takes a heart.
public sealed class ScreenDip
{
    readonly Image curtain;

    public ScreenDip(Transform owner)
    {
        var overlay = new GameObject("Capture transition", typeof(RectTransform), typeof(Canvas));
        overlay.transform.SetParent(owner, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        curtain = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var r = curtain.rectTransform;
        r.SetParent(overlay.transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        curtain.raycastTarget = false;
    }

    public IEnumerator Fade(float from, float to, float duration)
    {
        curtain.gameObject.SetActive(true);
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            curtain.color = new Color(.04f, .013f, .075f, Mathf.SmoothStep(from, to, t / duration));
            yield return null;
        }
        curtain.color = new Color(.04f, .013f, .075f, to);
        if (to <= 0) curtain.gameObject.SetActive(false);
    }

    public void Clear()
    {
        if (curtain) curtain.gameObject.SetActive(false);
    }
}
