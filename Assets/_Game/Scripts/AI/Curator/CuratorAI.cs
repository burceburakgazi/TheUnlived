using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NPCPerception))]
[RequireComponent(typeof(NPCHearing))]
// The Curator's finite state machine. Each state lives in States/, movement in CuratorMotor.
public class CuratorAI : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private NPCConfig config;

    [Header("Patrol Route")]
    [SerializeField] private Transform[] patrolWaypoints;

    [Header("Gallery patrol 116.1")]
    [SerializeField] private bool useGalleryPatrol = true;
    [SerializeField, Min(0f)] private float galleryLongPause = 8f;
    [SerializeField, Min(0f)] private float galleryShortPause = 1.5f;
    [SerializeField, Min(90f)] private float galleryTurnSpeed = 270f;

    private bool galleryRouteBuilt;
    private Transform galleryRouteRoot;
    private float[] galleryWaits;

    [Header("Perception References")]
    [SerializeField] private NPCPerception perception;
    [SerializeField] private NPCHearing hearing;

    [Header("Chase escape")]
    [SerializeField, Min(5f)] private float escapeDistance = 10f;
    [SerializeField, Min(0f)] private float returnSeconds = 4f;
    private float returnRemaining;

    [Header("Runtime State")]
    [SerializeField] private CuratorState currentState =
        CuratorState.Patrol;

    [Header("Runtime Debug")]
    [SerializeField] private int currentWaypointIndex;
    [SerializeField] private bool isWaiting;
    [SerializeField] private float waitTimer;
    [SerializeField] private float stateTimer;
    [SerializeField] private float lostTargetTimer;
    [SerializeField] private float distanceToTarget;
    [SerializeField] private Vector3 investigationPosition;
    [SerializeField] private Vector3 lastKnownTargetPosition;
    [SerializeField] private bool playerContained;

    private NavMeshAgent agent;
    private CuratorMotor motor;
    private CuratorBehaviour[] states;

    public CuratorState CurrentState => currentState;

    public float MovementSpeed =>
        agent != null ? agent.velocity.magnitude : 0f;

    public bool IsChasing =>
        currentState == CuratorState.Chase;

    public bool ProtectedTarget { get; set; }
    public float PursuitSpeed { get; set; }
    public bool IsContained => playerContained;

    public event Action<CuratorState> OnStateChanged;
    public event Action OnPlayerContained;

    // What the states are allowed to see and change.
    internal NavMeshAgent Agent => agent;
    internal NPCConfig Config => config;
    internal NPCHearing Hearing => hearing;
    internal NPCPerception Perception => perception;
    internal CuratorMotor Motor => motor;
    internal float DistanceToTarget => distanceToTarget;
    internal float EscapeDistance => escapeDistance;
    internal float TurnSpeed => galleryTurnSpeed;
    internal bool IsWaiting { get => isWaiting; set => isWaiting = value; }
    internal float WaitTimer { get => waitTimer; set => waitTimer = value; }
    internal float LostTargetTimer { get => lostTargetTimer; set => lostTargetTimer = value; }
    internal Vector3 InvestigationPosition { get => investigationPosition; set => investigationPosition = value; }
    internal Vector3 LastKnownTargetPosition { get => lastKnownTargetPosition; set => lastKnownTargetPosition = value; }
    internal Transform ViewMarker => galleryRouteBuilt ? patrolWaypoints[currentWaypointIndex] : null;
    internal float CurrentWait => galleryRouteBuilt ? galleryWaits[currentWaypointIndex] : config.waypointWaitTime;
    internal bool IsAtViewMarker => ViewMarker &&
        Vector3.Distance(transform.position, ViewMarker.position) <= agent.stoppingDistance + .18f &&
        agent.velocity.sqrMagnitude < .04f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (perception == null)
            perception = GetComponent<NPCPerception>();

        if (hearing == null)
            hearing = GetComponent<NPCHearing>();

        motor = new CuratorMotor(agent, config);
        // Same order as the CuratorState enum.
        states = new CuratorBehaviour[]
        {
            new CuratorPatrol(this), new CuratorInvestigate(this), new CuratorChase(this),
            new CuratorContain(this), new CuratorReturn(this)
        };
    }

    private void Start()
    {
        BuildGalleryRoute();
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        ApplyConfiguration();

        currentWaypointIndex = NearestStop();
        playerContained = false;

        ChangeState(CuratorState.Patrol, true);
    }

    private void Update()
    {
        if (!agent.isOnNavMesh || playerContained)
            return;

        stateTimer += Time.deltaTime;

        UpdateTargetDistance();

        returnRemaining = Mathf.Max(0f, returnRemaining - Time.deltaTime);
        // A player who walks back up to the Curator can still be spotted.
        if (distanceToTarget <= 5f && perception.CanSeeTarget)
            returnRemaining = 0f;

        if (returnRemaining > 0f && hearing.HasRecentNoise)
            hearing.ClearRecentNoise();

        if (returnRemaining <= 0f && perception.CanSeeTarget &&
            currentState != CuratorState.Chase)
        {
            lastKnownTargetPosition =
                perception.LastKnownPosition;

            ChangeState(CuratorState.Chase);
        }

        states[(int)currentState].Tick();
    }

    private bool ValidateSetup()
    {
        if (config == null ||
            perception == null ||
            hearing == null)
        {
            Debug.LogError(
                "CURATOR AI: Missing references.",
                this
            );

            return false;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "CURATOR AI: Agent is not on NavMesh.",
                this
            );

            return false;
        }

        if (patrolWaypoints == null ||
            patrolWaypoints.Length == 0)
        {
            Debug.LogError(
                "CURATOR AI: Missing patrol waypoints.",
                this
            );

            return false;
        }

        return true;
    }

    private void ApplyConfiguration()
    {
        agent.speed = config.patrolSpeed;
        agent.angularSpeed = config.angularSpeed;
        agent.acceleration = config.acceleration;
        agent.stoppingDistance = config.stoppingDistance;
        agent.autoBraking = true;
    }

    internal void ChangeState(CuratorState newState, bool force = false)
    {
        if (!force && currentState == newState)
            return;

        currentState = newState;

        stateTimer = 0f;
        waitTimer = 0f;
        isWaiting = false;
        motor.ResetStuck();
        motor.Stop();

        Debug.Log("CURATOR FSM: " + newState, this);

        if (states[(int)newState].Enter())
            OnStateChanged?.Invoke(currentState);
    }

    internal void Capture()
    {
        playerContained = true;
        OnPlayerContained?.Invoke();
    }

    // The player escaped: go back and ignore them for a few seconds.
    internal void GiveUp()
    {
        returnRemaining = returnSeconds;
        lostTargetTimer = 0f;
        hearing.ClearRecentNoise();
        ChangeState(CuratorState.Return);
    }

    // Back on the route; finish looking at the exhibit that was interrupted.
    internal void ResumeAtStop()
    {
        int reached = currentWaypointIndex;
        ChangeState(CuratorState.Patrol);
        if (galleryRouteBuilt && enabled && reached == currentWaypointIndex)
        {
            motor.Stop();
            isWaiting = true;
            waitTimer = galleryWaits[currentWaypointIndex];
        }
    }

    internal bool TryInvestigateNoise()
    {
        if (!hearing.HasRecentNoise)
            return false;

        investigationPosition =
            hearing.LastHeardPosition;

        hearing.ClearRecentNoise();

        ChangeState(CuratorState.Investigate);

        return true;
    }

    private void UpdateTargetDistance()
    {
        if (perception.TargetRoot == null)
        {
            distanceToTarget = Mathf.Infinity;
            return;
        }

        distanceToTarget = Vector3.Distance(
            transform.position,
            perception.TargetRoot.position
        );
    }

    internal void MoveToWaypoint()
    {
        motor.ResetStuck();

        for (int attempt = 0;
             attempt < patrolWaypoints.Length;
             attempt++)
        {
            Transform waypoint =
                patrolWaypoints[currentWaypointIndex];

            if (waypoint != null &&
                motor.TryMoveTo(waypoint.position))
            {
                return;
            }

            AdvanceWaypoint();
        }

        motor.Stop();

        Debug.LogError(
            "CURATOR AI: No reachable patrol waypoints.",
            this
        );

        enabled = false;
    }

    internal void AdvanceWaypoint()
    {
        currentWaypointIndex =
            (currentWaypointIndex + 1) %
            patrolWaypoints.Length;
    }

    private void BuildGalleryRoute()
    {
        if (!useGalleryPatrol || galleryRouteBuilt || !agent || !agent.isOnNavMesh)
            return;
        if (!CuratorGalleryRoute.TryBuild(agent, galleryLongPause, galleryShortPause,
                out var root, out var markers, out var waits))
            return;
        galleryRouteRoot = root.transform;
        patrolWaypoints = markers;
        galleryWaits = waits;
        galleryRouteBuilt = true;
    }

    private int NearestStop() =>
        galleryRouteBuilt ? CuratorGalleryRoute.Nearest(agent, patrolWaypoints) : 0;

    private void OnDestroy()
    {
        if (galleryRouteRoot) Destroy(galleryRouteRoot.gameObject);
    }

    public void ResetCurator()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        playerContained = false;
        returnRemaining = 0f;

        lostTargetTimer = 0f;
        BuildGalleryRoute();
        currentWaypointIndex = NearestStop();

        hearing.ClearRecentNoise();

        ChangeState(CuratorState.Patrol, true);
    }

    private void OnDrawGizmosSelected() =>
        CuratorGizmos.Draw(this, config, patrolWaypoints, galleryRouteBuilt);
}
