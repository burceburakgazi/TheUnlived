using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Read-only demo instrumentation. No movement, perception or state changes.
public sealed class MuseumProof112 : MonoBehaviour
{
    public CuratorAI curator;
    public LuciaEcho111 echo;
#if UNITY_EDITOR || DEBUG
    sealed class Probe
    {
        public readonly NPCPerception sight;
        public readonly NPCHearing ears;
        public readonly NavMeshAgent agent;
        public readonly Animator animator;
        public readonly HashSet<string> seen=new HashSet<string>();
        public string history="",details="";
        string last;
        float heardAt=-1000f;
        int total;
        public Probe(Component owner,Animator rig)
        {
            sight=owner.GetComponent<NPCPerception>();
            ears=owner.GetComponent<NPCHearing>();
            agent=owner.GetComponent<NavMeshAgent>();
            animator=rig;
            if(ears) ears.OnNoiseHeard+=Hear;
        }
        void Hear(NoiseEvent noise){heardAt=Time.unscaledTime;total++;}
        public void Stop(){if(ears) ears.OnNoiseHeard-=Hear;}
        public void Record(string state)
        {
            if(state==last)return;
            history=last==null?state:last+"  >  "+state;
            last=state;
            seen.Add(state);
        }
        public void Sample(bool active)
        {
            bool on=active && agent && agent.isActiveAndEnabled && agent.isOnNavMesh;
            string distance=active && sight && sight.TargetRoot ?
                Vector3.Distance(sight.transform.position,sight.TargetRoot.position).ToString("0.0")+" m":"--";
            string vision=!active || !sight || !sight.isActiveAndEnabled?"--":sight.CanSeeTarget?"YES":"NO";
            string path=!on?"OFF":agent.pathPending?"Pending":!agent.hasPath?"No path":agent.pathStatus.ToString();
            string anim="--";
            if(active && animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController && animator.isInitialized)
                foreach(var p in animator.parameters)
                    if(p.name=="Speed" && p.type==AnimatorControllerParameterType.Float)
                    {anim=animator.GetFloat(p.nameHash).ToString("0.00");break;}
            string heard=!ears?"missing":total==0?"none":(Time.unscaledTime-heardAt).ToString("0.0")+"s ago";
            details=(active?"ACTIVE":"INACTIVE")+"     "+distance+"     Visible "+vision+
                "\nLast sound   "+heard+"     Total "+total+
                "\nNavMesh   "+path+"     States seen "+seen.Count+
                "\nVelocity   "+(on?agent.velocity.magnitude.ToString("0.00"):"--")+"     Animator Speed   "+anim;
        }
    }

    Probe c,e;
    bool show;
    float next;
    GUIStyle header,body;
    void OnEnable()
    {
        if(!curator || !echo){Debug.LogWarning("Assign both NPCs to MuseumProof112.",this);return;}
        c=new Probe(curator,curator.GetComponentInChildren<Animator>(true));
        e=new Probe(echo,echo.rig);
        curator.OnStateChanged+=CuratorChanged;
        echo.Changed+=EchoChanged;
    }
    void CuratorChanged(CuratorState state)=>c.Record(state.ToString());
    void EchoChanged(LuciaEcho111.Mode state)=>e.Record(state.ToString());
    void OnDisable()
    {
        if(curator)curator.OnStateChanged-=CuratorChanged;
        if(echo)echo.Changed-=EchoChanged;
        c?.Stop();e?.Stop();c=e=null;show=false;
    }
    void Update()
    {
        if(c==null || !curator || !echo)return;
        if(Keyboard.current!=null && Keyboard.current.f3Key.wasPressedThisFrame)
        {show=!show;next=0;}
        if(!show || Time.unscaledTime<next)return;
        next=Time.unscaledTime+.2f;
        bool awake=echo.isActiveAndEnabled && echo.State!=LuciaEcho111.Mode.Dormant;
        if(curator.isActiveAndEnabled)c.Record(curator.CurrentState.ToString());
        if(awake)e.Record(echo.State.ToString());
        c.Sample(curator.isActiveAndEnabled);e.Sample(awake);
    }
    void Card(Probe p,string title,float y,Color accent)
    {
        GUI.color=new Color(.025f,.057f,.086f,.96f);
        GUI.DrawTexture(new Rect(1140,y,440,164),Texture2D.whiteTexture);
        GUI.color=accent;
        GUI.DrawTexture(new Rect(1140,y,4,164),Texture2D.whiteTexture);
        GUI.Label(new Rect(1160,y+8,410,28),title+"    "+p.history,header);
        GUI.color=Color.white;
        GUI.Label(new Rect(1160,y+43,412,118),p.details,body);
    }
    void OnGUI()
    {
        if(!show || c==null || Event.current.type!=EventType.Repaint)return;
        if(header==null)
        {
            header=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};
            header.normal.textColor=Color.white;
            body=new GUIStyle(header){fontSize=18,fontStyle=FontStyle.Normal};
        }
        var old=GUI.matrix;var tint=GUI.color;
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width-1600*scale,0,0),Quaternion.identity,Vector3.one*scale);
        Card(c,"CURATOR",153,new Color(1,.8f,.47f));
        Card(e,"ECHO",327,new Color(.54f,1,.89f));
        GUI.matrix=old;GUI.color=tint;
    }
#endif
}
