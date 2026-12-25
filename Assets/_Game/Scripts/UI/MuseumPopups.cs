using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// Mouse support for the in-game pop-ups. A click "presses" the same key the pop-up already
// listens to, so puzzle and story logic stays untouched.
[DisallowMultipleComponent]
public sealed class MuseumPopups : MonoBehaviour
{
    private struct Action
    {
        public string label;
        public Key key;
        public float x, y, width;   // fractions of the screen; (x, y) is the centre, y from the top
    }

    private static readonly Color Gold = new Color32(222, 186, 116, 255);
    private static readonly Color Ivory = new Color32(246, 238, 220, 255);
    private static readonly Color Night = new Color32(10, 20, 30, 245);

    private readonly List<Action> actions = new List<Action>();
    private LuciaJournal journal;
    private LuciaStationClock clock;
    private LuciaLastWord word;
    private LuciaFinalLetter letter;
    private LuciaEvidencePanel evidence;
    private CuratorContainment containment;
    private MouseLook look;
    private bool lookDisabled, releaseKey, open;
    private Vector2 pointer;       // screen pixels, y from the bottom
    private string hovered;
    private float nextSearch;
    private GUIStyle text;
    private Texture2D arrow;

    private void Start()
    {
        journal = Object.FindAnyObjectByType<LuciaJournal>();
        clock = Object.FindAnyObjectByType<LuciaStationClock>();
        word = Object.FindAnyObjectByType<LuciaLastWord>();
        containment = Object.FindAnyObjectByType<CuratorContainment>();
        look = Object.FindAnyObjectByType<MouseLook>();
        if (journal) evidence = journal.GetComponentInChildren<LuciaEvidencePanel>(true);
        if (journal && journal.inspection) MuseumTheme.Letter(journal.inspection.Panel);
        // Gameplay cards: cup notes, clue notes and Echo's caption.
        if (journal && journal.desk && journal.desk.note)
            foreach (var image in journal.desk.note.GetComponentsInChildren<Image>(true))
                if (image.name != "Edge" && image.rectTransform.rect.height >= 60f)
                    MuseumTheme.Card(image, MuseumTheme.Glass, MuseumTheme.Line);
        if (evidence && evidence.group)
            MuseumTheme.Card(evidence.group.GetComponent<Image>(), MuseumTheme.Glass, MuseumTheme.Line);
        var echo = Object.FindAnyObjectByType<LuciaEcho111>(FindObjectsInactive.Include);
        if (echo && echo.caption)
            MuseumTheme.Card(echo.caption.transform.parent.GetComponent<Image>(), MuseumTheme.Glass, MuseumTheme.Line);
    }

    private void Add(string label, Key key, float x, float y, float width = .17f)
    {
        actions.Add(new Action { label = label, key = key, x = x, y = y, width = width });
    }

    // Which pop-up is on screen, and what can be done in it.
    private bool Collect()
    {
        actions.Clear();
        if (MuseumFlow116.Protected) return false;
        if (!letter && Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + .5f;
            letter = Object.FindAnyObjectByType<LuciaFinalLetter>();
        }
        int page = letter ? letter.PopupPage : 0;
        if (page == 1) { Add("Back   [Esc]", Key.Escape, .30f, .89f); Add("Continue   [E]", Key.E, .70f, .89f); }
        else if (page == 2) { Add("Previous   [A]", Key.A, .30f, .89f); Add("Close   [E]", Key.E, .70f, .89f); }
        else if (page == 3) Add("Credits   [E]", Key.E, .73f, .89f);
        else if (page == 4) Add("Skip credits   [Space]", Key.Space, .5f, .865f, .22f);
        else if (page == 5) Add("Exit   [Esc]", Key.Escape, .5f, .865f);
        else if (containment && containment.InEntrance) Add("Skip   [Space]", Key.Space, .88f, .08f, .15f);
        else if (journal && journal.IsOpen) Add("Close   [J]", Key.J, .91f, .055f, .13f);
        else if (journal && journal.inspection && journal.inspection.IsOpen && !journal.inspection.IsAnimating)
            Add("Close   [E]", Key.E, .5f, .945f);
        else if (word && word.Active) Add("Back   [Esc]", Key.Escape, .085f, .055f, .13f);
        bool keycaps = clock && clock.Active && clock.keyCaps != null;
        return actions.Count > 0 || keycaps || (word && word.Active);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (releaseKey && keyboard != null)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            releaseKey = false;
        }

        bool wasOpen = open;
        open = Collect();
        Dress();
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        var mouse = Mouse.current;
        if (!open || mouse == null)
        {
            hovered = null;
            RestoreLook();
            return;
        }

