using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NPCPerception))]
[RequireComponent(typeof(NPCHearing))]
public class CuratorAI : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private NPCConfig config;

    [Header("Patrol Route")]
    [SerializeField] private Transform[] patrolWaypoints;

    [Header("Perception References")]
    [SerializeField] private NPCPerception perception;
    [SerializeField] private NPCHearing hearing;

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

    private float repathTimer;
    private float stuckTimer;

    public CuratorState CurrentState => currentState;

    public float MovementSpeed =>
        agent != null ? agent.velocity.magnitude : 0f;

    public bool IsChasing =>
        currentState == CuratorState.Chase;

    public bool IsContained => playerContained;

    public event Action<CuratorState> OnStateChanged;
    public event Action OnPlayerContained;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (perception == null)
            perception = GetComponent<NPCPerception>();

        if (hearing == null)
            hearing = GetComponent<NPCHearing>();
    }

    private void Start()
    {
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        ApplyConfiguration();

        currentWaypointIndex = 0;
        playerContained = false;

        ChangeState(CuratorState.Patrol, true);
    }

    private void Update()
    {
        if (!agent.isOnNavMesh || playerContained)
            return;

        stateTimer += Time.deltaTime;

        UpdateTargetDistance();

        if (perception.CanSeeTarget &&
            currentState != CuratorState.Chase)
        {
            lastKnownTargetPosition =
                perception.LastKnownPosition;

            ChangeState(CuratorState.Chase);
        }

        switch (currentState)
        {
            case CuratorState.Patrol:
                UpdatePatrol();
                break;

            case CuratorState.Investigate:
                UpdateInvestigate();
                break;

            case CuratorState.Chase:
                UpdateChase();
                break;

            case CuratorState.Contain:
                UpdateContain();
                break;

            case CuratorState.Return:
                UpdateReturn();
                break;
        }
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

    private void ChangeState(
        CuratorState newState,
        bool force = false)
    {
        if (!force && currentState == newState)
            return;

        currentState = newState;

        stateTimer = 0f;
        waitTimer = 0f;
        repathTimer = 0f;
        stuckTimer = 0f;
        isWaiting = false;

        StopMovement();

        Debug.Log(
            "CURATOR FSM: " + newState,
            this
        );

        switch (newState)
        {
            case CuratorState.Patrol:

                agent.speed = config.patrolSpeed;
                MoveToWaypoint();

                break;

            case CuratorState.Investigate:

                agent.speed = config.investigateSpeed;

                if (!TryMoveTo(investigationPosition))
                {
                    ChangeState(CuratorState.Return);
                    return;
                }

                break;

            case CuratorState.Chase:

                agent.speed = config.chaseSpeed;
                lostTargetTimer = 0f;

                hearing.ClearRecentNoise();

                TryMoveTo(lastKnownTargetPosition);

                break;

            case CuratorState.Contain:

                playerContained = true;

                Debug.LogWarning(
                    "CURATOR: PLAYER CONTAINED!",
                    this
                );

                OnPlayerContained?.Invoke();

                break;

            case CuratorState.Return:

                agent.speed = config.patrolSpeed;
                MoveToWaypoint();

                break;
        }

        OnStateChanged?.Invoke(currentState);
    }

    private void UpdatePatrol()
    {
        if (TryInvestigateNoise())
            return;

        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                isWaiting = false;
                AdvanceWaypoint();
                MoveToWaypoint();
            }

            return;
        }

        if (agent.pathPending)
            return;

        if (HasReachedDestination())
        {
            StopMovement();

            isWaiting = true;
            waitTimer = config.waypointWaitTime;

            return;
        }

        if (NavigationFailed())
        {
            AdvanceWaypoint();
            MoveToWaypoint();
        }
    }

    private void UpdateInvestigate()
    {
        if (!isWaiting)
        {
            if (HasReachedDestination())
            {
                StopMovement();

                isWaiting = true;
                waitTimer = config.investigationDuration;
            }
            else if (NavigationFailed())
            {
                ChangeState(CuratorState.Return);
            }

            return;
        }

        if (TryInvestigateNoiseWhileSearching())
            return;

        waitTimer -= Time.deltaTime;

        transform.Rotate(
            Vector3.up,
            70f * Time.deltaTime
        );

        if (waitTimer <= 0f)
        {
            ChangeState(CuratorState.Return);
        }
    }

    private void UpdateChase()
    {
        bool canSeePlayer = perception.CanSeeTarget;

        if (canSeePlayer)
        {
            lostTargetTimer = 0f;

            lastKnownTargetPosition =
                perception.LastKnownPosition;

            if (distanceToTarget <=
                config.interactionDistance)
            {
                ChangeState(CuratorState.Contain);
                return;
            }
        }
        else
        {
            lostTargetTimer += Time.deltaTime;

            if (lostTargetTimer >=
                config.lostTargetDuration)
            {
                investigationPosition =
                    lastKnownTargetPosition;

                hearing.ClearRecentNoise();

                ChangeState(CuratorState.Investigate);
                return;
            }
        }

        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f)
        {
            repathTimer = config.repathInterval;

            if (!TryMoveTo(lastKnownTargetPosition))
            {
                StopMovement();
            }
        }
    }

    private void UpdateContain()
    {
        StopMovement();
    }

    private void UpdateReturn()
    {
        if (TryInvestigateNoise())
            return;

        if (HasReachedDestination())
        {
            ChangeState(CuratorState.Patrol);
            return;
        }

        if (NavigationFailed())
        {
            AdvanceWaypoint();
            MoveToWaypoint();
        }
    }

    private bool TryInvestigateNoise()
    {
        if (!hearing.HasRecentNoise)
            return false;

        investigationPosition =
            hearing.LastHeardPosition;

        hearing.ClearRecentNoise();

        ChangeState(CuratorState.Investigate);

        return true;
    }

    private bool TryInvestigateNoiseWhileSearching()
    {
        if (!hearing.HasRecentNoise)
            return false;

        Vector3 noisePosition =
            hearing.LastHeardPosition;

        hearing.ClearRecentNoise();

        if (Vector3.Distance(
            noisePosition,
            investigationPosition) < 1f)
        {
            return false;
        }

        investigationPosition = noisePosition;

        if (TryMoveTo(investigationPosition))
        {
            isWaiting = false;
            waitTimer = 0f;

            return true;
        }

        return false;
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

    private bool TryMoveTo(Vector3 position)
    {
        if (!agent.isOnNavMesh)
            return false;

        if (!NavMesh.SamplePosition(
            position,
            out NavMeshHit hit,
            1.5f,
            agent.areaMask))
        {
            return false;
        }

        NavMeshPath path = new NavMeshPath();

        if (!agent.CalculatePath(hit.position, path))
            return false;

        if (path.status != NavMeshPathStatus.PathComplete)
            return false;

        agent.isStopped = false;

        return agent.SetPath(path);
    }

    private void MoveToWaypoint()
    {
        stuckTimer = 0f;

        for (int attempt = 0;
             attempt < patrolWaypoints.Length;
             attempt++)
        {
            Transform waypoint =
                patrolWaypoints[currentWaypointIndex];

            if (waypoint != null &&
                TryMoveTo(waypoint.position))
            {
                return;
            }

            AdvanceWaypoint();
        }

        StopMovement();

        Debug.LogError(
            "CURATOR AI: No reachable patrol waypoints.",
            this
        );

        enabled = false;
    }

    private void AdvanceWaypoint()
    {
        currentWaypointIndex =
            (currentWaypointIndex + 1) %
            patrolWaypoints.Length;
    }

    private bool HasReachedDestination()
    {
        if (agent.pathPending)
            return false;

        if (float.IsInfinity(agent.remainingDistance))
            return false;

        if (agent.remainingDistance >
            agent.stoppingDistance + 0.1f)
        {
            return false;
        }

        return agent.velocity.sqrMagnitude < 0.04f;
    }

    private bool NavigationFailed()
    {
        if (agent.pathPending)
            return false;

        if (agent.pathStatus !=
            NavMeshPathStatus.PathComplete)
        {
            return true;
        }

        if (!agent.hasPath)
            return true;

        if (agent.velocity.sqrMagnitude < 0.01f)
        {
            stuckTimer += Time.deltaTime;

            return stuckTimer >= config.stuckTimeout;
        }

        stuckTimer = 0f;

        return false;
    }

    private void StopMovement()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    public void ResetCurator()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        playerContained = false;

        lostTargetTimer = 0f;
        currentWaypointIndex = 0;

        hearing.ClearRecentNoise();

        ChangeState(CuratorState.Patrol, true);
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null || !config.showDebugGizmos)
            return;

        switch (currentState)
        {
            case CuratorState.Patrol:
                Gizmos.color = Color.cyan;
                break;

            case CuratorState.Investigate:
                Gizmos.color = Color.yellow;
                break;

            case CuratorState.Chase:
                Gizmos.color = Color.red;
                break;

            case CuratorState.Contain:
                Gizmos.color = Color.magenta;
                break;

            case CuratorState.Return:
                Gizmos.color = Color.green;
                break;
        }

        Gizmos.DrawWireSphere(
            transform.position,
            config.interactionDistance
        );

        if (Application.isPlaying)
        {
            if (currentState == CuratorState.Investigate)
            {
                Gizmos.DrawWireSphere(
                    investigationPosition,
                    0.5f
                );

                Gizmos.DrawLine(
                    transform.position,
                    investigationPosition
                );
            }

            if (currentState == CuratorState.Chase)
            {
                Gizmos.DrawWireSphere(
                    lastKnownTargetPosition,
                    0.5f
                );

                Gizmos.DrawLine(
                    transform.position,
                    lastKnownTargetPosition
                );
            }
        }

        if (patrolWaypoints == null)
            return;

        Gizmos.color = new Color(
            0.85f, 0.65f, 0.25f
        );

        foreach (Transform waypoint in patrolWaypoints)
        {
            if (waypoint != null)
            {
                Gizmos.DrawWireSphere(
                    waypoint.position,
                    0.35f
                );
            }
        }
    }
}