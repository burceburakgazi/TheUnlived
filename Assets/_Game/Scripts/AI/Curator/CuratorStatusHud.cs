using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CuratorStatus { Hidden, Patrol, Chase, Safe, Protected }

// The Curator banner and entrance caption. Draws only when the containment reports a change.
public sealed class CuratorStatusHud : MonoBehaviour
{
    CuratorContainment source;
    TMP_Text badge, caption;
    TMP_FontAsset font;
    Transform parent;

    public void Build(CuratorContainment containment, LuciaJournal journal, int lives)
    {
        source = containment;
        font = journal.goal.font;
        parent = journal.hud.transform.parent;
        badge = Banner(new Vector2(.762f, .888f), new Vector2(.978f, .962f), 27);
        caption = Banner(new Vector2(.19f, .10f), new Vector2(.81f, .22f), 36);
        gameObject.AddComponent<CuratorHeartsHud>().Build(containment, (RectTransform)badge.transform.parent, badge, lives);
        Status(CuratorStatus.Hidden, 0);
        Caption(null);
        source.StatusChanged += Status;
        source.CaptionChanged += Caption;
    }

    TMP_Text Banner(Vector2 min, Vector2 max, int size)
    {
        var go = new GameObject("Curator status", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var back = go.GetComponent<Image>();
        back.raycastTarget = false;
        MuseumTheme.Card(back, MuseumTheme.Glass, MuseumTheme.Line);

        var label = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        var t = label.rectTransform;
        t.SetParent(rect, false);
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.offsetMin = new Vector2(8, 3);
        t.offsetMax = new Vector2(-8, -3);
        label.font = font;
        label.color = new Color32(255, 220, 150, 255);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = 15;
        return label;
    }

    void Status(CuratorStatus status, int seconds)
    {
        badge.transform.parent.gameObject.SetActive(status != CuratorStatus.Hidden);
        badge.text = status == CuratorStatus.Protected ? (seconds > 0 ? "PROTECTED  " + seconds + "s" : "PROTECTED")
            : status == CuratorStatus.Safe ? "SAFE ZONE"
            : status == CuratorStatus.Chase ? "CHASE" : "ON PATROL";
        badge.color = status == CuratorStatus.Protected || status == CuratorStatus.Safe ? MuseumTheme.Mint
            : status == CuratorStatus.Chase ? MuseumTheme.Coral : MuseumTheme.Gold;
    }

    void Caption(string words)
    {
        if (!caption) return;
        caption.transform.parent.gameObject.SetActive(words != null);
        if (words != null) caption.text = words;
    }

    void OnDestroy()
    {
        if (!source) return;
        source.StatusChanged -= Status;
        source.CaptionChanged -= Caption;
    }
}