        // Most pop-ups keep the cursor locked, so they get their own pointer.
        if (!wasOpen) pointer = new Vector2(Screen.width * .5f, Screen.height * .35f);
        if (locked)
        {
            pointer += mouse.delta.ReadValue();
            pointer.x = Mathf.Clamp(pointer.x, 0, Screen.width);
            pointer.y = Mathf.Clamp(pointer.y, 0, Screen.height);
            if (look && look.enabled) { look.enabled = false; lookDisabled = true; }
        }
        else pointer = mouse.position.ReadValue();

        string over = null;
        Key key = Key.None;
        var top = new Vector2(pointer.x, Screen.height - pointer.y);
        foreach (var action in actions)
            if (Area(action).Contains(top)) { over = action.label; key = action.key; }

        if (clock && clock.Active && clock.keyCaps != null)
        {
            Key[] caps = { Key.A, Key.D, Key.S, Key.W, Key.E, Key.Escape };
            for (int i = 0; i < clock.keyCaps.Length && i < caps.Length; i++)
            {
                var cap = clock.keyCaps[i];
                if (!cap || !RectTransformUtility.RectangleContainsScreenPoint(cap, pointer, null)) continue;
                over = cap.name;
                key = caps[i];
            }
        }
        // The word book's gold button already reacts to clicks; it only needs hover feedback.
        if (word && word.Active && word.ActionButton &&
            RectTransformUtility.RectangleContainsScreenPoint(word.ActionButton, pointer, null))
            over = "word action";

        if (over != null && over != hovered) MuseumAudio.Hover();
        hovered = over;

        if (over != null && key != Key.None && keyboard != null && mouse.leftButton.wasPressedThisFrame)
        {
            MuseumAudio.Click();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            releaseKey = true;
        }
    }

    private void Dress()
    {
        // Short notes that fade by themselves: clue cards and the desk note.
        if (evidence && evidence.group) MuseumSkin.Apply(evidence.group.gameObject, false);
        if (journal && journal.desk && journal.desk.note) MuseumSkin.Apply(journal.desk.note.gameObject, false);
        if (letter && letter.Open) MuseumSkin.Apply(letter.Page);
        if (journal && journal.IsOpen) MuseumSkin.Apply(journal.page);
        // The inspection panel already animates itself, so it only gets the rounded corners.
        if (journal && journal.inspection && journal.inspection.IsOpen)
            MuseumSkin.Apply(journal.inspection.Panel, false);
        if (clock && clock.Active) MuseumSkin.Apply(clock.overlay);
        if (word && word.Active) MuseumSkin.Apply(word.overlay);
    }

    private static Rect Area(Action a)
    {
        float width = a.width * Screen.width, height = Screen.height * .062f;
        return new Rect(a.x * Screen.width - width * .5f, a.y * Screen.height - height * .5f, width, height);
    }

    private void RestoreLook()
    {
        if (!lookDisabled) return;
        lookDisabled = false;
        if (look) look.enabled = true;
    }

    private static void Fill(Rect r, Color c, float radius, float border = 0)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, border, radius);
    }

    private void OnGUI()
    {
        if (!open || Event.current.type != EventType.Repaint) return;
        GUI.depth = -200;
        if (text == null) text = new GUIStyle { alignment = TextAnchor.MiddleCenter };
        text.fontSize = Mathf.RoundToInt(Screen.height * .024f);

        foreach (var action in actions)
        {
            var r = Area(action);
            bool over = hovered == action.label;
            if (over) { r.x -= 6; r.y -= 3; r.width += 12; r.height += 6; }
            Fill(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .35f), 12);
            Fill(r, over ? Gold : Night, 12);
            Fill(r, Gold, 12, 1.5f);
            text.normal.textColor = over ? (Color)Night : Ivory;
            GUI.Label(r, action.label, text);
        }

        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (!arrow) arrow = Dot();
        float size = hovered != null ? 26 : 18;
        GUI.DrawTexture(new Rect(pointer.x - size * .5f, Screen.height - pointer.y - size * .5f, size, size), arrow);
    }

    // A small gold ring with a dark edge, readable on both paper and night backgrounds.
    private static Texture2D Dot()
    {
        const int n = 48;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n * .5f) / (n * .5f);
            Color c = d < .62f ? Gold : new Color(.03f, .05f, .08f);
            c.a = Mathf.Clamp01((.95f - d) * 12f);
            t.SetPixel(x, y, c);
        }
        t.Apply();
        return t;
    }

    private void OnDisable() => RestoreLook();

    private void OnDestroy()
    {
        if (arrow) Destroy(arrow);
    }
}
