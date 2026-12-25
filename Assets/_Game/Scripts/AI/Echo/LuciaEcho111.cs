using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using TMPro;

// The Echo observes progress. It never writes a puzzle answer or moves a quest item.
[DefaultExecutionOrder(150)]
public sealed class LuciaEcho111 : MonoBehaviour
{
    public enum Mode { Dormant, Arrival, Idle, Wander, Investigate, Approach, Guide, Warn, Retreat, Dissolve, WaitForPlayer, Point, Hide, Regroup }
    public LuciaJournal journal;
    public CausalityEngine engine;
    public CuratorAI guard;
    public NPCConfig config;
    public NPCPerception sight;
    public NPCHearing ears;
    public NavMeshAgent agent;
    public Animator rig;
    public Transform figure;
    public ParticleSystem sparks;
    public TMP_Text caption;
    [Header("Echo 113")]
    [Min(1.5f)] public float personalSpace=2.5f;
    [Min(4)] public float waitDistance=5f;
    [Min(3)] public float dangerRadius=7.5f;
    [Min(1)] public float pointSeconds=4f;
    [Min(0)] public float hintCooldown=8f;
    [Min(2)] public float warningRepeat=9f;
    EchoTrail trail;
    bool warnedChase;
    float nextWarning;
    [SerializeField] Transform focus;
    EchoGesture113 gesture;
    EchoCover113 cover;
    Transform used,unused;
    bool foundCover;
    float clearSince=-1, checkCover, lastMove;
    Vector3 lastPos;
    int step;
    bool Guiding=>state==Mode.Guide || state==Mode.WaitForPlayer || state==Mode.Point || state==Mode.Regroup;
    bool Alert=>state==Mode.Warn || state==Mode.Retreat || state==Mode.Hide;
    float Gap=>Vector3.Distance(transform.position,player.position);
    int Step=>Flags*64+(drawer && drawer.IsOpen?1:0)+(drawer && drawer.key && drawer.key.IsHeld?2:0)+
        (book && book.bookmark && book.bookmark.IsHeld?4:0)+(book && book.Placed?8:0)+
        (evidence && evidence.HasTicketIn(true)?16:0)+(evidence && evidence.HasTicketIn(false)?32:0);
    public bool logStates=true;
    [SerializeField] Mode state;
    public Mode State=>state;
    public event System.Action<Mode> Changed;
    LuciaLastWord book;
    LuciaLockedMemory drawer;
    LuciaStationClock clock;
    Transform player;
    float since, nextHint, nextSense, nextMeet, lineUntil, quietUntil, nextAuto, retry, alarmUntil;
    int progress, patrolIndex;
    bool a,started,requested,paused;
    string line;
    Vector3 target;
    NavMeshPath path;
    LuciaEvidencePanel evidence;
    static readonly int Speed=Animator.StringToHash("Speed");
    Vector3 Desk=>journal.transform.position-journal.transform.forward*1.85f;
    Vector3 Terminal=>journal.terminal.transform.position+new Vector3(1.65f,0,.1f);
    int Flags=>(journal.OfferRead?1:0)|(journal.DepartureRestored?2:0)|(journal.WordRestored?4:0);
    float Now=>Time.time;
    float Age=>Now-since;
    bool Near=>!agent.pathPending && (!agent.hasPath || agent.remainingDistance<agent.stoppingDistance+.18f);
    void Awake()
    {
        if(!journal || !journal.desk || !journal.desk.manager || !journal.interaction ||
           !journal.terminal || !engine || !guard || !agent || !sight || !ears || !rig || !config || !figure || !sparks || !caption)
        {Debug.LogError("Echo: incomplete installer references.",this);enabled=false;return;}
        path=new NavMeshPath();
        if(!TryGetComponent(out trail)) trail=gameObject.AddComponent<EchoTrail>();
        evidence=journal.GetComponentInChildren<LuciaEvidencePanel>(true);
        player=journal.interaction.transform;
        book=journal.GetComponent<LuciaLastWord>();
        drawer=journal.GetComponent<LuciaLockedMemory>();
        clock=journal.GetComponent<LuciaStationClock>();
        gesture=new EchoGesture113(figure);
        cover=new EchoCover113(guard.transform,gameObject.scene.GetRootGameObjects());
        foreach(var clue in journal.GetComponentsInChildren<LuciaExhibitClue>(true))
            if(clue.ticket){if(clue.writer)used=clue.transform;else unused=clue.transform;}
        caption.transform.parent.gameObject.SetActive(false);
        figure.gameObject.SetActive(false);
        agent.enabled=sight.enabled=ears.enabled=false;
    }
    void Change(Mode mode)
    {
        state=mode;since=lastMove=Now;lastPos=transform.position;
        if(agent.isActiveAndEnabled && agent.isOnNavMesh) {agent.ResetPath();agent.isStopped=false;}
        if(logStates) Debug.Log("ECHO / "+mode,this);
        Changed?.Invoke(mode);
    }
    void Say(string s,float duration=5f){line=s;lineUntil=Now+duration;}
    // The hidden line of the "Even Echo Remembers" Easter egg.
    public void Confide(string words){Say(words,8);previous=-999;}
    void Face(Vector3 p)
    {
        Vector3 d=Vector3.ProjectOnPlane(p-transform.position,Vector3.up);
        if(d.sqrMagnitude>.01f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),Time.deltaTime*240f);
    }
    bool Walk(Mode mode,Vector3 goal,float speed)
    {
        if(!NavMesh.SamplePosition(goal,out var h,1.85f,agent.areaMask) ||
           !agent.CalculatePath(h.position,path) || path.status!=NavMeshPathStatus.PathComplete) return false;
        Change(mode);agent.speed=speed;target=h.position;
        if(agent.SetPath(path)) return true;
        Change(Mode.Idle);return false;
    }
    bool Wake()
    {
        if(Now<retry) return false;
        retry=Now+2;
        var p=journal.terminal.transform.position+new Vector3(-1.55f,0,1.05f);
        if(!NavMesh.SamplePosition(p,out var h,2f,NavMesh.AllAreas)) return false;
        transform.position=h.position;
        agent.enabled=true;
        if(!agent.isOnNavMesh){agent.enabled=false;return false;}
        sight.enabled=ears.enabled=true;
        figure.gameObject.SetActive(true);
        started=true;
        a=journal.desk.manager.CurrentReality==RealityType.A;
        progress=Flags;
        Change(Mode.Arrival);
        Say("Echo is here to help you. Press H when you need guidance.",6);
        return true;
    }
    void LateUpdate()
    {
        if(gesture!=null && started && figure && figure.gameObject.activeInHierarchy)
            gesture.Apply(Alert,state==Mode.Point && !paused?focus:null);
    }
    Transform SelectGoal(out string text)
    {
        var terminal=journal.terminal.transform;
        if(!journal.terminal.IsActivated)
        {
            text="Colours remember where they belong.";
            return terminal;
        }
        if(Flags==7)
        {
            text="What you gathered wants to be whole.";
            return engine.transform;
        }
        if(drawer && !journal.OfferRead && drawer.IsOpen)
        {
            text=a?"What you opened waits in the other life.":"Something there still wants to be read.";
            return a?terminal:drawer.letter.transform;
        }
        if(drawer && !journal.OfferRead && drawer.key && drawer.key.IsHeld)
        {
            text=!drawer.key.IsAnchored?"Hold on to it before you cross.":a?"It opens nothing here.":"Somewhere, something fits it.";
            return a?terminal:drawer.keySlot;
        }
        if(book && !journal.WordRestored && (book.Placed || (book.bookmark && book.bookmark.IsHeld)))
        {
            text=a?"The story goes on elsewhere.":"A margin can remember more than a page.";
            return a?terminal:book.slot;
        }
        if(!journal.DepartureRestored && journal.BothTickets && clock && clock.source)
        {
            text=a?"Time behaves differently over there.":"Her two journeys disagree about something.";
            return a?terminal:clock.source.transform;
        }
        if(!journal.DepartureRestored && !journal.BothTickets && evidence &&
            (journal.OfferRead || evidence.HasTicketIn(true) || evidence.HasTicketIn(false)))
        {
            if(evidence.HasTicketIn(a))
            {text="Its partner is not in this life.";return terminal;}
            text="Small things often travel in pairs.";
            return a?used:unused;
        }
        if(!journal.OfferRead && drawer && drawer.key)
        {
            text=a?"Not everything she packed was for the journey.":"She left something with her other self.";
            return a?drawer.key.transform:terminal;
        }
        text=a?"Something thin and golden keeps a place.":"Somewhere, her words were finished.";
        return a && book && book.bookmark?book.bookmark.transform:terminal;
    }
    // Where the Curator is, seen from the way the player is looking.
    string Bearing()
    {
        var view=Camera.main?Camera.main.transform:player;
        Vector3 to=Vector3.ProjectOnPlane(guard.transform.position-view.position,Vector3.up);
        float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(view.forward,Vector3.up),to,Vector3.up);
        return Mathf.Abs(angle)<45?"ahead of you":Mathf.Abs(angle)>135?"behind you":
            angle>0?"to your right":"to your left";
    }
    string Warning()=>guard.IsChasing
        ?"He has seen you - "+Bearing()+". Get out of his sight."
        :"The Curator is "+Bearing()+". Stay quiet.";
    bool Meet()
    {
        Vector3 axis=Vector3.ProjectOnPlane(transform.position-player.position,Vector3.up).normalized;
        foreach(float turn in new[]{0f,45f,-45f,90f,-90f})
        {
            var p=player.position+Quaternion.Euler(0,turn,0)*axis*(personalSpace+.25f);
            if(NavMesh.SamplePosition(p,out var h,.55f,agent.areaMask) &&
                Vector3.Distance(h.position,player.position)>=personalSpace &&
                Walk(Mode.Regroup,h.position,config.investigateSpeed))return true;
        }
        return false;
    }
    void Guide(bool manual)
    {
        step=Step;
        focus=SelectGoal(out string text);
        Say(text,7);
        nextAuto=Now+35;
        if(!focus || !focus.gameObject.activeInHierarchy){Change(Mode.Idle);return;}
        if(manual)
        {
            var figureLook=figure.GetComponentInChildren<Renderer>();
            trail.Show(player.position,focus.position,agent.areaMask,figureLook?figureLook.sharedMaterial:null);
        }
        if(Gap<=waitDistance || !Meet()) BeginRoute(text);
        quietUntil=Now+3;
    }
    bool BeginRoute(string text)
    {
        bool terminal=focus==journal.terminal.transform;
        bool motor=focus==engine.transform;
        var desk=journal.transform;
        float offset=Vector3.Dot(focus.position-desk.position,desk.right);
        var anchor=desk.position+desk.right*offset-desk.forward*1.35f;
        float first=offset<0?-1:1;
        foreach(float side in new[]{first,-first,0f})
        {
            Vector3 goal=terminal?Terminal+Vector3.forward*side*.75f:
                motor?engine.transform.position+Vector3.right*1.7f+Vector3.forward*side*.8f:
                anchor+desk.right*side*.88f;
            if(!NavMesh.SamplePosition(goal,out var site,.7f,agent.areaMask) ||
                Vector3.Distance(player.position,site.position)<.8f)continue;
            if(Walk(Mode.Guide,site.position,config.investigateSpeed)){Say(text,6);return true;}
        }
        Change(Mode.Idle);Say(text,6);nextAuto=Now+15;return false;
    }
    void Follow()
    {
        if(!focus || !focus.gameObject.activeInHierarchy || step!=Step)
        {Guide(false);return;}
        if(state==Mode.Point)
        {
            Face(focus.position);
            if(Age>pointSeconds)Change(Mode.Idle);
            return;
        }
        if(state==Mode.WaitForPlayer)
        {
            Face(player.position);
            if(Gap<waitDistance-.95f)
            {focus=SelectGoal(out var hint);if(focus)BeginRoute(hint);else Change(Mode.Idle);}
            else if(Age>15)Change(Mode.Idle);
            return;
        }
        if(state==Mode.Regroup)
        {
            if(Gap<=personalSpace+.85f || Near || Age>8)
            {focus=SelectGoal(out var hint);if(focus)BeginRoute(hint);else Change(Mode.Idle);}
            return;
        }
        if(Gap>waitDistance)
        {Change(Mode.WaitForPlayer);if(Now>=lineUntil)Say("I will wait here.",3);return;}
        if(Near && Vector3.Distance(transform.position,target)<1f)
        {
            Change(Mode.Point);Face(focus.position);
            SelectGoal(out var hint);Say(hint,pointSeconds);return;
        }
        if(Vector3.Distance(transform.position,lastPos)>.15f){lastMove=Now;lastPos=transform.position;}
        if(Age>18 || Now-lastMove>2.5f){Change(Mode.Idle);Say("My path is blocked. Try the other side.");nextHint=Now;}
    }
    void Wander()
    {
        Vector3[] route={Terminal,Desk+Vector3.forward*1.4f,engine.transform.position+Vector3.left*1.7f,
                         Terminal+Vector3.forward*2.7f};
        if(!Walk(Mode.Wander,route[patrolIndex++%route.Length],config.patrolSpeed)) Change(Mode.Idle);
    }
    void Flee()
    {
        foundCover=cover.Choose(agent,guard.transform,player.position,out var place) &&
            Walk(Mode.Retreat,place,config.chaseSpeed);
        checkCover=Now+2;
        if(foundCover)return;
        Vector3 away=Vector3.ProjectOnPlane(transform.position-guard.transform.position,Vector3.up).normalized;
        foreach(float angle in new[]{0f,60f,-60f,110f,-110f})
        {
            var p=transform.position+Quaternion.Euler(0,angle,0)*away*5f;
            if(Vector3.Distance(p,player.position)>2 && Walk(Mode.Retreat,p,config.chaseSpeed)) return;
        }
        Change(Mode.Retreat);
    }
    void Update()
    {
        gesture?.ResetPose();
        bool called=Keyboard.current!=null && Keyboard.current.hKey.wasPressedThisFrame;
        if(!started && !journal.terminal.IsActivated && !called) return;
        bool free=Time.timeScale>0 && !journal.IsOpen && !journal.desk.manager.IsTransitioning &&
            journal.interaction.isActiveAndEnabled && Cursor.lockState==CursorLockMode.Locked &&
            (!journal.inspection || (!journal.inspection.IsOpen && !journal.inspection.IsAnimating)) &&
            (!clock || !clock.Active) && (!book || !book.Active);
        if(!started)
        {
            if(called) retry=0;
            if(!free || !Wake()) return;
            if(called) requested=true;
        }
        if(engine.IsSolved && state!=Mode.Dissolve)
        {
            Change(Mode.Dissolve);
            sight.enabled=ears.enabled=false;
            Say("You have spent years wondering what she would have chosen. But she already chose, Jason.",6);
        }
        if(state==Mode.Dissolve)
        {
            Face(player.position);
            if(Age>=4 && figure.gameObject.activeSelf)
            {sparks.Play();figure.gameObject.SetActive(false);}
            if(Age>6){gameObject.SetActive(false);return;}
            Display(true);return;
        }
        if(!agent.isOnNavMesh)
        {
            Display(false);
            if(Now>=retry){retry=Now+1;if(NavMesh.SamplePosition(transform.position,out var spot,3,agent.areaMask)) agent.Warp(spot.position);}
            return;
        }
        bool reading=(evidence && evidence.group && evidence.group.alpha>.1f) ||
            (journal.desk.note && journal.desk.note.alpha>.1f);
        if(!free || reading)
        {
            agent.isStopped=true;paused=true;rig.SetFloat(Speed,0);Display(false);return;
        }
        if(paused){agent.isStopped=false;paused=false;}
        rig.SetFloat(Speed,agent.velocity.magnitude,.14f,Time.deltaTime);
        Tick();
        Display(true);
    }
    void Tick()
    {
        bool current=journal.desk.manager.CurrentReality==RealityType.A;
        if(current!=a){a=current;requested=true;}
        if(Flags!=progress){progress=Flags;requested=true;nextAuto=Now+35;}
        bool watching=guard.isActiveAndEnabled;
        bool chasing=watching && guard.IsChasing;
        bool danger=watching && (chasing || Vector3.Distance(guard.transform.position,player.position)<dangerRadius ||
            Vector3.Distance(guard.transform.position,transform.position)<dangerRadius*.7f);
        if(danger && !Alert && Now>=alarmUntil)
        {
            requested|=Guiding;
            Change(Mode.Warn);Say(Warning(),3.5f);
            nextWarning=Now+warningRepeat;warnedChase=chasing;
            clearSince=-1;
        }
        // Keep warning while the danger lasts, and at once when a patrol turns into a chase.
        else if(Alert && danger && ((chasing && !warnedChase) || Now>=nextWarning))
        {
            Say(Warning(),3f);
            nextWarning=Now+warningRepeat;warnedChase=chasing;
        }
        if(!chasing) warnedChase=false;
        if(Keyboard.current!=null && Keyboard.current.hKey.wasPressedThisFrame && Now>=nextHint)
        {
            nextHint=Now+hintCooldown;
            if(danger || Alert){Say(Warning(),3.5f);requested=true;}
            else {requested=false;Guide(true);return;}
        }
        if(state==Mode.Warn){Face(guard.transform.position);if(Age>.6f) Flee();return;}
        if(state==Mode.Retreat || state==Mode.Hide)
        {
            if(danger)clearSince=-1;
            else if(clearSince<0)clearSince=Now;
            if(clearSince>=0 && Now-clearSince>1.5f)
            {Change(Mode.Idle);alarmUntil=Now+1;return;}
            if(state==Mode.Retreat && foundCover && Near && Vector3.Distance(transform.position,target)<1)
                Change(Mode.Hide);
            if(state==Mode.Hide)Face(guard.transform.position);
            if(danger && Now>=checkCover)
            {
                checkCover=Now+2;
                if(!foundCover || (state==Mode.Retreat && (Near || Age>7)) ||
                    (state==Mode.Hide && !Physics.Linecast(guard.transform.position+Vector3.up*1.6f,
                     transform.position+Vector3.up*1.6f,1,QueryTriggerInteraction.Ignore)))Flee();
            }
            return;
        }
        if(state==Mode.Arrival)
        {
            Face(journal.terminal.transform.position);
            if(Age>2.2f)
            {if(!Walk(Mode.Wander,Terminal+Vector3.forward*1.6f,config.patrolSpeed)) Change(Mode.Idle);
             nextAuto=Now+24;}
            return;
        }
        if(requested && !danger)
        {
            requested=false;
            Guide(false);
            return;
        }
        if(Guiding){Follow();return;}
        if((state==Mode.Approach || state==Mode.Investigate) && Gap<=personalSpace+.1f)
        {Change(Mode.Idle);Face(player.position);nextMeet=Now+8;return;}
        if(!danger && Now>nextAuto && Now>=nextHint && Flags!=7 && state==Mode.Idle)
        {nextAuto=Now+45; Guide(false);return;}
        if(state==Mode.Approach || state==Mode.Investigate)
        {
            if(Near || Age>5)
            {
                if(sight.CanSeeTarget) Face(player.position);else Face(target);
                if(Age>5 || Now>quietUntil) Change(Mode.Idle);
            }
            return;
        }
        if(Now>nextSense)
        {
            nextSense=Now+.3f;
            if(Now>nextMeet && sight.CanSeeTarget && Vector3.Distance(player.position,transform.position)>personalSpace+.65f)
            {
                Vector3 offset=(transform.position-player.position).normalized*personalSpace+player.right*.9f;
                if(Walk(Mode.Approach,player.position+offset,config.investigateSpeed))
                {nextMeet=Now+12;quietUntil=Now+3;ears.ClearRecentNoise();return;}
            }
            if(!sight.CanSeeTarget && ears.HasRecentNoise && Now>quietUntil)
            {
                var source=ears.LastHeardPosition;ears.ClearRecentNoise();
                quietUntil=Now+4;
                if(Walk(Mode.Investigate,source+(transform.position-source).normalized*personalSpace,config.investigateSpeed))return;
            }
        }
        if(state==Mode.Wander && (Near || Age>12)) Change(Mode.Idle);
        if(state==Mode.Idle){if(sight.CanSeeTarget) Face(player.position);if(Age>config.waypointWaitTime) Wander();}
    }
    int previous=-999;
    string oldLine;
    void Display(bool show)
    {
        var ui=caption.transform.parent.gameObject;
        if(ui.activeSelf!=show)ui.SetActive(show);
        if(!show)return;
        int cd=Mathf.Max(0,Mathf.CeilToInt(nextHint-Now));
        string words=Now<lineUntil?line:"";
        if(previous==cd && words==oldLine)return;
        previous=cd;oldLine=words;
        var panel=(RectTransform)caption.transform.parent;
        panel.anchorMin=words==""?new Vector2(.41f,.047f):new Vector2(.225f,.035f);
        panel.anchorMax=words==""?new Vector2(.59f,.101f):new Vector2(.775f,.162f);
        caption.text="<color=#8CF7E8>ECHO</color>    "+(state==Mode.Dissolve?"":cd>0?"[H]  "+cd+"s":"[H]  Guide")+
            (words==""?"":"\n"+words);
    }
    void OnDisable()
    {
        gesture?.ResetPose();
        gesture?.Apply(false,null);
        gesture?.ResetPose();
        if(caption) caption.transform.parent.gameObject.SetActive(false);
    }
}
