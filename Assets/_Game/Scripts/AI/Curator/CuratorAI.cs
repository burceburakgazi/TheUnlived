using System;
using System.Collections.Generic;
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
    private float closestDistance;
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

    private float repathTimer;
    private float stuckTimer;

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
        BuildGalleryRoute();
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        ApplyConfiguration();

        currentWaypointIndex = galleryRouteBuilt ? NearestGalleryStop() : 0;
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

                closestDistance = distanceToTarget;
                agent.speed = PursuitSpeed>0 ? PursuitSpeed : config.chaseSpeed;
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
            if (galleryRouteBuilt)
            {
                var marker = patrolWaypoints[currentWaypointIndex];
                if (marker)
                {
                    var desired = Quaternion.LookRotation(marker.forward, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation, desired, galleryTurnSpeed * Time.deltaTime);
                    // Count the viewing time after turning, not during the turn.
                    if (Quaternion.Angle(transform.rotation, desired) > 5f)
                        return;
                }
            }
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

        if (HasReachedDestination() ||
            (galleryRouteBuilt && patrolWaypoints[currentWaypointIndex] &&
            Vector3.Distance(transform.position, patrolWaypoints[currentWaypointIndex].position) <=
                agent.stoppingDistance + .18f && agent.velocity.sqrMagnitude < .04f))
        {
            StopMovement();

            isWaiting = true;
            waitTimer = galleryRouteBuilt ? galleryWaits[currentWaypointIndex] : config.waypointWaitTime;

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
        // Keep long-range sightings meaningful. A distant player has to
        // open the gap, not just stand still at the edge of the sight cone.
        closestDistance = Mathf.Min(closestDistance, distanceToTarget);
        float limit = Mathf.Max(escapeDistance, closestDistance + 1f);
        if (distanceToTarget >= limit ||
            (distanceToTarget >= escapeDistance && !perception.CanSeeTarget))
        {
            returnRemaining = returnSeconds;
            lostTargetTimer = 0f;
            hearing.ClearRecentNoise();
            ChangeState(CuratorState.Return);
            return;
        }

        bool canSeePlayer = perception.CanSeeTarget;

        if (canSeePlayer)
        {
            lostTargetTimer = 0f;

            lastKnownTargetPosition =
                perception.LastKnownPosition;

            if (ProtectedTarget && distanceToTarget < 3.2f)
            {
                if(!agent.isStopped) StopMovement();
                repathTimer=0f;
                return;
            }
            if (!ProtectedTarget && distanceToTarget <= config.interactionDistance)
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
            int reached = currentWaypointIndex;
            ChangeState(CuratorState.Patrol);
            if (galleryRouteBuilt && enabled && reached == currentWaypointIndex)
            {
                StopMovement();
                isWaiting = true;
                waitTimer = galleryWaits[currentWaypointIndex];
            }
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

    // Generate markers only during Play, without modifying the saved Museum scene.
    // Choose a connected loop on the west side and retain the authored route if
    // the gallery or baked NavMesh is different on this installation.
    private void BuildGalleryRoute()
    {
        if (!useGalleryPatrol || galleryRouteBuilt || !agent || !agent.isOnNavMesh)
            return;
        var desk = GameObject.Find("LuciaDeskSpot");
        if (!desk || desk.transform.position.x < 6f ||
            desk.transform.position.z < 33f || desk.transform.position.z > 40f)
            return;

        var filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        float y = desk.transform.position.y;
        // South aisle, west gallery, north-west gallery, north aisle.
        // Both long stops look toward the western exhibits, away from Lucia.
        var goals = new[]
        {
            new Vector3(1.2f, y, 29.8f),
            new Vector3(-5.8f, y, 31.4f),
            new Vector3(-5.8f, y, 39.7f),
            new Vector3(1.2f, y, 41.0f)
        };
        var directions = new[]
        {
            Vector3.left, Vector3.left, Vector3.left, Vector3.back
        };
        var waits = new[]
        {
            galleryShortPause, galleryLongPause, galleryLongPause, galleryShortPause
        };
        var names = new[]
        {
            "01 - South aisle", "02 - West exhibits (long pause)",
            "03 - North-west exhibits (long pause)", "04 - North aisle"
        };

        var choices = new List<Vector3>[goals.Length];
        for (int i = 0; i < goals.Length; i++)
        {
            choices[i] = new List<Vector3>();
            foreach (float dz in new[] { 0f, -1.1f, 1.1f, -2.1f, 2.1f })
            foreach (float dx in new[] { 0f, -1.2f, 1.2f, -2.4f, 2.4f })
            {
                Vector3 requested = goals[i] + new Vector3(dx, 0f, dz);
                if (!NavMesh.SamplePosition(requested, out var hit, .65f, filter))
                    continue;
                Vector3 p = hit.position;
                if (Mathf.Abs(p.y - y) > .65f || p.z < 28f || p.z > 42.4f ||
                    p.x < -9.5f || p.x > 3.5f)
                    continue;
                if ((i == 1 || i == 2) && p.x > -3.5f)
                    continue;
                if (!NavMesh.FindClosestEdge(p, out var edge, filter) ||
                    edge.distance < .2f)
                    continue;
                if (choices[i].Exists(q => (p - q).sqrMagnitude < .35f * .35f))
                    continue;
                choices[i].Add(p);
            }
            choices[i].Sort((a,b) =>
                (a-goals[i]).sqrMagnitude.CompareTo((b-goals[i]).sqrMagnitude));
            if (choices[i].Count > 12)
                choices[i].RemoveRange(12, choices[i].Count - 12);
            if (choices[i].Count == 0)
            {
                Debug.LogWarning("CURATOR PATROL: No clear gallery stop " + names[i] +
                                 ". Keeping existing route.", this);
                return;
            }
        }

        var selected = new Vector3[goals.Length];
        var path = new NavMeshPath();
        var connections = new Dictionary<(Vector3, Vector3), bool>();
        bool Connected(Vector3 from, Vector3 to)
        {
            if (connections.TryGetValue((from, to), out bool valid)) return valid;
            valid = Vector3.Distance(from,to) >= 3.0f &&
                NavMesh.CalculatePath(from, to, filter, path) &&
                path.status == NavMeshPathStatus.PathComplete;
            if (valid)
            {
                float length = 0f;
                var corners = path.corners;
                for (int k = 0; k < corners.Length; k++)
                {
                    var corner = corners[k];
                    // A route must not take a detour through Lucia's desk
                    // or the neighbouring hall.
                    if (corner.x > 4.0f || corner.z < 27.5f || corner.z > 43f)
                    { valid = false; break; }
                    if (k > 0) length += Vector3.Distance(corners[k-1], corner);
                }
                valid &= length <= Vector3.Distance(from,to) * 2.0f + 1.0f;
            }
            connections[(from,to)] = valid;
            return valid;
        }
        bool Select(int i)
        {
            if (i == selected.Length)
                return Connected(selected[i-1], selected[0]);
            foreach (var candidate in choices[i])
            {
                if (i > 0 && !Connected(selected[i-1], candidate)) continue;
                if (i == 0 && (!agent.CalculatePath(candidate, path) ||
                                path.status != NavMeshPathStatus.PathComplete)) continue;
                selected[i] = candidate;
                if (Select(i+1)) return true;
            }
            return false;
        }
        if (!Select(0))
        {
            Debug.LogWarning("CURATOR PATROL: No complete west gallery loop. Keeping existing route.", this);
            return;
        }

        var root = new GameObject("CuratorPatrolRoute_116_1");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        galleryRouteRoot = root.transform;
        var markers = new Transform[selected.Length];
        for (int i = 0; i < selected.Length; i++)
        {
            var marker = new GameObject(names[i]).transform;
            marker.SetParent(galleryRouteRoot, false);
            marker.SetPositionAndRotation(selected[i],
                Quaternion.LookRotation(directions[i], Vector3.up));
            markers[i] = marker;
        }
        patrolWaypoints = markers;
        galleryWaits = waits;
        galleryRouteBuilt = true;
        Debug.Log("CURATOR PATROL 116.1: West gallery loop ready. Four stops, two long outward pauses.", this);
    }

    private int NearestGalleryStop()
    {
        int nearest = 0;
        float best = float.PositiveInfinity;
        var path = new NavMeshPath();
        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            if (!patrolWaypoints[i] ||
                !agent.CalculatePath(patrolWaypoints[i].position, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                continue;
            float distance = 0f;
            var corners = path.corners;
            for (int k = 1; k < corners.Length; k++)
                distance += Vector3.Distance(corners[k-1], corners[k]);
            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }
        return nearest;
    }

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
        currentWaypointIndex = galleryRouteBuilt ? NearestGalleryStop() : 0;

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
                if (galleryRouteBuilt)
                    Gizmos.DrawRay(waypoint.position + Vector3.up * .4f, waypoint.forward * 1.6f);
            }
        }
    }
}
