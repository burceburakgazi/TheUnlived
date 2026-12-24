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
    Camera view;
    Vector3 oldPosition, shotPosition, aim;
    Quaternion oldRotation;
    float oldFov, oldNear, frameFov, oldSpeed;
    bool oldOcclusion, framed;
    AnimatorCullingMode oldCulling;
    readonly System.Collections.Generic.List<Renderer> hidden=new System.Collections.Generic.List<Renderer>();

    // A short cut from the player's eyes. Only the visual rig and lens move.
    bool Obstructed(Vector3 from,Vector3 to,float radius)
    {
        Vector3 delta=to-from;
        foreach(var hit in Physics.SphereCastAll(from,radius,delta.normalized,delta.magnitude,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            Transform tr=hit.collider.transform;
            if(!tr.IsChildOf(brain.transform) && !tr.IsChildOf(player))return true;
        }
        return false;
    }

    bool Occupied(Vector3 point,float radius)
    {
        foreach(var c in Physics.OverlapSphere(point,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!c.transform.IsChildOf(brain.transform) && !c.transform.IsChildOf(player))return true;
        return false;
    }

    // Bound the helmet, shoulders and the full moving seal in camera space.
    static float Fit(Vector3 local,float radius,float aspect)
    {
        float depth=Mathf.Max(.01f,local.z-radius);
        return Mathf.Max(Mathf.Abs(local.y)+radius,(Mathf.Abs(local.x)+radius)/aspect)/depth;
    }

    bool SelectShot(float aspect,float distance,out Vector3 bestFront)
    {
        Vector3 root=transform.position;
        Vector3 front=facing*Vector3.forward;
        bestFront=front;
        float size=.21f*radiusScale+.055f;
        float[] turns={0,30,-30,60,-60,90,-90,120,-120,150,-150,180};
        float[] angles={-29,-17,-40,0,24};
        bool[] blocked=new bool[turns.Length];
        aspect=Mathf.Max(.5f,aspect);
        // Prefer a full-length shot from the open side over pushing into a corner.
        foreach(float len in new float[]{distance,distance*.85f,1.6f,1.38f})
        {
            for(int i=0;i<turns.Length;i++)
            {
                if(blocked[i])continue;
                Vector3 f=Quaternion.AngleAxis(turns[i],Vector3.up)*front;
                Vector3 right=Vector3.Cross(Vector3.up,f);
                Vector3 chest=root+Vector3.up*1.55f;
                Vector3 head=root+Vector3.up*1.94f+f*.09f;
                Vector3 seal=chest+right*.34f+f*.85f;
                Vector3 shoulder=chest-right*.36f;
                if(Occupied(seal,size) || Obstructed(chest,seal,size) ||
                   Occupied(shoulder,.12f) || Obstructed(chest,shoulder,.12f))
                {
                    blocked[i]=true;
                    continue;
                }
                foreach(float angle in angles)
                {
                    Vector3 axis=Quaternion.AngleAxis(angle,Vector3.up)*f;
                    Vector3 pos=root+axis*len+Vector3.up*1.62f;
                    Vector3 center=chest+right*.14f+f*.23f;
                    Quaternion inv=Quaternion.Inverse(Quaternion.LookRotation(center-pos));
                    float tangent=Fit(inv*(head-pos),.23f,aspect);
                    tangent=Mathf.Max(tangent,Fit(inv*(seal-pos),size,aspect));
                    tangent=Mathf.Max(tangent,Fit(inv*(shoulder-pos),.19f,aspect));
                    tangent=Mathf.Max(tangent,Fit(inv*(root+Vector3.up*1.08f-pos),.10f,aspect));
                    float fov=Mathf.Max(44f,2f*Mathf.Rad2Deg*Mathf.Atan(tangent/.84f));
                    if(fov>84f || Occupied(pos,.24f) || Obstructed(chest,pos,.22f) ||
                       Obstructed(head,pos,.16f) || Obstructed(seal,pos,size) ||
                       Obstructed(shoulder,pos,.12f))continue;
                    bestFront=f;
                    shotPosition=pos;
                    aim=center;
                    frameFov=fov+3f;
                    return true;
                }
            }
        }
        return false;
    }

    public void Frame(float distance)
    {
        if(!running)Begin();
        if(!running || framed)return;
        var cam=player.GetComponentInChildren<Camera>();
        if(!cam)cam=Camera.main;
        if(!cam || !cam.isActiveAndEnabled || cam.transform==player || cam.orthographic)return;
        Physics.SyncTransforms();
        if(!SelectShot(cam.aspect, distance, out Vector3 bestFront))
        {
            Debug.LogWarning("Capture FX: no clear angle, keeping player view.",this);
            return;
        }
        view=cam;framed=true;
        oldPosition=view.transform.localPosition;
        oldRotation=view.transform.localRotation;
        oldFov=view.fieldOfView;
        oldNear=view.nearClipPlane;
        oldOcclusion=view.useOcclusionCulling;
        view.useOcclusionCulling=false;
        view.nearClipPlane=Mathf.Min(.07f,oldNear);
        foreach(var r in player.GetComponentsInChildren<Renderer>())
            if(r.enabled && !r.transform.IsChildOf(brain.transform)){hidden.Add(r);r.enabled=false;}
        facing=Quaternion.LookRotation(bestFront);
        transform.rotation=facing;
        Compose(0);
    }
    void Compose(float t)
    {
        if(!framed || !view)return;
        view.transform.SetPositionAndRotation(shotPosition,Quaternion.LookRotation(aim-shotPosition));
        view.fieldOfView=frameFov-3f*Mathf.SmoothStep(0,1,t/1.2f);
    }
    public void Release(){Finish();}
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
        if(running || !isActiveAndEnabled || !brain || !brain.isActiveAndEnabled || !brain.IsContained || !player || !anim || !anim.isActiveAndEnabled) return;
        if(!anim.HasState(0,capture) || !anim.HasState(0,walk))
        {
            Debug.LogError("Capture FX: missing Contain or Locomotion state.",this);
            return;
        }
        running=true;
        start=Time.unscaledTime;
        previousMode=anim.updateMode;
        oldSpeed=anim.speed;
        oldCulling=anim.cullingMode;
        anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        anim.speed=.76f;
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
        float elapsed=Time.unscaledTime-start;
        Compose(elapsed);
        float t=elapsed*.76f;
        // Reset behind the opaque overlay. Never change the NavMeshAgent transform.
        if(!framed && t>=1.34f) { Finish(); return; }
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
        if(framed && view)
        {
            view.transform.SetLocalPositionAndRotation(oldPosition,oldRotation);
            view.fieldOfView=oldFov;
            view.nearClipPlane=oldNear;
            view.useOcclusionCulling=oldOcclusion;
        }
        framed=false;view=null;
        foreach(var r in hidden)if(r)r.enabled=true;
        hidden.Clear();
        if(effect) effect.gameObject.SetActive(false);
        transform.localRotation=rest;
        if(anim)
        {
            anim.updateMode=previousMode;
            anim.speed=oldSpeed;
            anim.cullingMode=oldCulling;
            if(anim.isActiveAndEnabled && anim.HasState(0,walk))
                anim.CrossFadeInFixedTime(walk,.12f,0,0f);
        }
    }
}
