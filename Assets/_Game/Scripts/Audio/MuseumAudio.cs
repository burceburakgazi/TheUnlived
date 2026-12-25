using System;
using UnityEngine;
using UnityEngine.AI;

// Footsteps, NPC voices and museum ambience. Every clip is generated in code, so there are
// no third-party files to credit. Presentation only: it never emits NPC hearing events.
[DisallowMultipleComponent]
public sealed class MuseumAudio : MonoBehaviour
{
    private const int Rate = 44100;

    // Loudness of each layer, before the menu sliders.
    private const float PlayerStepVolume = .42f;
    private const float CuratorStepVolume = .9f;
    private const float CuratorHumVolume = .5f;
    private const float EchoStepVolume = .16f;
    private const float EchoHumVolume = .22f;
    private const float EntranceVolume = .85f;
    private const float BeamVolume = .9f;
    private const float PickupVolume = .6f;
    private const float StingVolume = .8f;
    private const float RoomVolume = .16f;
    private const float ExhibitVolume = .35f;

    private sealed class Walker
    {
        public NavMeshAgent agent;
        public AudioSource steps, hum;
        public float travelled;
    }

    private static MuseumAudio instance;
    private AudioClip hoverTick, clickTock;

    // Interface feedback, also used by the menus while game time is stopped.
    public static void Hover() { if (instance) instance.Interface(instance.hoverTick, .35f); }
    public static void Click() { if (instance) instance.Interface(instance.clickTock, .7f); }
    private void Interface(AudioClip clip, float volume)
    {
        if (voice && clip) voice.PlayOneShot(clip, volume * MuseumFlow116.Effects);
    }

    private Walker curatorWalker, echoWalker;
    private CuratorAI curator;
    private LuciaEcho111 echo;
    private CharacterController player;
    private AudioSource playerSteps, room, terminalHum, engineHum, voice;
    private AudioSource entrance;
    private CuratorContainment containment;
    private AudioClip curatorStep, echoStep, chaseSting, echoCall, echoWarn, beam, pickup;
    private AudioClip[] stepClips;
    private float playerTravelled;
    private int lastStep;
    private bool capturing;

