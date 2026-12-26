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
    // Raised whenever the number of remaining lives changes, so the HUD does not have to poll.
    public event System.Action<int> LivesChanged;
    private float grace, retry, firstDelay=-1;
    private bool arrived, finished, parked, intro, locked;
    private Vector3 engineCenter;
    private LuciaJournal journal;
    private CausalityEngine engine;
    private NavMeshAgent nav;
    private Vector3 home;
    private CuratorStatusHud hud;
    private CuratorStatus status;
    private int statusSeconds;
    public event System.Action<CuratorStatus,int> StatusChanged;
    // Raised with the line to show during the Curator's entrance, or null to hide it.
    public event System.Action<string> CaptionChanged;

    void SetStatus(CuratorStatus next,int seconds=0)
    {
        if(next==status && seconds==statusSeconds) return;
        status=next; statusSeconds=seconds;
        StatusChanged?.Invoke(next,seconds);
    }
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
        hud=gameObject.AddComponent<CuratorStatusHud>();
        hud.Build(this,journal,startingLives);
        LivesChanged?.Invoke(lives);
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
        if(!Ready || !hud || finished) return;
        if(engine.IsSolved || !enablePursuit)
        {
            finished=engine.IsSolved;
            if(!finished && !arrived && !curator.gameObject.activeSelf) return;
            arrived=false;
            EndShot();
            Hide(); SetStatus(CuratorStatus.Hidden); CaptionChanged?.Invoke(null);
            Debug.Log("LUCIA: Curator dismissed.",this);
            return;
        }
        if(intro || isProcessing) { SetStatus(CuratorStatus.Hidden); return; }
        bool free=Time.timeScale>0 && !MuseumFlow116.Protected && !journal.IsOpen && journal.interaction.isActiveAndEnabled &&
            !journal.desk.manager.IsTransitioning && Cursor.lockState==CursorLockMode.Locked &&
            (!journal.inspection || (!journal.inspection.IsOpen && !journal.inspection.IsAnimating));
        if(!free)
        {
            SetStatus(CuratorStatus.Hidden);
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
        if(grace>0) SetStatus(CuratorStatus.Protected,Mathf.CeilToInt(grace));
        else SetStatus(safe ? CuratorStatus.Safe : curator.IsChasing ? CuratorStatus.Chase : CuratorStatus.Patrol);
        if(!curator.gameObject.activeInHierarchy)
        {
            retry-=Time.deltaTime;
            if(retry>0) return;
            if(!Spawn()) { retry=2; SetStatus(CuratorStatus.Protected); return; }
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

    CuratorEntranceShot entrance;

    IEnumerator Entrance()
    {
        intro=true;
        LockPlayer();
        savedScale=Time.timeScale;
        Time.timeScale=0;
        journal.hud.SetActive(false);
        entrance=new CuratorEntranceShot(curator.transform,player);
        CaptionChanged?.Invoke("THE CURATOR\nBreak his line of sight.   [Space] Skip");
        for(float t=0;t<CuratorEntranceShot.Seconds;t+=Time.unscaledDeltaTime)
        {
            if(!intro) yield break;
            entrance.Step(t);
            if(t>.45f && Keyboard.current!=null && Keyboard.current.spaceKey.wasPressedThisFrame) break;
            yield return null;
        }
        EndShot();
        grace=3f;
    }
    void EndShot()
    {
        if(!intro) return;
        entrance?.End();
        entrance=null;
        CaptionChanged?.Invoke(null);
        Time.timeScale=savedScale;
        intro=false;
        UnlockPlayer();
    }
    [Header("Capture framing 114")]
    [SerializeField,Range(1.85f,3.2f)] float shotDistance=2.35f;
    [SerializeField,Range(1.15f,1.7f)] float holdBeforeFade=1.28f;
    CuratorCaptureFX activeFx;
    ScreenDip dip;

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
    IEnumerator Escape()
    {
        isProcessing=true;
        LockPlayer();
        FrameCapture();
        yield return new WaitForSecondsRealtime(holdBeforeFade);
        if(dip==null) dip=new ScreenDip(transform);
        yield return dip.Fade(0,1,.19f);
        RestoreFrame();
        Hide();
        yield return dip.Fade(1,0,.19f);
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
        dip?.Clear();
        EndShot();
        if(locked && movementController && interactionController) UnlockPlayer();
        isProcessing=false;
        SetStatus(CuratorStatus.Hidden); CaptionChanged?.Invoke(null);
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

        if(Ready && hud)
        {
            if(finished || engine.IsSolved) { Hide(); return; }
            if(!arrived || intro || grace>0 || Safe() || MuseumFlow116.Protected || Time.timeScale<=0 || journal.IsOpen || !journal.interaction.isActiveAndEnabled || journal.desk.manager.IsTransitioning || (journal.inspection && (journal.inspection.IsOpen || journal.inspection.IsAnimating))) { Park(); return; }
            lives--;
            LivesChanged?.Invoke(lives);
            SetStatus(CuratorStatus.Hidden);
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

        if (!MuseumFlow116.Lose()) MuseumFlow116.Restart();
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

