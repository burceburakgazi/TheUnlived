using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The four credit cards after the ending text, then the win screen.
public sealed class LuciaCredits : MonoBehaviour
{
    LuciaJournal journal;
    CanvasGroup curtain, card;
    TMP_Text section, feature, note, skip;
    float started;
    int result, creditIndex = -1;

    public bool Rolling => curtain;
    public bool Done { get; private set; }

    public void Begin(LuciaJournal owner, int side)
    {
        journal = owner;
        result = side;
        started = Time.unscaledTime;
    }

    // Driven by the letter, so the credits only advance while it is open.
    public void Tick(Keyboard k)
    {
        float age = Time.unscaledTime - started;
        if (!curtain)
        {
            if (age < 12f && !(age > .4f && k != null && k.eKey.wasPressedThisFrame)) return;
            Build();
            started = Time.unscaledTime;
            age = 0;
        }
        curtain.alpha = Mathf.Clamp01(age / .8f);
        if (!Done && age > .8f && k != null && k.spaceKey.wasPressedThisFrame)
        {
            started = Time.unscaledTime - 15;
            age = 15;
        }
        int index = Mathf.Min(3, (int)(age / 5f));
        float phase = age - index * 5f;
        card.alpha = Mathf.SmoothStep(0, 1, Mathf.Min(phase, index == 3 ? 1 : 5 - phase) / .75f);
        if (index != creditIndex) Show(creditIndex = index);
        // After the last credit card, hand over to the win screen.
        if (Done && age >= 18f) MuseumFlow116.Win();
    }

    void Show(int index)
    {
        if (index == 0)
        {
            section.text = "THE WINDOW THAT STAYED LIT";
            feature.text = "The Unlived";
            note.text = result < 0 ? "Jason left the museum at dawn." : "The light in the bookshop never went out.";
        }
        else if (index == 1)
        {
            section.text = "GAME DESIGN & DEVELOPMENT";
            feature.font = journal.goal.font;
            feature.text = string.IsNullOrWhiteSpace(journal.creditName) ? "Burçe" : journal.creditName;
            note.text = "Created with Unity";
        }
        else if (index == 2)
        {
            section.text = "THE MEMORY ARCHIVE";
            feature.font = journal.world.font;
            feature.text = "Lucia & Jason";
            note.text = journal.countLabel.text;
        }
        else
        {
            feature.font = journal.world.font;
            section.text = "THE UNLIVED";
            feature.text = "The End";
            note.text = "Thank you for playing.";
            skip.text = "";
            Done = true;
        }
    }

    void Build()
    {
        // The life with Lucia keeps the warm theme that started with the choice.
        if (result < 0) MuseumFlow116.Music("Accept");
        var root = new GameObject("The Unlived - Credits", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        var screen = root.GetComponent<Canvas>();
        screen.renderMode = RenderMode.ScreenSpaceOverlay;
        screen.sortingOrder = 32000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        curtain = root.GetComponent<CanvasGroup>();
        curtain.alpha = 0;
        var night = new Color32(8, 13, 23, 255);
        var gold = new Color32(229, 193, 127, 255);
        var accent = result < 0 ? new Color32(113, 212, 194, 255) : new Color32(204, 162, 234, 255);
        var ivory = new Color32(248, 238, 211, 255);
        var sheet = Panel(root.transform, Vector2.zero, Vector2.one, night);
        Panel(sheet, new Vector2(.045f, .073f), new Vector2(.955f, .075f), gold);
        Panel(sheet, new Vector2(.045f, .925f), new Vector2(.955f, .927f), gold);
        foreach (float x in new[] { .045f, .955f })
        foreach (float y in new[] { .074f, .926f })
        {
            var mark = Panel(sheet, new Vector2(x, y), new Vector2(x, y), gold);
            mark.sizeDelta = Vector2.one * 12;
            mark.localRotation = Quaternion.Euler(0, 0, 45);
        }
        Line(sheet, result < 0 ? "I    /    ACCEPTANCE" : "II    /    PRESERVATION", .79f, .9f, 30, accent, true);
        var content = Panel(sheet, Vector2.zero, Vector2.one, Color.clear);
        card = content.gameObject.AddComponent<CanvasGroup>();
        section = Line(content, "", .625f, .72f, 34, gold, true);
        feature = Line(content, "", .405f, .62f, 92, ivory, true);
        note = Line(content, "", .24f, .39f, 36, ivory, false);
        skip = Line(sheet, "", .095f, .18f, 26, gold, false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    static RectTransform Panel(Transform parent, Vector2 lo, Vector2 hi, Color color)
    {
        var go = new GameObject("Credits", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = lo;
        rect.anchorMax = hi;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    TMP_Text Line(Transform parent, string value, float low, float high, int size, Color ink, bool serif)
    {
        var t = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        var r = t.rectTransform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(.07f, low);
        r.anchorMax = new Vector2(.93f, high);
        r.offsetMin = r.offsetMax = Vector2.zero;
        t.font = serif ? journal.world.font : journal.goal.font;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = size;
        t.raycastTarget = false;
        t.text = value;
        t.color = ink;
        return t;
    }

    void OnDestroy()
    {
        if (curtain) Destroy(curtain.gameObject);
    }
}
