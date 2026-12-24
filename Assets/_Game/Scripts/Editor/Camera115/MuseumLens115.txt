using UnityEngine;
using Unity.Cinemachine;

// MouseLook owns pitch and yaw. The Brain outputs the collision-safe pose after movement.
[DefaultExecutionOrder(900), DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class MuseumLens115 : MonoBehaviour
{
    [SerializeField] LayerMask solids=Physics.DefaultRaycastLayers;
    [SerializeField,Range(.06f,.2f)] float clearance=.135f;
    [SerializeField,Range(.01f,.05f)] float near=.03f;
    [SerializeField,Min(.5f)] float recovery=3.5f;
    [SerializeField] bool obstructed;
    readonly RaycastHit[] hits=new RaycastHit[32];
    readonly Collider[] overlaps=new Collider[32];
    Camera output;
    CharacterController body;
    MouseLook look;
    CuratorContainment manager;
    CinemachineBrain brain;
    CinemachineCamera rig;
    Vector3 home;
    float originalNear, fraction=1f;
    bool started;

    void Start()
    {
        output=GetComponent<Camera>();
        body=GetComponentInParent<CharacterController>();
        look=GetComponent<MouseLook>();
        manager=Object.FindAnyObjectByType<CuratorContainment>();
        if(!body || !look || transform.parent!=body.transform || GetComponent<CinemachineBrain>() ||
           Object.FindAnyObjectByType<CinemachineVirtualCameraBase>())
        {
            Debug.LogError("Camera 115: check Player camera hierarchy or existing Cinemachine rig.",this);
            enabled=false;
            return;
        }
        home=transform.localPosition;
        originalNear=output.nearClipPlane;
        var go=new GameObject("CM Player 115");
        go.transform.SetPositionAndRotation(transform.position,transform.rotation);
        rig=go.AddComponent<CinemachineCamera>();
        rig.Lens=LensSettings.FromCamera(output);
        brain=gameObject.AddComponent<CinemachineBrain>();
        brain.UpdateMethod=CinemachineBrain.UpdateMethods.ManualUpdate;
        started=true;
        output.nearClipPlane=near;
    }

    bool Foreign(Collider c) => c && !c.transform.IsChildOf(body.transform);

    bool Blocked(Vector3 point,float radius)
    {
        int n=Physics.OverlapSphereNonAlloc(point,radius,overlaps,solids,QueryTriggerInteraction.Ignore);
        if(n==overlaps.Length)return true;
        for(int i=0;i<n;i++)if(Foreign(overlaps[i]))return true;
        return false;
    }

    float Limit(Vector3 origin,Vector3 delta,float radius)
    {
        float length=delta.magnitude;
        if(length<.001f)return 1f;
        if(Blocked(origin,radius))return Blocked(origin+delta,radius) ? 0f : 1f;
        int n=Physics.SphereCastNonAlloc(origin,radius,delta/length,hits,length,solids,QueryTriggerInteraction.Ignore);
        if(n==hits.Length)return 0;
        float max=length;
        for(int i=0;i<n;i++)
            if(Foreign(hits[i].collider))max=Mathf.Min(max,Mathf.Max(0f,hits[i].distance-.015f));
        if(Blocked(origin+delta*(max/length),radius))
        {
            float low=0,high=max;
            for(int i=0;i<8;i++)
            {
                float mid=(low+high)*.5f;
                if(Blocked(origin+delta*(mid/length),radius))high=mid;
                else low=mid;
            }
            max=low;
        }
        return max/length;
    }

    void LateUpdate()
    {
        if(!started || !output || !output.enabled || !rig || !brain || !body || !look)return;
        // The existing cutscenes control the same physical camera while gameplay is locked.
        if(!look.isActiveAndEnabled || !body.enabled || Time.timeScale<=0 ||
           (manager && manager.IsProcessing))return;
        Vector3 origin=body.transform.TransformPoint(body.center);
        Vector3 delta=body.transform.TransformPoint(home)-origin;
        float halfHeight=near*Mathf.Tan(output.fieldOfView*Mathf.Deg2Rad*.5f);
        float radius=Mathf.Max(clearance,Mathf.Sqrt(near*near+halfHeight*halfHeight*
            (1+output.aspect*output.aspect))+.012f);
        float limit=Limit(origin,delta,radius);
        obstructed=limit<.999f;
        fraction=Mathf.Min(limit,Mathf.MoveTowards(fraction,1f,recovery*Time.deltaTime/Mathf.Max(.01f,delta.magnitude)));
        rig.transform.SetPositionAndRotation(origin+fraction*delta,transform.rotation);
        var lens=LensSettings.FromCamera(output);
        lens.NearClipPlane=near;
        rig.Lens=lens;
        brain.ManualUpdate();
    }

    void OnEnable()
    {
        if(!started)return;
        if(rig)rig.enabled=true;
        if(brain)brain.enabled=true;
    }
    void OnDisable()
    {
        if(!started)return;
        if(brain)brain.enabled=false;
        if(rig)rig.enabled=false;
        if(output && (!manager || !manager.IsProcessing) && look && look.enabled && Time.timeScale>0)
        {
            transform.localPosition=home;
            output.nearClipPlane=originalNear;
        }
    }
    void OnDestroy()
    {
        if(rig)Destroy(rig.gameObject);
        if(brain)Destroy(brain);
    }
}
