using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public class CuratorContainment : MonoBehaviour
{
    [Header("Curator")]
    [SerializeField] private CuratorAI curator;

    [Header("Player References")]
    [SerializeField] private Transform player;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Behaviour movementController;
    [SerializeField] private Behaviour interactionController;
    [SerializeField] private Behaviour noiseEmitter;
    [SerializeField] private Behaviour cameraController;

    [Header("Checkpoint")]
    [SerializeField] private Transform respawnPoint;

    [Header("Containment UI")]
    [SerializeField] private CanvasGroup containmentCanvas;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;

    [Header("Timing")]
    [SerializeField] private float captureDelay = 0.5f;
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float messageDuration = 2.5f;
    [SerializeField] private float fadeOutDuration = 1f;

    [Header("Runtime Debug")]
    [SerializeField] private bool isProcessing;

    private bool movementWasEnabled;
    private bool interactionWasEnabled;
    private bool noiseWasEnabled;
    private bool cameraWasEnabled;

    public bool IsProcessing => isProcessing;
    public bool InEntrance => intro;

    [Header("Museum difficulty")]
    [SerializeField] private bool enablePursuit = true;
    [SerializeField,Min(1)] private int startingLives = 3;
    [SerializeField,Min(1)] private float graceSeconds = 10;
    [SerializeField,Min(1)] private float minimumDistance = 12;
    [SerializeField,Min(1)] private float deskRadius = 3.8f;
    [SerializeField,Min(1)] private float engineRadius = 2.8f;
    [Header("Balanced pursuit")]
    [SerializeField,Range(.2f,1f)] private float shelterScale=.52f;
    [SerializeField,Min(1)] private float sightDistance=14f;
    [SerializeField,Range(60,170)] private float sightAngle=125f;
    [SerializeField,Min(1)] private float pursuitSpeed=4.85f;
    private bool sheltered;
    private int lives;
    private float grace, retry, firstDelay=-1;
    private bool arrived, finished, parked, intro, locked;
    private Vector3 engineCenter;
    private LuciaJournal journal;
    private CausalityEngine engine;
    private NavMeshAgent nav;
    private Vector3 home;
    private TMP_Text badge, caption;
    private Transform shot;
    private Vector3 camPos;
    private Quaternion camRot;
    private float savedScale;
    private bool Ready => journal && curator && nav && player && engine;

    private void Start()
    {
        lives=Mathf.Max(1,startingLives);
        journal=Object.FindAnyObjectByType<LuciaJournal>();
        engine=Object.FindAnyObjectByType<CausalityEngine>();
        if(!curator || !player || !journal || !engine) return;
        nav=curator.GetComponent<NavMeshAgent>();
        if(!nav || transform.IsChildOf(curator.transform) || !movementController || !interactionController || !respawnPoint || !characterController || !containmentCanvas)
        {
            Debug.LogError("Check the CuratorContainmentManager player, checkpoint and canvas references.",this);
            return;
        }
        curator.PursuitSpeed=pursuitSpeed;
        var eyes=curator.GetComponent<NPCPerception>();
        if(eyes) eyes.SetCuratorVision(sightDistance,sightAngle);
        home=curator.transform.position;
        engineCenter=engine.transform.position;
        var slots=engine.GetComponentsInChildren<OrbSocket>(true);
        if(slots.Length==3) engineCenter=(slots[0].SnapPoint.position+slots[1].SnapPoint.position+slots[2].SnapPoint.position)/3f;
        Hide();
        badge=Banner(.888f,.962f,.762f,.978f,27);
        BuildHearts();
        caption=Banner(.10f,.22f,.19f,.81f,36);
        Show(caption,false);
        Show(badge,false);
    }

    TMP_Text Banner(float low,float high,float left,float right,int size)
    {
        var go=new GameObject("Curator status",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        var rect=(RectTransform)go.transform;
        rect.SetParent(journal.hud.transform.parent,false);
        rect.anchorMin=new Vector2(left,low); rect.anchorMax=new Vector2(right,high);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        var bg=go.GetComponent<UnityEngine.UI.Image>();
        bg.raycastTarget=false;
        MuseumTheme.Card(bg,MuseumTheme.Glass,MuseumTheme.Line);
        var label=new GameObject("Status",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var t=label.rectTransform;
        t.SetParent(rect,false);
        t.anchorMin=Vector2.zero; t.anchorMax=Vector2.one;
        t.offsetMin=new Vector2(8,3); t.offsetMax=new Vector2(-8,-3);
        label.font=journal.goal.font; label.color=new Color32(255,220,150,255);
        label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
        label.enableAutoSizing=true; label.fontSizeMax=size; label.fontSizeMin=15;
        return label;
    }
    void Show(TMP_Text label,bool visible)
    {
        if(!label) return;
        label.transform.parent.gameObject.SetActive(visible);
        label.gameObject.SetActive(visible);
    }
    void Hide()
    {
        if(curator) curator.gameObject.SetActive(false);
        parked=false;
    }

    bool Safe()
    {
        Vector3 p=player.position;
        return Vector3.ProjectOnPlane(p-journal.transform.position,Vector3.up).sqrMagnitude<deskRadius*deskRadius*shelterScale*shelterScale ||
            Vector3.ProjectOnPlane(p-engineCenter,Vector3.up).sqrMagnitude<engineRadius*engineRadius*shelterScale*shelterScale;
    }

    bool Spawn()
    {
        int mask=nav.areaMask;
        if(!NavMesh.SamplePosition(player.position,out var origin,3,mask)) return false;
        var path=new NavMeshPath();
        Vector3 best=home;
        float score=float.NegativeInfinity;
        for(int i=-1;i<24;i++)
        {
            float angle=i*Mathf.PI/6;
            var p=i<0?home:origin.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(minimumDistance+(i<12?2:7));
            if(!NavMesh.SamplePosition(p,out var hit,2.5f,mask)) continue;
            float d=Vector3.Distance(hit.position,origin.position);
            if(d<minimumDistance || Mathf.Abs(hit.position.y-origin.position.y)>2) continue;
            if(Vector3.Distance(hit.position,journal.transform.position)<5 || Vector3.Distance(hit.position,engineCenter)<4) continue;
            if(!NavMesh.CalculatePath(origin.position,hit.position,mask,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
            float rating=-Mathf.Abs(d-minimumDistance-1.5f);
            if(rating>score) { best=hit.position; score=rating; }
        }
        if(float.IsNegativeInfinity(score)) return false;
        curator.enabled=false;
        curator.transform.SetPositionAndRotation(best,Quaternion.LookRotation(Vector3.ProjectOnPlane(player.position-best,Vector3.up)));
        curator.gameObject.SetActive(true);
        if(!nav.isActiveAndEnabled || !nav.isOnNavMesh || !nav.Warp(best)) { Hide(); return false; }
        nav.isStopped=true;
        nav.ResetPath();
        parked=true;
        return true;
    }

    private void Update()
    {
        if(!Ready || !badge || finished) return;
        if(engine.IsSolved || !enablePursuit)
        {
            finished=engine.IsSolved;
            if(!finished && !arrived && !curator.gameObject.activeSelf) return;
            arrived=false;
            EndShot();
            Hide(); Show(badge,false); Show(caption,false);
            Debug.Log("LUCIA: Curator dismissed.",this);
            return;
        }
        if(intro || isProcessing) { Show(badge,false); return; }
        bool free=Time.timeScale>0 && !MuseumFlow116.Protected && !journal.IsOpen && journal.interaction.isActiveAndEnabled &&
            !journal.desk.manager.IsTransitioning && Cursor.lockState==CursorLockMode.Locked &&
            (!journal.inspection || (!journal.inspection.IsOpen && !journal.inspection.IsAnimating));
        if(!free)
        {
            Show(badge,false);
            Park();
            return;
        }
        if(!arrived)
        {
            if(!journal.OfferRead && !journal.DepartureRestored && !journal.WordRestored) return;
            if(firstDelay<0) firstDelay=journal.OfferRead?4.6f:1f;
            firstDelay-=Time.deltaTime;
            if(firstDelay>0) return;
            if(!Spawn()) { firstDelay=2; return; }
            arrived=true;
            StartCoroutine(Entrance());
            return;
        }
        bool safe=Safe();
        grace=Mathf.Max(0,grace-Time.deltaTime);
        if(sheltered && !safe) grace=Mathf.Max(grace,1.4f);
        sheltered=safe;
        curator.ProtectedTarget=safe || grace>0;
        Show(badge,true);
        string state=grace>0 ? "PROTECTED  "+Mathf.CeilToInt(grace)+"s" : safe ? "SAFE ZONE" : curator.IsChasing ? "CHASE" : "ON PATROL";
        RefreshHearts(); badge.text=state;
        badge.color=grace>0 || safe ? MuseumTheme.Mint : curator.IsChasing ? MuseumTheme.Coral : MuseumTheme.Gold;
        if(!curator.gameObject.activeInHierarchy)
        {
            retry-=Time.deltaTime;
            if(retry>0) return;
            if(!Spawn()) { retry=2; RefreshHearts(); badge.text="PROTECTED"; return; }
        }

        if(parked)
        {
            if(!nav.isOnNavMesh) { Hide(); retry=1; return; }
            parked=false;
            curator.enabled=true;
            nav.isStopped=false;
            if(curator.IsContained || !nav.hasPath) curator.ResetCurator();
        }
    }
    void Park()
    {
        if(parked || !curator.gameObject.activeInHierarchy) return;
        curator.enabled=false;
        if(nav.isActiveAndEnabled && nav.isOnNavMesh)
        {
            nav.isStopped=true;
            nav.ResetPath();
            nav.velocity=Vector3.zero;
        }
        parked=true;
    }

    Light keyLight;
    Camera lens;
    float originalFov;
    bool originalOcclusion;
    readonly System.Collections.Generic.List<Renderer> hidden=new System.Collections.Generic.List<Renderer>();

    float Clearance(Vector3 aim,Vector3 dir)
    {
        float clear=4.2f;
        foreach(var h in Physics.SphereCastAll(aim,.22f,dir,clear,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!h.collider.transform.IsChildOf(curator.transform))
                clear=Mathf.Min(clear,Mathf.Max(0,h.distance-.12f));
        return clear;
    }

    IEnumerator Entrance()
    {
        intro=true;
        LockPlayer();
        savedScale=Time.timeScale;
        Time.timeScale=0;
        journal.hud.SetActive(false);
        lens=Camera.main;
        if(!lens) lens=player.GetComponentInChildren<Camera>();
        shot=lens?lens.transform:null;
        var root=curator.transform;
        var center=root.position+Vector3.up*1.16f;
        var forward=Vector3.ProjectOnPlane(root.forward,Vector3.up).normalized;
        var axis=forward;
        float length=0;
        Physics.SyncTransforms();
        foreach(float angle in new float[]{0,25,-25,50,-50,75,-75,110,-110,150,-150,180})
        {
            Vector3 dir=Quaternion.Euler(0,angle,0)*forward;
            float space=Mathf.Min(Clearance(center,dir),Clearance(center+Vector3.up*.43f,dir));
            if(space>length) { length=space; axis=dir; }
            if(length>=3.3f) break;
        }
        length=Mathf.Clamp(length,.75f,3.35f);
        root.rotation=Quaternion.LookRotation(axis);
        if(shot)
        {
            camPos=shot.localPosition; camRot=shot.localRotation;
            originalFov=lens.fieldOfView;
            originalOcclusion=lens.useOcclusionCulling;
            lens.useOcclusionCulling=false;
            foreach(var r in player.GetComponentsInChildren<Renderer>())
                if(r.enabled) { hidden.Add(r); r.enabled=false; }
        }
        keyLight=new GameObject("Curator portrait light").AddComponent<Light>();
        keyLight.type=LightType.Point;
        keyLight.color=new Color(1,.76f,.48f);
        keyLight.range=4;
        keyLight.transform.position=center+axis*1.25f+Vector3.up*.95f+root.right*.55f;
        caption.text="THE CURATOR\nBreak his line of sight.   [Space] Skip";
        Show(caption,true);
        for(float t=0;t<4.2f;t+=Time.unscaledDeltaTime)
        {
            if(!intro) yield break;
            float u=Mathf.SmoothStep(0,1,t/4.2f);
            keyLight.intensity=Mathf.Lerp(.4f,4.4f,Mathf.Clamp01(t*1.8f));
            if(shot)
            {
                Vector3 aim=center+Vector3.up*Mathf.Lerp(-.09f,.39f,u);
                Vector3 pos=aim+axis*(length*Mathf.Lerp(1,.61f,u));
                shot.SetPositionAndRotation(pos,Quaternion.LookRotation(aim-pos));
                lens.fieldOfView=Mathf.Lerp(54,36,u);
            }
            if(t>.45f && Keyboard.current!=null && Keyboard.current.spaceKey.wasPressedThisFrame) break;
            yield return null;
        }
        EndShot();
        grace=3f;
    }
    void EndShot()
    {
        if(!intro) return;
        if(keyLight) Destroy(keyLight.gameObject);
        if(lens) { lens.fieldOfView=originalFov; lens.useOcclusionCulling=originalOcclusion; }
        foreach(var r in hidden) if(r) r.enabled=true;
        hidden.Clear();
        if(shot) shot.SetLocalPositionAndRotation(camPos,camRot);
        Show(caption,false);
        Time.timeScale=savedScale;
        intro=false;
        UnlockPlayer();
    }
    [Header("Capture framing 114")]
    [SerializeField,Range(1.85f,3.2f)] float shotDistance=2.35f;
    [SerializeField,Range(1.15f,1.7f)] float holdBeforeFade=1.28f;
    CuratorCaptureFX activeFx;
    UnityEngine.UI.Image curtain;

    void FrameCapture()
    {
        activeFx=curator.GetComponentInChildren<CuratorCaptureFX>(true);
        if(activeFx && activeFx.isActiveAndEnabled) activeFx.Frame(shotDistance);
    }
    void RestoreFrame()
    {
        if(activeFx) activeFx.Release();
        activeFx=null;
    }
    IEnumerator Dip(float from,float to,float duration)
    {
        if(!curtain)
        {
            var overlay=new GameObject("Capture transition",typeof(RectTransform),typeof(Canvas));
            overlay.transform.SetParent(transform,false);
            var cv=overlay.GetComponent<Canvas>();
            cv.renderMode=RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder=31000;
            curtain=new GameObject("Fade",typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            var r=curtain.rectTransform;
            r.SetParent(overlay.transform,false);
            r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            curtain.raycastTarget=false;
        }
        curtain.gameObject.SetActive(true);
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {
            curtain.color=new Color(.04f,.013f,.075f,Mathf.SmoothStep(from,to,t/duration));
            yield return null;
        }
        curtain.color=new Color(.04f,.013f,.075f,to);
        if(to<=0)curtain.gameObject.SetActive(false);
    }
    IEnumerator Escape()
    {
        isProcessing=true;
        LockPlayer();
        FrameCapture();
        yield return new WaitForSecondsRealtime(holdBeforeFade);
        yield return Dip(0,1,.19f);
        RestoreFrame();
        Hide();
        yield return Dip(1,0,.19f);
        UnlockPlayer();
        grace=graceSeconds; retry=0;
        isProcessing=false;
    }

    private void Awake()
    {
        if (containmentCanvas != null)
        {
            containmentCanvas.alpha = 0f;
            containmentCanvas.interactable = false;
            containmentCanvas.blocksRaycasts = false;
        }
    }

    private void OnEnable()
    {
        if (curator != null)
            curator.OnPlayerContained += HandleContainment;
    }

    private void OnDisable()
    {
        if (curator != null)
            curator.OnPlayerContained -= HandleContainment;
        StopAllCoroutines();
        RestoreFrame();
        if(curtain)curtain.gameObject.SetActive(false);
        EndShot();
        if(locked && movementController && interactionController) UnlockPlayer();
        isProcessing=false;
        Show(caption,false); Show(badge,false);
        if(containmentCanvas) { containmentCanvas.alpha=0; containmentCanvas.blocksRaycasts=false; }
    }

    private void HandleContainment()
    {
        if (isProcessing)
            return;

        if (player == null ||
            characterController == null ||
            respawnPoint == null ||
            movementController == null ||
            interactionController == null ||
            containmentCanvas == null)
        {
            Debug.LogError(
                "CONTAINMENT: Missing required references.",
                this
            );

            curator.ResetCurator();
            return;
        }

        if(Ready && badge)
        {
            if(finished || engine.IsSolved) { Hide(); return; }
            if(!arrived || intro || grace>0 || Safe() || MuseumFlow116.Protected || Time.timeScale<=0 || journal.IsOpen || !journal.interaction.isActiveAndEnabled || journal.desk.manager.IsTransitioning || (journal.inspection && (journal.inspection.IsOpen || journal.inspection.IsAnimating))) { Park(); return; }
            lives--;
            Show(badge,false);
            if(lives>0) { StartCoroutine(Escape()); return; }
        }
        StartCoroutine(ContainmentSequence());
    }

    private IEnumerator ContainmentSequence()
    {
        isProcessing = true;

        Debug.Log("CONTAINMENT: Sequence started.");

        LockPlayer();

        FrameCapture();
        yield return new WaitForSecondsRealtime(Mathf.Max(captureDelay,holdBeforeFade));

        if (titleText != null)
            titleText.text = "MEMORY LOST";

        if (subtitleText != null)
        {
            subtitleText.text =
                "Some choices refuse to be remembered.";
        }

        containmentCanvas.blocksRaycasts = true;

        yield return FadeCanvas(1f, fadeInDuration);
        RestoreFrame();

        yield return new WaitForSecondsRealtime(messageDuration);

        MuseumFlow116.Restart();
    }

    UnityEngine.UI.Image[] hearts;
    Sprite heartFull,heartEmpty;
    // Glossy red heart, or a dim hollow one for a lost life. Rendered large and sampled down.
    Sprite MakeHeart(bool full)
    {
        const int n=256;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,true){filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        var colors=new Color[n*n];
        float Curve(float u,float v)
        {
            float q=u*u+v*v-1;
            return q*q*q-u*u*v*v*v;
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f-n*.5f)/(n*.39f),v=(y+.5f-n*.48f)/(n*.37f);
            // Dividing by the slope gives an even, one-pixel soft edge all the way round.
            float f=Curve(u,v), e=.002f;
            float slope=new Vector2(Curve(u+e,v)-f,Curve(u,v+e)-f).magnitude/e;
            float inside=-f/Mathf.Max(.05f,slope)*n*.38f;
            float alpha=Mathf.Clamp01(inside+.5f);
            Color c;
            if(full)
            {
                c=Color.Lerp(new Color32(176,34,66,255),new Color32(255,112,128,255),Mathf.Clamp01(v*.5f+.55f));
                float shine=Mathf.Clamp01(1-new Vector2((u+.48f)*2.6f,(v-.52f)*3.4f).magnitude);
                c=Color.Lerp(c,Color.white,shine*.75f);
                c=Color.Lerp(new Color32(255,214,196,255),c,Mathf.Clamp01((inside-5)/3));
            }
            else
            {
                c=Color.Lerp(new Color(.55f,.42f,.48f),new Color(.11f,.09f,.14f),Mathf.Clamp01((inside-9)/3));
            }
            c.a=alpha;
            colors[y*n+x]=c;
        }
        t.SetPixels(colors);t.Apply(true);
        return Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f);
    }
    void BuildHearts()
    {
        heartFull=MakeHeart(true);heartEmpty=MakeHeart(false);
        hearts=new UnityEngine.UI.Image[startingLives];
        for(int i=0;i<hearts.Length;i++)
        {
            var go=new GameObject("Heart "+(i+1),typeof(RectTransform),typeof(UnityEngine.UI.Image));
            var r=(RectTransform)go.transform;
            r.SetParent(badge.transform.parent,false);
            r.anchorMin=r.anchorMax=new Vector2(.04f,.5f);
            r.pivot=new Vector2(0,.5f);
            r.anchoredPosition=new Vector2(48*i-6,0);
            r.sizeDelta=new Vector2(46,46);
            hearts[i]=go.GetComponent<UnityEngine.UI.Image>();hearts[i].raycastTarget=false;
        }
        badge.rectTransform.offsetMin=new Vector2(48*hearts.Length+18,3);
        RefreshHearts();
    }
    void RefreshHearts()
    {
        if(hearts==null)return;
        for(int i=0;i<hearts.Length;i++)
        {
            hearts[i].sprite=i<lives?heartFull:heartEmpty;
            hearts[i].color=Color.white;
        }
    }

    void OnDestroy()
    {
        if(heartFull){Destroy(heartFull.texture);Destroy(heartFull);}
        if(heartEmpty){Destroy(heartEmpty.texture);Destroy(heartEmpty);}
    }
    private void LockPlayer()
    {
        locked=true;
        movementWasEnabled = movementController.enabled;
        interactionWasEnabled = interactionController.enabled;

        movementController.enabled = false;
        interactionController.enabled = false;

        if (noiseEmitter != null)
        {
            noiseWasEnabled = noiseEmitter.enabled;
            noiseEmitter.enabled = false;
        }

        if (cameraController != null)
        {
            cameraWasEnabled = cameraController.enabled;
            cameraController.enabled = false;
        }

        Debug.Log("CONTAINMENT: Player controls locked.");
    }

    private void UnlockPlayer()
    {
        if(!locked) return;
        locked=false;
        movementController.enabled = movementWasEnabled;
        interactionController.enabled = interactionWasEnabled;

        if (noiseEmitter != null)
            noiseEmitter.enabled = noiseWasEnabled;

        if (cameraController != null)
            cameraController.enabled = cameraWasEnabled;
    }

    private void RespawnPlayer()
    {
        characterController.enabled = false;

        player.SetPositionAndRotation(
            respawnPoint.position,
            respawnPoint.rotation
        );

        Physics.SyncTransforms();

        characterController.enabled = true;

        Debug.Log("CONTAINMENT: Checkpoint restored.");
    }

    private IEnumerator FadeCanvas(
        float targetAlpha,
        float duration)
    {
        float startAlpha = containmentCanvas.alpha;
        float elapsed = 0f;

        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            containmentCanvas.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            yield return null;
        }

        containmentCanvas.alpha = targetAlpha;
    }
}

