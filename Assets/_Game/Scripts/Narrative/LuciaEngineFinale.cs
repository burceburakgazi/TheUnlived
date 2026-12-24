using UnityEngine;
using UnityEngine.AI;
using System.Linq;

[DisallowMultipleComponent, DefaultExecutionOrder(-510)]
public sealed class LuciaEngineFinale : MonoBehaviour
{
    public bool Restored { get; private set; }
    private CausalityEngine engine;
    private OrbSocket[] sockets;
    private readonly Transform[] balls = new Transform[3];
    private readonly Vector3[] start = new Vector3[3];
    private Light radiance;
    private AudioClip chord;
    private AudioSource sound;
    private float elapsed;
    private bool moving;
    private CuratorAI[] guards;

    T[] InMuseum<T>() where T : Component =>
        gameObject.scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    void Start()
    {
        var engines = InMuseum<CausalityEngine>();
        if (engines.Length != 1)
        {
            Debug.LogWarning("Lucia finale needs one CausalityEngine in this scene.",this);
            enabled=false;
            return;
        }
        engine=engines[0];
        sockets=InMuseum<OrbSocket>().Where(s=>s.AcceptedOrbType==OrbType.Causality).ToArray();
        Check();
    }

    void Update()
    {
        if (!Restored) Check();
        else if (guards!=null) StopGuards();
    }

    void LateUpdate()
    {
        if (!Restored) Check();
        if (!moving) return;
        elapsed+=Time.deltaTime;
        for(int i=0;i<3;i++)
        {
            float u=Mathf.Clamp01((elapsed-i*.18f)/2.4f);
            float wave=Mathf.Sin(Mathf.PI*u);
            if(balls[i]) balls[i].position=start[i]+Vector3.up*(.32f*wave*wave);
        }
        if(radiance) radiance.intensity=4f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/2.8f)),2);
        if(elapsed>=2.8f) FinishMotion();
    }

    void Check()
    {
        if (!engine || !engine.IsSolved || Restored) return;
        var a=GetComponent<LuciaLockedMemory>();
        var b=GetComponent<LuciaStationClock>();
        var c=GetComponent<LuciaLastWord>();
        if(!a || !b || !c) return;
        var orbs=new[]{a.opportunity,b.amber,c.sapphire};
        var match=new OrbSocket[3];
        for(int i=0;i<3;i++)
        {
            var orb=orbs[i];
            if(!orb) return;
            match[i]=sockets.FirstOrDefault(s=>s && s.CurrentOrb==orb && s.HasCorrectOrb());
            if(!match[i]) return;
        }
        if(match.Distinct().Count()!=3) return;
        Restored=true;
        for(int i=0;i<3;i++)
        {
            match[i].LockSocket();
            balls[i]=orbs[i].transform;
            start[i]=balls[i].position;
        }
        guards=InMuseum<CuratorAI>();
        StopGuards();
        var lamp=new GameObject("Lucia - restored light");
        lamp.transform.SetParent(engine.transform,false);
        lamp.transform.position=start[1]+Vector3.up*.48f;
        radiance=lamp.AddComponent<Light>();
        radiance.type=LightType.Point;
        radiance.color=new Color(1f,.73f,.31f);
        radiance.range=3f;
        radiance.intensity=0;
        moving=true;
        PlayChord();
        Debug.Log("LUCIA: Causality restored. Final Exhibition.",engine);
    }

    void StopGuards()
    {
        bool waiting=false;
        foreach(var brain in guards)
        {
            if (!brain || !brain.isActiveAndEnabled) continue;
            // Let a capture in progress release player controls first.
            if (brain.CurrentState==CuratorState.Contain) { waiting=true; continue; }
            brain.enabled=false;
            var nav=brain.GetComponent<NavMeshAgent>();
            if(nav && nav.isActiveAndEnabled && nav.isOnNavMesh)
            {
                nav.isStopped=true;
                if(!nav.isOnOffMeshLink) nav.ResetPath();
                nav.velocity=Vector3.zero;
            }
        }
        if(!waiting) guards=null;
    }

    void PlayChord()
    {
        const int rate=24000;
        float[] data=new float[rate*3];
        float[] notes={293.665f,369.994f,440f};
        for(int i=0;i<notes.Length;i++)
        {
            int offset=i*4320;
            for(int n=offset;n<data.Length;n++)
            {
                float t=(n-offset)/(float)rate;
                float phase=t*notes[i]*2*Mathf.PI;
                data[n]+=.14f*Mathf.Min(1,t*90)*Mathf.Exp(-2.4f*t)*
                    (Mathf.Sin(phase)+.18f*Mathf.Sin(2.01f*phase));
            }
        }
        chord=AudioClip.Create("Three memories",data.Length,1,rate,false);
        chord.SetData(data,0);
        sound=gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.spatialBlend=0;
        sound.PlayOneShot(chord);
    }

    void FinishMotion()
    {
        if(!moving) return;
        moving=false;
        for(int i=0;i<3;i++) if(balls[i]) balls[i].position=start[i];
        if(radiance) Destroy(radiance.gameObject);
    }

    void OnDisable() => FinishMotion();
    void OnDestroy()
    {
        if(sound) Destroy(sound);
        if(chord) Destroy(chord);
    }
}
