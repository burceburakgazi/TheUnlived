using UnityEngine;
using UnityEngine.AI;

// Footsteps, NPC voices and museum ambience. Every clip is generated in code, so there are
// no third-party files to credit. Presentation only: it never emits NPC hearing events.
[DisallowMultipleComponent]
public sealed class MuseumAudio : MonoBehaviour
{
    private const int Rate = 44100;

    // Loudness of each layer, before the menu sliders.
    private const float PlayerStepVolume = .32f;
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
            for (int i = 0; i < stepClips.Length; i++) stepClips[i] = MuseumClips.ShoeStep("Player step " + i, 10 + i);
        }
        curatorStep = MuseumClips.Footstep("Curator step", .32f, .05f, 62f, 2);
        echoStep = MuseumClips.ShoeStep("Echo step", 40);
        // Rising notes call the player over; falling notes warn.
        echoCall = MuseumClips.Bell("Echo call", 523.25f, 783.99f);
        echoWarn = MuseumClips.Bell("Echo warning", 622.25f, 415.3f);
        beam = MuseumClips.Beam();
        pickup = MuseumClips.Pickup();
        instance = this;
        hoverTick = MuseumClips.Clip("Hover", .06f, (t, i) =>
            Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 90f) * .5f);
        clickTock = MuseumClips.Clip("Click", .18f, (t, i) =>
            (Mathf.Sin(2f * Mathf.PI * 520f * t) + .6f * Mathf.Sin(2f * Mathf.PI * 1040f * t)) *
            Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 32f) * .45f);
        chaseSting = MuseumClips.Sting();
        entrance = Source("Curator entrance", transform, 0f, 1f, 2f);
        entrance.clip = MuseumClips.Entrance();
        containment = UnityEngine.Object.FindAnyObjectByType<CuratorContainment>();
        PickupObject.PickedUp += ObjectPickedUp;

        // 2D bed for the whole museum, plus two located sources the player can walk around.
        room = Source("Room tone", transform, 0f, 1f, 2f);
        Loop(room, MuseumClips.Drone("Room tone", 8f, 55f, 82.5f, .25f));
        voice = Source("Interface", transform, 0f, 1f, 2f);
        if (journal && journal.terminal)
        {
            terminalHum = Source("Terminal hum", journal.terminal.transform, 1f, 1.5f, 11f);
            Loop(terminalHum, MuseumClips.Drone("Terminal hum", 4f, 220f, 330f, .05f));
        }
        var engine = UnityEngine.Object.FindAnyObjectByType<CausalityEngine>();
        if (engine)
        {
            engineHum = Source("Engine hum", engine.transform, 1f, 1.5f, 13f);
            Loop(engineHum, MuseumClips.Drone("Engine hum", 4f, 98f, 147f, .12f));
        }

        if (player) playerSteps = Source("Player steps", player.transform, 0f, 1f, 2f);

        if (curator)
        {
            curatorWalker = Build(curator.GetComponent<NavMeshAgent>(), curator.transform, 2f, 20f);
            Loop(curatorWalker.hum, MuseumClips.Drone("Curator hum", 4f, 73.5f, 77.75f, .1f));
            curator.OnStateChanged += CuratorChanged;
        }
        if (echo)
        {
            echoWalker = Build(echo.agent, echo.transform, 1.2f, 12f);
            Loop(echoWalker.hum, MuseumClips.Breath());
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

    private void OnDestroy()
    {
        if (curator) curator.OnStateChanged -= CuratorChanged;
        if (echo) echo.Changed -= EchoChanged;
        PickupObject.PickedUp -= ObjectPickedUp;
    }
}
