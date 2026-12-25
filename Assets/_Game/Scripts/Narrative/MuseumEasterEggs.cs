using UnityEngine;
using UnityEngine.InputSystem;

// Registry of the eight secrets: remembers what was found and announces it on the card.
// The objects themselves live in the components under Narrative/Eggs.
public sealed class MuseumEasterEggs : MonoBehaviour
{
    public enum Egg { Coffee, Radio, Shelf, Artist, Ticket, Echo, Curator, SecondChances }

    // Kept for the whole play session, so a restart from the pause menu does not reset the count.
    static int found;
    static MuseumEasterEggs instance;

    EggBook book;
    MuseumEggPanel panel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { found = 0; }

    public static bool Has(Egg egg) => (found & 1 << (int)egg) != 0;

    public static void Found(Egg egg)
    {
        if (!instance) return;
        if (!instance.book)
        {
            Debug.LogWarning("EASTER EGGS: Resources/Data/EggBook could not be loaded.");
            return;
        }
        // Interacting again shows the card again, so a secret never looks broken.
        found |= 1 << (int)egg;
        int count = 0;
        for (int i = 0; i < 8; i++) count += found >> i & 1;
        var page = instance.book.pages[(int)egg];
        instance.panel.Show(count + " / 8", page.title, page.line);
    }

    // Endings are remembered between sessions: one playthrough can only show one of them.
    public static void Ending(int side)
    {
        int seen = PlayerPrefs.GetInt("Museum.Endings", 0) | (side < 0 ? 1 : 2);
        PlayerPrefs.SetInt("Museum.Endings", seen);
        PlayerPrefs.Save();
        if (seen == 3) Found(Egg.SecondChances);
    }

    public void Install(LuciaJournal journal)
    {
        instance = this;
        book = Resources.Load<EggBook>("Data/EggBook");
        panel = gameObject.AddComponent<MuseumEggPanel>();
        panel.Build(journal.world ? journal.world.font : null, journal.goal ? journal.goal.font : null);

        // Copy a material that is already in the build instead of looking up a shader by name.
        var cup = FindAnyObjectByType<LuciaCupNote>(FindObjectsInactive.Include);
        var sample = cup ? cup.GetComponentInChildren<Renderer>(true) : null;
        if (!sample) sample = FindAnyObjectByType<MeshRenderer>();
        var surface = sample ? sample.sharedMaterial : null;

        gameObject.AddComponent<RadioEgg>().Build(surface);
        gameObject.AddComponent<HiddenObjects>().Build(surface);
        gameObject.AddComponent<EchoGazeEgg>().Build(FindAnyObjectByType<LuciaEcho111>(FindObjectsInactive.Include));
    }

#if UNITY_EDITOR
    // Test shortcut, editor only: preview the card that normally needs both endings.
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) Found(Egg.SecondChances);
    }
#endif
}
