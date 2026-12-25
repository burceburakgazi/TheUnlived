using UnityEngine;

// The old wireless by the desk: five turns of the dial find the station.
public sealed class RadioEgg : MonoBehaviour
{
    Material surface;
    AudioSource radio;
    AudioClip crackle;
    MuseumEggSpot dial;
    Transform pointer;
    int turns;

    public void Build(Material sample)
    {
        surface = sample;
        BuildRadio();
    }

    // A cathedral-style wireless on a walnut cabinet, standing against the partition by the desk.
    void BuildRadio()
    {
        // In front of the partition's desk-side face (it is turned 30 degrees).
        var at = new Vector3(8.66f, .1f, 32.42f);
        var t = EggKit.Spot(transform, "Old radio", at, 210, new Vector3(.84f, 1.3f, .42f), new Vector3(0, .65f, 0),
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
        MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Radio);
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

    void Update()
    {
        if (radio) radio.volume = MuseumFlow116.Protected ? 0f : .55f * MuseumFlow116.MusicLevel;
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