    private void Start()
    {
        var journal = UnityEngine.Object.FindAnyObjectByType<LuciaJournal>();
        curator = UnityEngine.Object.FindAnyObjectByType<CuratorAI>(FindObjectsInactive.Include);
        echo = UnityEngine.Object.FindAnyObjectByType<LuciaEcho111>(FindObjectsInactive.Include);
        var movement = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
        if (movement) player = movement.GetComponent<CharacterController>();

        // Recorded steps dropped into Resources/Footsteps replace the generated ones.
        stepClips = Resources.LoadAll<AudioClip>("Footsteps");
        if (stepClips.Length == 0)
        {
            stepClips = new AudioClip[6];
            for (int i = 0; i < stepClips.Length; i++) stepClips[i] = ShoeStep("Player step " + i, 10 + i);
        }
        curatorStep = Footstep("Curator step", .32f, .05f, 62f, 2);
        echoStep = ShoeStep("Echo step", 40);
        // Rising notes call the player over; falling notes warn.
        echoCall = Bell("Echo call", 523.25f, 783.99f);
        echoWarn = Bell("Echo warning", 622.25f, 415.3f);
        beam = Beam();
        pickup = Pickup();
        instance = this;
        hoverTick = Clip("Hover", .06f, (t, i) =>
            Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 90f) * .5f);
        clickTock = Clip("Click", .18f, (t, i) =>
            (Mathf.Sin(2f * Mathf.PI * 520f * t) + .6f * Mathf.Sin(2f * Mathf.PI * 1040f * t)) *
            Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 32f) * .45f);
        chaseSting = Sting();
        entrance = Source("Curator entrance", transform, 0f, 1f, 2f);
        entrance.clip = Entrance();
        containment = UnityEngine.Object.FindAnyObjectByType<CuratorContainment>();
        PickupObject.PickedUp += ObjectPickedUp;

        // 2D bed for the whole museum, plus two located sources the player can walk around.
        room = Source("Room tone", transform, 0f, 1f, 2f);
        Loop(room, Drone("Room tone", 8f, 55f, 82.5f, .25f));
        voice = Source("Interface", transform, 0f, 1f, 2f);
        if (journal && journal.terminal)
        {
            terminalHum = Source("Terminal hum", journal.terminal.transform, 1f, 1.5f, 11f);
            Loop(terminalHum, Drone("Terminal hum", 4f, 220f, 330f, .05f));
        }
        var engine = UnityEngine.Object.FindAnyObjectByType<CausalityEngine>();
        if (engine)
        {
            engineHum = Source("Engine hum", engine.transform, 1f, 1.5f, 13f);
            Loop(engineHum, Drone("Engine hum", 4f, 98f, 147f, .12f));
        }

        if (player) playerSteps = Source("Player steps", player.transform, 0f, 1f, 2f);

        if (curator)
        {
            curatorWalker = Build(curator.GetComponent<NavMeshAgent>(), curator.transform, 2f, 20f);
            Loop(curatorWalker.hum, Drone("Curator hum", 4f, 73.5f, 77.75f, .1f));
            curator.OnStateChanged += CuratorChanged;
        }
        if (echo)
        {
            echoWalker = Build(echo.agent, echo.transform, 1.2f, 12f);
            Loop(echoWalker.hum, Breath());
            echo.Changed += EchoChanged;
        }
    }

    private Walker Build(NavMeshAgent agent, Transform body, float near, float far)
    {
        return new Walker
        {
            agent = agent,
            steps = Source("NPC steps", body, 1f, near, far),
            hum = Source("NPC hum", body, 1f, near, far)
        };
    }

    private static AudioSource Source(string name, Transform parent, float blend, float near, float far)
    {
        var go = new GameObject("Audio - " + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = blend;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = near;
        source.maxDistance = far;
        source.dopplerLevel = 0f;
        return source;
    }

    private static void Loop(AudioSource source, AudioClip clip)
    {
        source.clip = clip;
        source.loop = true;
    }

    private void CuratorChanged(CuratorState state)
    {
        if (state != CuratorState.Chase || !voice || Silent) return;
        voice.PlayOneShot(chaseSting, StingVolume * MuseumFlow116.Effects);
    }

    private void EchoChanged(LuciaEcho111.Mode mode)
    {
        if (echoWalker == null || Silent) return;
        var clip = mode == LuciaEcho111.Mode.Warn ? echoWarn :
            mode == LuciaEcho111.Mode.Arrival || mode == LuciaEcho111.Mode.Point ? echoCall : null;
        if (clip) echoWalker.steps.PlayOneShot(clip, MuseumFlow116.Effects * .55f);
    }

    private void ObjectPickedUp(PickupObject item)
    {
        if (voice && !Silent) voice.PlayOneShot(pickup, PickupVolume * MuseumFlow116.Effects);
    }

    // The entrance cutscene stops game time, so its music uses unscaled time.
    private void CutsceneAudio(float effects)
    {
        bool intro = containment && containment.InEntrance;
        if (intro)
        {
            entrance.volume = EntranceVolume * MuseumFlow116.MusicLevel;
            if (!entrance.isPlaying) entrance.Play();
        }
        else if (entrance.isPlaying)
        {
            entrance.volume = Mathf.MoveTowards(entrance.volume, 0f, Time.unscaledDeltaTime * 1.2f);
            if (entrance.volume <= 0f) entrance.Stop();
        }

        // Both a lost heart and the final capture show the beam.
        bool caught = containment && containment.IsProcessing;
        if (caught && !capturing && voice) voice.PlayOneShot(beam, BeamVolume * effects);
        capturing = caught;
    }

    // Menus, pause and cutscenes stop time; gameplay sounds must stop with it.
    private static bool Silent => Time.timeScale <= 0f || MuseumFlow116.Protected;

    private void Update()
    {
        float effects = MuseumFlow116.Effects;
        bool silent = Silent;
        Keep(room, RoomVolume * effects, silent);
        Keep(terminalHum, ExhibitVolume * effects, silent);
        Keep(engineHum, ExhibitVolume * effects, silent);

        if (curatorWalker != null)
            Walk(curatorWalker, curatorStep, 1.15f, CuratorStepVolume * effects,
                CuratorHumVolume * effects, silent);
        if (echoWalker != null)
        {
            // The dissolved or not-yet-arrived Echo has no visible figure and stays quiet.
            bool hidden = !echo || !echo.figure || !echo.figure.gameObject.activeInHierarchy;
            Walk(echoWalker, echoStep, 1.3f, EchoStepVolume * effects,
                EchoHumVolume * effects, silent || hidden);
        }
        PlayerFootsteps(effects, silent);
        CutsceneAudio(effects);
    }

    private static void Keep(AudioSource source, float volume, bool silent)
    {
        if (!source || !source.isActiveAndEnabled) return;
        source.volume = volume;
        if (silent)
        {
            if (source.isPlaying) source.Pause();
        }
        else if (!source.isPlaying) source.Play();
    }

    private static void Walk(Walker walker, AudioClip clip, float stride, float stepVolume,
        float humVolume, bool silent)
    {
        Keep(walker.hum, humVolume, silent);
        var agent = walker.agent;
        if (silent || !walker.steps || !walker.steps.isActiveAndEnabled ||
            !agent || !agent.isActiveAndEnabled) return;
        float speed = agent.velocity.magnitude;
        if (speed < .2f) { walker.travelled = stride * .8f; return; }
        walker.travelled += speed * Time.deltaTime;
        if (walker.travelled < stride) return;
        walker.travelled = 0f;
        walker.steps.pitch = UnityEngine.Random.Range(.93f, 1.07f);
        walker.steps.PlayOneShot(clip, stepVolume);
    }

    private void PlayerFootsteps(float effects, bool silent)
    {
        const float stride = 1.9f;
        if (silent || !playerSteps || !player || !player.enabled || !player.isGrounded ||
            (containment && containment.IsProcessing)) return;
        Vector3 velocity = player.velocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        if (speed < .5f) { playerTravelled = stride * .8f; return; }
        playerTravelled += speed * Time.deltaTime;
        if (playerTravelled < stride) return;
        playerTravelled = 0f;
        // Never the same recording twice in a row; running lands harder.
        if (stepClips.Length > 1)
            lastStep = (lastStep + UnityEngine.Random.Range(1, stepClips.Length)) % stepClips.Length;
        playerSteps.pitch = UnityEngine.Random.Range(.95f, 1.05f);
        float weight = speed > 5f ? 1.25f : 1f;
        playerSteps.PlayOneShot(stepClips[lastStep], PlayerStepVolume * weight * effects);
    }

    private static AudioClip Clip(string name, float seconds, Func<float, int, float> sample)
    {
        var data = new float[Mathf.RoundToInt(seconds * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = sample(i / (float)Rate, i);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // A shoe on marble: sharp heel strike, softer sole a moment later, then a short room echo.
    private static AudioClip ShoeStep(string name, int seed)
    {
        var random = new System.Random(seed);
        float Vary(float low, float high) => low + (float)random.NextDouble() * (high - low);
        var dry = new float[Mathf.RoundToInt(.32f * Rate)];
        void Hit(float at, float gain, float decay, float smooth, float thud)
        {
            float soft = 0f, rumble = 0f;
            for (int i = Mathf.RoundToInt(at * Rate); i < dry.Length; i++)
            {
                float t = i / (float)Rate - at;
                float white = (float)random.NextDouble() * 2f - 1f;
                soft += (white - soft) * smooth;
                rumble += (soft - rumble) * .06f;
                dry[i] += gain * Mathf.Min(1f, t * 1500f) *
                    ((soft - rumble) * Mathf.Exp(-t / decay) +
                     Mathf.Sin(2f * Mathf.PI * thud * t) * .45f * Mathf.Exp(-t / .022f));
            }
        }
        Hit(0f, Vary(.75f, .9f), Vary(.008f, .014f), Vary(.18f, .28f), Vary(65f, 90f));
        Hit(Vary(.055f, .085f), Vary(.22f, .38f), Vary(.016f, .026f), Vary(.1f, .18f), Vary(80f, 110f));

        var wet = (float[])dry.Clone();
        void Echo(float delay, float gain)
        {
            int shift = Mathf.RoundToInt(delay * Rate);
            for (int i = shift; i < wet.Length; i++) wet[i] += dry[i - shift] * gain;
        }
        Echo(.023f, .08f);
        Echo(.053f, .04f);
        return Clip(name, .32f, (t, i) => Mathf.Clamp(wet[i], -1f, 1f));
    }

    // Soft bell with inharmonic partials, two notes apart.
    private static AudioClip Bell(string name, float first, float second)
    {
        float Note(float t, float hertz) => t < 0f ? 0f :
            Mathf.Min(1f, t * 250f) *
            (Mathf.Sin(2f * Mathf.PI * hertz * t) * Mathf.Exp(-t * 3.5f) +
             Mathf.Sin(2f * Mathf.PI * hertz * 2.76f * t) * .25f * Mathf.Exp(-t * 8f));
        return Clip(name, 1.4f, (t, i) =>
            (Note(t, first) + Note(t - .22f, second)) * .28f * Mathf.Clamp01((1.4f - t) * 4f));
    }

    // Echo's presence: a quiet breathing air sound. The ends are crossfaded so it loops cleanly.
    private static AudioClip Breath()
    {
        const float seconds = 4f;
        const int fade = Rate / 4;
        var random = new System.Random(7);
        var air = new float[Mathf.RoundToInt(seconds * Rate) + fade];
        float soft = 0f, rumble = 0f;
        for (int i = 0; i < air.Length; i++)
        {
            soft += ((float)random.NextDouble() * 2f - 1f - soft) * .12f;
            rumble += (soft - rumble) * .03f;
            air[i] = soft - rumble;
        }
        return Clip("Echo breath", seconds, (t, i) =>
        {
            float sample = i < fade ? Mathf.Lerp(air[air.Length - fade + i], air[i], i / (float)fade) : air[i];
            return sample * (.55f + .45f * Mathf.Sin(2f * Mathf.PI * t / seconds));
        });
    }

    // Villain reveal: sub drone, three brass blows on a tritone, a dark choir,
    // screeching strings that climb, then one final impact as the shot closes in.
    private static AudioClip Entrance()
    {
        const float seconds = 5.6f;
        var random = new System.Random(13);
        float noise = 0f;

        float Saw(float hertz, float t)
        {
            float sum = 0f;
            for (int h = 1; h <= 7; h++) sum += Mathf.Sin(2f * Mathf.PI * hertz * h * t) / h;
            return sum * .6f;
        }
        float Blow(float t, float hertz)
        {
            if (t < 0f) return 0f;
            float envelope = Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 2.4f);
            return (Saw(hertz, t) + Saw(hertz * 1.006f, t) + Saw(hertz * .5f, t)) * envelope * .33f;
        }
        float Drum(float t)
        {
            if (t < 0f) return 0f;
            float pitch = 46f * t + 3f * (1f - Mathf.Exp(-t * 18f));
            return Mathf.Sin(2f * Mathf.PI * pitch) * Mathf.Exp(-t * 4f);
        }

        return Clip("Curator entrance", seconds, (t, i) =>
        {
            noise += ((float)random.NextDouble() * 2f - 1f - noise) * .04f;
            float swell = Mathf.Clamp01(t / 3.6f);
            float drone = (Saw(36.71f, t) + Saw(37.2f, t)) * .22f;
            // D, E flat, A flat: the clashing intervals make it sound hostile.
            float vibrato = .0025f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
            float choir = (Mathf.Sin(2f * Mathf.PI * 146.83f * (t + vibrato)) +
                           Mathf.Sin(2f * Mathf.PI * 155.56f * (t - vibrato)) +
                           Mathf.Sin(2f * Mathf.PI * 207.65f * (t + vibrato))) * swell * .09f;
            float climb = 587f * t + 22f * t * t;
            float screech = (Mathf.Sin(2f * Mathf.PI * climb) + Mathf.Sin(2f * Mathf.PI * climb * 1.414f)) *
                Mathf.Pow(Mathf.Clamp01((t - 1.6f) / 2f), 2f) * (t < 3.6f ? 1f : 0f) *
                (.6f + .4f * Mathf.Sin(2f * Mathf.PI * 13f * t)) * .09f;
            float riser = noise * Mathf.Pow(Mathf.Clamp01((t - 2.4f) / 1.2f), 3f) * (t < 3.6f ? 1.6f : 0f);
            float blows = Blow(t, 73.42f) + Blow(t - 1.2f, 69.3f) + Blow(t - 2.4f, 51.91f) +
                Blow(t - 3.6f, 36.71f) * 1.8f;
            float drums = Drum(t) + Drum(t - 1.2f) + Drum(t - 2.4f) + Drum(t - 3.6f) * 1.5f;
            float mix = drone + choir + screech + riser + blows * .6f + drums * .55f;
            // Soft clipping adds grit and keeps the peaks under control.
            return (float)System.Math.Tanh(mix * 1.15f) * .9f * Mathf.Clamp01((seconds - t) * 1.5f);
        });
    }

    // Charge, then a buzzing beam while the Curator's seal is visible (about .25 - 1.5 s).
    private static AudioClip Beam()
    {
        var random = new System.Random(5);
        float phase = 0f;
        return Clip("Curator beam", 1.7f, (t, i) =>
        {
            float charge = Mathf.Clamp01(t / .25f);
            float body = t < .25f ? charge * charge * .5f : Mathf.Clamp01((1.55f - t) * 3f);
            float hertz = t < .25f ? Mathf.Lerp(200f, 1100f, charge) : 620f - (t - .25f) * 160f;
            phase += 2f * Mathf.PI * hertz / Rate;
            float buzz = Mathf.Sin(phase + Mathf.Sin(phase * .5f) * 2.5f) *
                (.7f + .3f * Mathf.Sin(2f * Mathf.PI * 38f * t));
            float crackle = ((float)random.NextDouble() * 2f - 1f) * .25f;
            float low = Mathf.Sin(2f * Mathf.PI * 70f * t) * .35f;
            return (buzz * .4f + crackle * body + low) * body * .75f;
        });
    }

    // Short rising glassy blip for taking an object.
    private static AudioClip Pickup()
    {
        return Clip("Pickup", .3f, (t, i) =>
        {
            float rise = 520f * t + 900f * t * t;
            float envelope = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 14f);
            return (Mathf.Sin(2f * Mathf.PI * rise) + Mathf.Sin(4f * Mathf.PI * rise) * .3f) * envelope * .5f;
        });
    }

    // Low thump plus filtered noise. A fixed seed keeps every run identical.
    private static AudioClip Footstep(string name, float seconds, float brightness, float pitch, int seed)
    {
        var random = new System.Random(seed);
        float noise = 0f;
        return Clip(name, seconds, (t, i) =>
        {
            noise += ((float)random.NextDouble() * 2f - 1f - noise) * brightness;
            float envelope = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 7f / seconds);
            return (Mathf.Sin(2f * Mathf.PI * pitch * t) * .6f + noise * .8f) * envelope * .7f;
        });
    }

    // Frequencies and the slow swell complete whole cycles, so the loop has no click.
    private static AudioClip Drone(string name, float seconds, float low, float high, float grit)
    {
        float Whole(float hertz) => Mathf.Round(hertz * seconds) / seconds;
        float a = Whole(low), b = Whole(high), c = Whole(low * 3.01f);
        return Clip(name, seconds, (t, i) =>
        {
            float swell = .8f + .2f * Mathf.Sin(2f * Mathf.PI * t / seconds);
            float tone = Mathf.Sin(2f * Mathf.PI * a * t) * .45f +
                         Mathf.Sin(2f * Mathf.PI * b * t) * .3f +
                         Mathf.Sin(2f * Mathf.PI * c * t) * grit;
            return tone * swell * .6f;
        });
    }

    // Two clashing rising tones announce the start of a chase.
    private static AudioClip Sting()
    {
        const float seconds = 1.2f;
        return Clip("Chase sting", seconds, (t, i) =>
        {
            float envelope = Mathf.Min(1f, t * 30f) * Mathf.Clamp01((seconds - t) * 2f);
            float rise = 180f * t + 45f * t * t;
            return (Mathf.Sin(2f * Mathf.PI * rise) + Mathf.Sin(2f * Mathf.PI * rise * 1.414f)) *
                   envelope * .3f;
        });
    }

    private void OnDestroy()
    {
        if (curator) curator.OnStateChanged -= CuratorChanged;
        if (echo) echo.Changed -= EchoChanged;
        PickupObject.PickedUp -= ObjectPickedUp;
    }
}
