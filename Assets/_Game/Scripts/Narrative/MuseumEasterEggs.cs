using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The eight optional secrets. Their objects are created at run time, so the scene is not edited.
public sealed class MuseumEasterEggs : MonoBehaviour
{
    public enum Egg { Coffee, Radio, Shelf, Artist, Ticket, Echo, Curator, SecondChances }

    static readonly string[,] Story =
    {
        { "Coffee for Two", "\"Next coffee's on me.\"  \"You said that yesterday.\"" },
        { "Vice City Radio", "See you in VICE CITY." },
        { "The Forgotten Shelf", "A thin book, signed inside: \"For whoever looks twice. - Burçe\"" },
        { "The Artist's Secret", "Tucked behind the frame: \"I painted what I could not choose.\"" },
        { "The Last Ticket", "Platform 17. Passenger: Jason. Never punched." },
        { "Even Echo Remembers", "Echo, softly: \"You keep looking at me. She used to, too.\"" },
        { "The Curator's Memory", "A staff badge. Before he kept the exhibits, he was only a visitor." },
        { "Second Chances", "You have seen both lives through to the end." }
    };

    // Kept for the whole play session, so a restart from the pause menu does not reset the count.
    static int found;
    static MuseumEasterEggs instance;

    LuciaJournal journal;
    MuseumEggPanel panel;
    LuciaEcho111 echo;
    Material surface;
    float watched;
    int turns;
    AudioSource radio;
    AudioClip crackle;
    MuseumEggSpot dial;
    Transform pointer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { found = 0; }

    public static void Found(Egg egg)
    {
        int bit = 1 << (int)egg;
        if (!instance || (found & bit) != 0) return;
        found |= bit;
        int count = 0;
        for (int i = 0; i < 8; i++) count += found >> i & 1;
        instance.panel.Show(count + " / 8", Story[(int)egg, 0], Story[(int)egg, 1]);
    }

    // Endings are remembered between sessions: one playthrough can only show one of them.
    public static void Ending(int side)
    {
        int seen = PlayerPrefs.GetInt("Museum.Endings", 0) | (side < 0 ? 1 : 2);
        PlayerPrefs.SetInt("Museum.Endings", seen);
        PlayerPrefs.Save();
        if (seen == 3) Found(Egg.SecondChances);
    }

    public void Install(LuciaJournal source)
    {
        journal = source;
        instance = this;
        panel = gameObject.AddComponent<MuseumEggPanel>();
        panel.Build(journal.world ? journal.world.font : null, journal.goal ? journal.goal.font : null);
        echo = FindAnyObjectByType<LuciaEcho111>(FindObjectsInactive.Include);

        // Copy a material that is already in the build instead of looking up a shader by name.
        var cup = FindAnyObjectByType<LuciaCupNote>(FindObjectsInactive.Include);
        var sample = cup ? cup.GetComponentInChildren<Renderer>(true) : null;
        if (!sample) sample = FindAnyObjectByType<MeshRenderer>();
        if (sample) surface = sample.sharedMaterial;

        BuildRadio();
        BuildBook();
        BuildArtistNote();
        BuildTicket();
        BuildBadge();
    }

