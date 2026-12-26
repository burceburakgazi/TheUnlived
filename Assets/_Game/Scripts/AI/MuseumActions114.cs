using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent,RequireComponent(typeof(Animator))]
public sealed class MuseumActions114 : MonoBehaviour
{
    public CuratorAI guard;
    public LuciaEcho111 echo;
    [Range(.04f,.35f)] public float blendSeconds=.13f;
    Animator rig;
    NavMeshAgent agent;
    int search,warn,point,move,last;
    void Awake()
    {
        rig=GetComponent<Animator>();
        agent=GetComponentInParent<NavMeshAgent>();
        if(!agent || !rig.runtimeAnimatorController || (!guard && !echo)){enabled=false;return;}
        var layer=rig.GetLayerName(0)+".";
        search=Animator.StringToHash(layer+"Search");
        warn=Animator.StringToHash(layer+"Warn");
        point=Animator.StringToHash(layer+"Point");
        move=Animator.StringToHash(layer+(guard?"Locomotion":"Echo locomotion"));
    }
    void OnDisable(){last=0;}
    void OnEnable()
    {
        if(rig && rig.isActiveAndEnabled && rig.HasState(0,move))rig.Play(move,0,0);
    }
    void Update()
    {
        if(!rig.isActiveAndEnabled || !agent.isActiveAndEnabled || !agent.isOnNavMesh || Time.timeScale<=0)return;
        int action=0;
        if(guard)
        {
            // Contain is driven by CuratorCaptureFX and takes priority.
            if(guard.IsContained){last=0;return;}
            // Searching an area, and looking closely at an exhibit on patrol.
            bool looking=guard.CurrentState==CuratorState.Investigate ||
                (guard.CurrentState==CuratorState.Patrol && guard.IsWaiting);
            if(looking && !agent.pathPending &&
                (!agent.hasPath || agent.remainingDistance<=agent.stoppingDistance+.14f) &&
                agent.velocity.sqrMagnitude<.09f)action=search;
        }
        else if(echo)
        {
            if(echo.State==LuciaEcho111.Mode.Warn)action=warn;
            if(echo.State==LuciaEcho111.Mode.Point)action=point;
        }
        if(action==last)return;
        var next=action==0?move:action;
        if(rig.HasState(0,next))rig.CrossFadeInFixedTime(next,blendSeconds,0,0);
        last=action;
    }
}
