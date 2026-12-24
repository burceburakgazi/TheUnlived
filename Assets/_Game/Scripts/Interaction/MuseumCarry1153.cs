using UnityEngine;

// Restore the real hand pose before PlayerInteraction evaluates drop, anchor and socket actions.
[DefaultExecutionOrder(-950), DisallowMultipleComponent]
public sealed class MuseumCarry1153 : MonoBehaviour
{
    public Camera lens;
    public CharacterController player;
    [Range(.12f,.28f)] public float reachRadius=.19f;
    Vector3 home, scale;
    float fraction=1;
    bool adjusted;
    readonly RaycastHit[] hits=new RaycastHit[32];
    readonly Collider[] overlaps=new Collider[32];

    void Awake(){home=transform.localPosition;scale=transform.localScale;}
    void Update(){Restore();}
    void OnDisable(){Restore();}
    void Restore()
    {
        if(!adjusted)return;
        transform.localPosition=home;
        transform.localScale=scale;
        adjusted=false;
    }
    bool External(Collider col)=>col && !col.transform.IsChildOf(player.transform);

    bool Clear(Vector3 origin,Vector3 direction,float distance,float radius)
    {
        int n=Physics.OverlapSphereNonAlloc(origin,radius,overlaps,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==overlaps.Length)return false;
        for(int i=0;i<n;i++)if(External(overlaps[i]))return false;
        n=Physics.SphereCastNonAlloc(origin,radius,direction,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==hits.Length)return false;
        for(int i=0;i<n;i++)if(External(hits[i].collider))return false;
        return true;
    }
    void LateUpdate()
    {
        if(!lens || !player || transform.parent!=lens.transform || transform.childCount==0)
        {fraction=1;return;}
        var item=transform.GetChild(0).GetComponent<PickupObject>();
        if(!item || !item.IsHeld){fraction=1;return;}
        Vector3 eye=lens.transform.position;
        Vector3 delta=lens.transform.TransformVector(home);
        float length=delta.magnitude;
        if(length<.05f)return;
        Vector3 direction=delta/length;
        float limit=1;
        if(!Clear(eye,direction,length,reachRadius+.015f))
        {
            // Move along the same screen ray. Scaling by depth preserves apparent size.
            float lo=0,hi=1;
            for(int i=0;i<7;i++)
            {
                float mid=(lo+hi)*.5f;
                if(Clear(eye,direction,length*mid,reachRadius*mid+.015f))lo=mid;
                else hi=mid;
            }
            limit=lo;
        }
        fraction=Mathf.Min(limit,Mathf.MoveTowards(fraction,1,Time.unscaledDeltaTime*5));
        if(fraction>=1)return;
        float depth=Mathf.Max(.001f,fraction);
        transform.localPosition=home*depth;
        transform.localScale=scale*depth;
        adjusted=true;
    }
}