    GameObject Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color color)
    {
        var part = GameObject.CreatePrimitive(type);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        if (surface)
        {
            var material = new Material(surface);
            material.mainTexture = null;
            material.color = color;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * .18f);
            material.EnableKeyword("_EMISSION");
            part.GetComponent<Renderer>().material = material;
        }
        return part;
    }

    // One clickable object with a single box around its parts.
    Transform Spot(string name, Vector3 position, float yaw, Vector3 size, Vector3 centre, string prompt, Action use)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
        box.center = centre;
        var spot = go.AddComponent<MuseumEggSpot>();
        spot.prompt = prompt;
        spot.use = use;
        return go.transform;
    }

    // First candidate where nothing solid is in the way.
    static Vector3 Free(Vector3 half, params Vector3[] candidates)
    {
        foreach (var p in candidates)
            if (!Physics.CheckBox(p + Vector3.up * (half.y + .04f), half, Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return p;
        return candidates[0];
    }

    // A cathedral-style wireless on a walnut cabinet, standing against the partition by the desk.
    void BuildRadio()
    {
        // In front of the partition's desk-side face (it is turned 30 degrees).
        var at = new Vector3(8.66f, .1f, 32.42f);
        var t = Spot("Old radio", at, 210, new Vector3(.84f, 1.3f, .42f), new Vector3(0, .65f, 0),
            "[E] Turn the dial", TurnDial);
        dial = t.GetComponent<MuseumEggSpot>();

        var walnut = MuseumProps.Tinted(surface, new Color32(92, 50, 32, 255), .05f, .45f);
        var dark = MuseumProps.Tinted(surface, new Color32(42, 24, 20, 255), .02f, .35f);
        var brass = MuseumProps.Tinted(surface, new Color32(206, 164, 86, 255), .14f, .65f);
        var cloth = MuseumProps.Tinted(surface, new Color32(150, 120, 82, 255), .08f, .05f);
        var glow = MuseumProps.Tinted(surface, new Color32(255, 205, 122, 255), 1.1f);
        var needle = MuseumProps.Tinted(surface, new Color32(170, 40, 40, 255), .4f);

        // Cabinet: tapered legs, drawer with brass handle and a framed door.
        foreach (float x in new[] { -.32f, .32f })
        foreach (float z in new[] { -.13f, .13f })
        {
            MuseumProps.Prism(t, dark, MuseumProps.Taper(.035f, .07f, .2f), .06f, new Vector3(x, 0, z));
            MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(x, .015f, z), new Vector3(.046f, .03f, .066f));
        }
        MuseumProps.Prism(t, walnut, MuseumProps.RoundedRect(.76f, .46f, .025f), .34f, new Vector3(0, .43f, 0));
        MuseumProps.Prism(t, dark, MuseumProps.RoundedRect(.82f, .05f, .018f), .4f, new Vector3(0, .685f, 0));
        MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(0, .655f, -.176f), new Vector3(.76f, .012f, .01f));
        MuseumProps.Prism(t, dark, MuseumProps.RoundedRect(.66f, .1f, .012f), .012f, new Vector3(0, .575f, -.174f));
        MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(0, .575f, -.188f), new Vector3(.14f, .016f, .016f));
        foreach (float x in new[] { -.17f, .17f })
        {
            MuseumProps.Prism(t, dark, MuseumProps.RoundedRect(.31f, .26f, .012f), .012f, new Vector3(x, .355f, -.174f));
            MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(x, .355f, -.182f), new Vector3(.075f, .075f, .006f),
                new Vector3(0, 0, 45));
            MuseumProps.Piece(t, PrimitiveType.Sphere, brass, new Vector3(x * .14f, .355f, -.19f), Vector3.one * .024f);
        }

        // Radio body: stepped plinth and a round-topped case edged in brass.
        MuseumProps.Prism(t, dark, MuseumProps.RoundedRect(.54f, .045f, .012f), .29f, new Vector3(0, .732f, 0));
        MuseumProps.Prism(t, brass, MuseumProps.Arch(.5f, .25f), .22f, new Vector3(0, .752f, 0));
        MuseumProps.Prism(t, walnut, MuseumProps.Arch(.465f, .25f), .245f, new Vector3(0, .755f, 0));
        MuseumProps.Prism(t, brass, MuseumProps.Arch(.34f, .1f), .012f, new Vector3(0, .93f, -.124f));
        MuseumProps.Prism(t, cloth, MuseumProps.Arch(.31f, .1f), .014f, new Vector3(0, .94f, -.128f));
        // Sunburst grille.
        for (int i = -4; i <= 4; i++)
        {
            var turn = Quaternion.Euler(0, 0, i * 19f);
            float length = Mathf.Abs(i) > 2 ? .13f : .19f;
            MuseumProps.Piece(t, PrimitiveType.Cube, walnut,
                new Vector3(0, .955f, -.138f) + turn * new Vector3(0, length * .5f, 0),
                new Vector3(.014f, length, .01f), turn.eulerAngles);
        }
        MuseumProps.Prism(t, brass, MuseumProps.Arch(.09f, 0f), .016f, new Vector3(0, .945f, -.14f));

        // Lit tuning window with its scale and needle, then three knobs.
        MuseumProps.Prism(t, brass, MuseumProps.RoundedRect(.29f, .09f, .03f), .012f, new Vector3(0, .875f, -.124f));
        MuseumProps.Prism(t, glow, MuseumProps.RoundedRect(.26f, .062f, .02f), .014f, new Vector3(0, .875f, -.129f));
        for (int i = -5; i <= 5; i++)
            MuseumProps.Piece(t, PrimitiveType.Cube, dark, new Vector3(i * .021f, .888f, -.138f),
                new Vector3(.003f, i % 5 == 0 ? .024f : .013f, .002f));
        pointer = MuseumProps.Piece(t, PrimitiveType.Cube, needle, new Vector3(-.08f, .873f, -.14f),
            new Vector3(.006f, .055f, .003f));
        foreach (float x in new[] { -.13f, 0f, .13f })
        {
            float size = x == 0f ? .048f : .062f;
            MuseumProps.Piece(t, PrimitiveType.Cylinder, dark, new Vector3(x, .8f, -.138f),
                new Vector3(size, .016f, size), new Vector3(90, 0, 0));
            MuseumProps.Piece(t, PrimitiveType.Cylinder, brass, new Vector3(x, .8f, -.156f),
                new Vector3(size * .55f, .005f, size * .55f), new Vector3(90, 0, 0));
        }
        var lamp = new GameObject("Dial light").AddComponent<Light>();
        lamp.transform.SetParent(t, false);
        lamp.transform.localPosition = new Vector3(0, .95f, -.45f);
        lamp.color = new Color(1f, .76f, .45f);
        lamp.range = 1.6f;
        lamp.intensity = 1.2f;

        radio = t.gameObject.AddComponent<AudioSource>();
        radio.playOnAwake = false;
        radio.loop = true;
        radio.spatialBlend = .6f;
        radio.rolloffMode = AudioRolloffMode.Linear;
        radio.minDistance = 3f;
        radio.maxDistance = 18f;
    }

    void TurnDial()
    {
        if (radio.isPlaying)
        {
            radio.Stop();
            turns = 0;
            dial.prompt = "[E] Turn the dial";
            MuseumFlow116.Sound("Press", .6f);
            return;
        }
        turns++;
        pointer.localPosition = new Vector3(-.08f + turns * .032f, .873f, -.14f);
        if (turns < 5)
        {
            // Static that thins out as the station gets closer.
            if (!crackle) crackle = Crackle();
            radio.PlayOneShot(crackle, 1f - turns * .15f);
            return;
        }
        // A file at Resources/Music/Radio replaces the built-in loop.
        if (!radio.clip) radio.clip = Resources.Load<AudioClip>("Music/Radio");
        if (!radio.clip) radio.clip = RadioSong();
        radio.Play();
        dial.prompt = "[E] Switch the radio off";
        Found(Egg.Radio);
    }

    static AudioClip Crackle()
    {
        const int rate = 32000;
        var data = new float[rate / 2];
        var random = new System.Random(9);
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            float whistle = Mathf.Sin(2f * Mathf.PI * (600f * t + 1400f * t * t)) * .12f;
            float noise = ((float)random.NextDouble() * 2f - 1f) * (random.Next(30) == 0 ? .6f : .16f);
            data[i] = (noise + whistle) * Mathf.Clamp01((.5f - t) * 5f) * Mathf.Clamp01(t * 60f);
        }
        var clip = AudioClip.Create("Radio static", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Sits in the row on the middle shelf, pulled out a little, in place of one of the plain books.
    void BuildBook()
    {
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            var p = renderer.transform.position;
            if (renderer.name == "Spine" && Mathf.Abs(p.z - 38.35f) < .04f && Mathf.Abs(p.y - 1.227f) < .1f &&
                Mathf.Abs(p.x - 9.127f) < .1f)
                renderer.enabled = false;
        }
        var t = Spot("Signed book", new Vector3(9.066f, 1.078f, 38.35f), 90, new Vector3(.095f, .31f, .18f),
            new Vector3(0, .155f, -.077f), "[E] Take a closer look", () => Found(Egg.Shelf));
        var leather = MuseumProps.Tinted(surface, new Color32(124, 34, 46, 255), .08f, .35f);
        var gold = MuseumProps.Tinted(surface, new Color32(226, 188, 112, 255), .3f, .6f);
        var pages = MuseumProps.Tinted(surface, new Color32(232, 218, 184, 255), .05f, .1f);

        // Page block between two boards, with a rounded leather spine facing the room.
        MuseumProps.Piece(t, PrimitiveType.Cube, pages, new Vector3(0, .15f, .012f), new Vector3(.07f, .288f, .245f));
        foreach (float x in new[] { -.04f, .04f })
            MuseumProps.Piece(t, PrimitiveType.Cube, leather, new Vector3(x, .152f, .005f), new Vector3(.011f, .304f, .272f));
        MuseumProps.Prism(t, leather, MuseumProps.RoundedRect(.091f, .034f, .015f), .304f,
            new Vector3(0, .152f, -.128f), new Vector3(90, 0, 0));
        foreach (float y in new[] { .035f, .06f, .235f, .27f })
            MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, y, -.146f), new Vector3(.082f, .007f, .004f));
        MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, .15f, -.146f), new Vector3(.032f, .032f, .004f),
            new Vector3(0, 0, 45));
        MuseumProps.Piece(t, PrimitiveType.Cube, leather, new Vector3(0, .15f, -.149f), new Vector3(.015f, .015f, .003f),
            new Vector3(0, 0, 45));
    }

    void BuildArtistNote()
    {
        foreach (var renderer in FindObjectsByType<MeshRenderer>())
        {
            var canvas = renderer.transform;
            if (canvas.name != "Low poly painting" || !canvas.parent || canvas.parent.name != "The Kiss") continue;
            var front = canvas.parent.forward;
            var bounds = renderer.bounds;
            float width = Mathf.Max(bounds.size.x, bounds.size.z);
            var at = bounds.center + front * .08f + canvas.parent.right * (width * .42f) +
                     Vector3.down * (bounds.extents.y * .92f);
            var t = Spot("Folded note", at, Quaternion.LookRotation(-front).eulerAngles.y,
                new Vector3(.2f, .2f, .08f), Vector3.zero, "[E] Pull out the folded paper", () => Found(Egg.Artist));
            var note = Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(.11f, .14f, .008f),
                new Color32(240, 228, 196, 255));
            note.transform.localRotation = Quaternion.Euler(0, 0, 24);
            return;
        }
    }

    void BuildTicket()
    {
        var at = Free(new Vector3(.18f, .03f, .12f), new Vector3(7.9f, .11f, 31.2f), new Vector3(8.6f, .11f, 30.9f),
            new Vector3(7.4f, .11f, 32.6f), new Vector3(6.9f, .11f, 31.0f));
        var t = Spot("Unused ticket", at, 68, new Vector3(.34f, .08f, .2f), new Vector3(0, .03f, 0),
            "[E] Pick up the ticket", () => Found(Egg.Ticket));
        Part(t, PrimitiveType.Cube, new Vector3(0, .006f, 0), new Vector3(.3f, .008f, .15f), new Color32(232, 214, 166, 255));
        Part(t, PrimitiveType.Cube, new Vector3(-.09f, .012f, 0), new Vector3(.012f, .004f, .14f), new Color32(128, 46, 52, 255));
        for (int i = 0; i < 3; i++)
            Part(t, PrimitiveType.Cube, new Vector3(.035f, .012f, .035f - i * .035f), new Vector3(.14f, .004f, .01f),
                new Color32(74, 58, 46, 255));
    }

    // Red enamel staff badge with a gold sunburst, resting tilted on a dark cushion.
    void BuildBadge()
    {
        var at = Free(new Vector3(.2f, .08f, .2f), new Vector3(-7.9f, .11f, 42.7f), new Vector3(-9.2f, .11f, 41.8f),
            new Vector3(-6.8f, .11f, 43.0f), new Vector3(-7.4f, .11f, 41.0f));
        var t = Spot("Curator badge", at, 180, new Vector3(.44f, .36f, .44f), new Vector3(0, .18f, 0),
            "[E] Examine the badge", () => Found(Egg.Curator));

        var red = MuseumProps.Tinted(surface, new Color32(190, 24, 36, 255), .55f, .8f);
        var deep = MuseumProps.Tinted(surface, new Color32(96, 10, 22, 255), .25f, .6f);
        var gold = MuseumProps.Tinted(surface, new Color32(232, 190, 104, 255), .4f, .7f);
        var cushion = MuseumProps.Tinted(surface, new Color32(30, 22, 36, 255), 0f, .05f);
        MuseumProps.Prism(t, cushion, MuseumProps.RoundedRect(.34f, .07f, .03f), .34f, new Vector3(0, .035f, 0));
        MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, .072f, 0), new Vector3(.3f, .004f, .3f));
        MuseumProps.Piece(t, PrimitiveType.Cube, cushion, new Vector3(0, .074f, 0), new Vector3(.285f, .004f, .285f));

        // The medal faces its local -Z and leans back so it can be read from above.
        var medal = new GameObject("Medal").transform;
        medal.SetParent(t, false);
        medal.localPosition = new Vector3(0, .19f, 0);
        medal.localRotation = Quaternion.Euler(35, 0, 0);
        void Disc(Material material, float size, float depth, float z) =>
            MuseumProps.Piece(medal, PrimitiveType.Cylinder, material, new Vector3(0, 0, z),
                new Vector3(size, depth, size), new Vector3(90, 0, 0));
        for (int i = 0; i < 16; i++)
        {
            var turn = Quaternion.Euler(0, 0, i * 22.5f);
            float length = i % 2 == 0 ? .07f : .045f;
            MuseumProps.Piece(medal, PrimitiveType.Cube, gold, turn * new Vector3(0, .085f + length * .3f, 0),
                new Vector3(.018f, length, .012f), turn.eulerAngles);
        }
        Disc(gold, .2f, .012f, 0);
        Disc(red, .17f, .008f, -.012f);
        Disc(gold, .11f, .004f, -.019f);
        Disc(deep, .095f, .004f, -.022f);
        // A keyhole: the mark of the one who keeps the doors.
        MuseumProps.Piece(medal, PrimitiveType.Sphere, gold, new Vector3(0, .012f, -.027f), new Vector3(.032f, .032f, .01f));
        MuseumProps.Prism(medal, gold, MuseumProps.Taper(.03f, .012f, .042f), .006f, new Vector3(0, -.035f, -.028f));
        // Two ribbon tails.
        foreach (float side in new[] { -1f, 1f })
            MuseumProps.Piece(medal, PrimitiveType.Cube, red, new Vector3(side * .045f, -.13f, .012f),
                new Vector3(.045f, .09f, .008f), new Vector3(0, 0, side * 18f));

        var lamp = new GameObject("Badge glow").AddComponent<Light>();
        lamp.transform.SetParent(t, false);
        lamp.transform.localPosition = new Vector3(0, .42f, -.18f);
        lamp.color = new Color(1f, .32f, .28f);
        lamp.range = 1.3f;
        lamp.intensity = 1.6f;
    }

    void Update()
    {
        if (radio) radio.volume = MuseumFlow116.Protected ? 0f : .55f * MuseumFlow116.MusicLevel;
#if UNITY_EDITOR
        // Test shortcut, editor only: preview the card that normally needs both endings.
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) Found(Egg.SecondChances);
#endif
        // Echo speaks up after being looked at from nearby. Looking away only drains the timer
        // slowly, because Echo rarely stands still.
        var cam = Camera.main;
        if (!echo || !echo.figure || !echo.figure.gameObject.activeInHierarchy || !cam || Time.timeScale <= 0f)
            return;
        var to = echo.figure.position + Vector3.up * 1.1f - cam.transform.position;
        bool looking = to.magnitude < 7f && Vector3.Angle(cam.transform.forward, to) < 22f;
        watched = Mathf.Max(0f, watched + (looking ? Time.deltaTime : -Time.deltaTime * .5f));
        if (watched >= 2.5f && (found & 1 << (int)Egg.Echo) == 0)
        {
            echo.Confide("You keep looking at me, Jason. She used to, too.");
            Found(Egg.Echo);
        }
    }

    // An original eight-beat synth loop in an eighties style.
    static AudioClip RadioSong()
    {
        const int rate = 32000;
        const float beat = .55f;
        var data = new float[(int)(rate * beat * 16)];
        int[] roots = { 45, 41, 48, 43 };
        int[] tune = { 69, 72, 76, 72, 69, 72, 77, 76, 72, 76, 79, 76, 74, 71, 74, 67 };
        var random = new System.Random(5);

        float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        void Tone(float at, float hz, float length, float volume, float edge)
        {
            int start = (int)(at * rate), count = (int)(length * rate);
            for (int i = 0; i < count && start + i < data.Length; i++)
            {
                float t = i / (float)rate;
                float wave = Mathf.Sin(2f * Mathf.PI * hz * t);
                wave = Mathf.Lerp(wave, Mathf.Sign(wave), edge);
                data[start + i] += wave * volume * Mathf.Clamp01(t * 200f) * Mathf.Clamp01((length - t) / length * 1.6f);
            }
        }

        for (int b = 0; b < 16; b++)
        {
            float at = b * beat;
            int root = roots[b / 4];
            for (int e = 0; e < 2; e++) Tone(at + e * beat * .5f, Hz(root), beat * .42f, .13f, .35f);
            Tone(at, Hz(tune[b]), beat * .9f, .09f, .15f);
            Tone(at + beat * .5f, Hz(root + 19), beat * .3f, .04f, .2f);
            // Kick on every beat, snare on every second one.
            int start = (int)(at * rate);
            for (int i = 0; i < rate / 8; i++)
            {
                float t = i / (float)rate;
                data[start + i] += Mathf.Sin(2f * Mathf.PI * (50f * t + 3f * (1f - Mathf.Exp(-t * 30f)))) *
                                   Mathf.Exp(-t * 22f) * .28f;
                if (b % 2 == 1) data[start + i] += ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 34f) * .12f;
            }
        }
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        var clip = AudioClip.Create("Radio song", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
