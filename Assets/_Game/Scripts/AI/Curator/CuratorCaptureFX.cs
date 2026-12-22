using UnityEngine;
using UnityEngine.Rendering;

// Attach to the visual rig only. AI, controls and respawn belong to the existing managers.
[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class CuratorCaptureFX : MonoBehaviour
{
    public CuratorAI brain;
    public Transform player;
    public Transform hand;
    public Material energy;
    [Range(.5f,1.5f)] public float radiusScale = 1f;
    private Animator anim;
    private Quaternion rest, facing;
    private readonly LineRenderer[] lines = new LineRenderer[3];
    private Light pulse;
    private Transform effect;
    private float start;
    private bool running;
    private int capture, walk;
    private AnimatorUpdateMode previousMode;
    private void Awake()
    {
        anim = GetComponent<Animator>();
        if (!brain || !player || !hand || !energy || !anim.runtimeAnimatorController)
        {
            Debug.LogError("Capture FX: missing references. Run Install Capture FX again.",this);
            enabled=false;
            return;
        }
        string layer = anim.GetLayerName(0)+".";
        capture=Animator.StringToHash(layer+"Contain");
        walk=Animator.StringToHash(layer+"Locomotion");
        rest=transform.localRotation;
        effect=new GameObject("Containment Sigil").transform;
        effect.SetParent(transform,false);
        pulse=effect.gameObject.AddComponent<Light>();
        pulse.type=LightType.Point;
        pulse.range=1.25f;
        pulse.shadows=LightShadows.None;
        pulse.color=new Color(.62f,.14f,1f);
        for(int i=0;i<3;i++)
        {
            var child=new GameObject("Arc "+i);
            child.transform.SetParent(effect,false);
            var line=child.AddComponent<LineRenderer>();
            lines[i]=line;
            line.useWorldSpace=false;
            line.loop=true;
            line.sharedMaterial=energy;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.numCornerVertices=3;
            int count=i==1?8:64;
            line.positionCount=count;
            for(int k=0;k<count;k++)
            {
                float angle=2f*Mathf.PI*k/count;
                line.SetPosition(k,new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0f));
            }
        }
        effect.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if(brain) brain.OnPlayerContained+=Begin;
    }

    private void OnDisable()
    {
        if(brain) brain.OnPlayerContained-=Begin;
        Finish();
    }

    private void Begin()
    {
        if(running || !player || !anim || !anim.isActiveAndEnabled) return;
        if(!anim.HasState(0,capture) || !anim.HasState(0,walk))
        {
            Debug.LogError("Capture FX: missing Contain or Locomotion state.",this);
            return;
        }
        running=true;
        start=Time.unscaledTime;
        previousMode=anim.updateMode;
        anim.updateMode=AnimatorUpdateMode.UnscaledTime;
        anim.CrossFadeInFixedTime(capture,.08f,0,0f);
        Vector3 dir=Vector3.ProjectOnPlane(player.position-transform.position,Vector3.up);
        facing=dir.sqrMagnitude>.001f ? Quaternion.LookRotation(dir) : transform.rotation;
        Debug.Log("CAPTURE FX: Started",this);
    }

    private void LateUpdate()
    {
        if(!running) return;
        if(!brain || !brain.IsContained || !hand) { Finish(); return; }
        float t=Time.unscaledTime-start;
        // Reset behind the opaque overlay. Never change the NavMeshAgent transform.
        if(t>=1.34f) { Finish(); return; }
        transform.rotation=Quaternion.RotateTowards(transform.rotation,facing,540f*Time.unscaledDeltaTime);
        if(t<.18f || t>=1.16f)
        {
            if(effect.gameObject.activeSelf) effect.gameObject.SetActive(false);
            return;
        }
        if(!effect.gameObject.activeSelf) effect.gameObject.SetActive(true);
        float amount=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.39f,t))
            *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,1.16f,t)));
        effect.SetPositionAndRotation(hand.position+transform.forward*.115f,transform.rotation);
        pulse.intensity=amount*2.1f;
        for(int i=0;i<lines.Length;i++)
        {
            var line=lines[i];
            float size=radiusScale*(.093f+.058f*i)*(.32f+.68f*amount);
            line.transform.localScale=Vector3.one*size;
            line.transform.localRotation=Quaternion.Euler(0,0,t*(i==1?-145f:95f));
            line.widthMultiplier=(i==1?.011f:.006f)*amount;
        }
    }

    private void Finish()
    {
        if(!running) return;
        running=false;
        if(effect) effect.gameObject.SetActive(false);
        transform.localRotation=rest;
        if(anim)
        {
            anim.updateMode=previousMode;
            if(anim.isActiveAndEnabled && anim.HasState(0,walk))
                anim.CrossFadeInFixedTime(walk,.12f,0,0f);
        }
    }
}
