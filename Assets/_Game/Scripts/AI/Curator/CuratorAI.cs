
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CuratorAI : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private NPCConfig config;

    [Header("Patrol Route")]
    [SerializeField] private Transform[] patrolWaypoints;

    [Header("Runtime State")]
    [SerializeField] private CuratorState currentState =
        CuratorState.Patrol;

    [Header("Runtime Debug")]
    [SerializeField] private int currentWaypointIndex;
    [SerializeField] private bool isWaiting;
    [SerializeField] private float waitTimer;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        ApplyConfiguration();

        currentState = CuratorState.Patrol;
        currentWaypointIndex = 0;
        isWaiting = false;

        MoveToWaypoint();

        Debug.Log("CURATOR AI: Patrol initialized.");
    }

    private void Update()
    {
        if (!agent.isOnNavMesh)
        {
            return;
        }

        switch (currentState)
        {
            case CuratorState.Patrol:
                UpdatePatrol();
                break;

            case CuratorState.Investigate:
                break;

            case CuratorState.Chase:
                break;

            case CuratorState.Contain:
                break;

            case CuratorState.Return:
                break;
        }
    }

    private bool ValidateSetup()
    {
        if (config == null)
        {
            Debug.LogError(
                "CURATOR AI: Missing configuration."
            );

            return false;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "CURATOR AI: Agent is not on NavMesh."
            );

            return false;
        }

        if (patrolWaypoints == null ||
            patrolWaypoints.Length == 0)
        {
            Debug.LogError(
                "CURATOR AI: Missing patrol waypoints."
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

    private void UpdatePatrol()
    {
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                isWaiting = false;

                currentWaypointIndex =
                    (currentWaypointIndex + 1) %
                    patrolWaypoints.Length;

                MoveToWaypoint();
            }

            return;
        }

        if (agent.pathPending)
        {
            return;
        }

        if (agent.pathStatus !=
            NavMeshPathStatus.PathComplete)
        {
            currentWaypointIndex =
                (currentWaypointIndex + 1) %
                patrolWaypoints.Length;

            MoveToWaypoint();

            return;
        }

        if (HasReachedDestination())
        {
            BeginWaypointWait();
        }
    }

    private void MoveToWaypoint()
    {
        for (int attempt = 0;
             attempt < patrolWaypoints.Length;
             attempt++)
        {
            Transform waypoint =
                patrolWaypoints[currentWaypointIndex];

            if (waypoint != null)
            {
                NavMeshHit hit;

                bool validPosition =
                    NavMesh.SamplePosition(
                        waypoint.position,
                        out hit,
                        0.75f,
                        agent.areaMask
                    );

                if (validPosition)
                {
                    NavMeshPath path = new NavMeshPath();

                    bool pathFound =
                        agent.CalculatePath(
                            hit.position,
                            path
                        );

                    if (pathFound &&
                        path.status ==
                        NavMeshPathStatus.PathComplete)
                    {
                        agent.isStopped = false;

                        if (agent.SetPath(path))
                        {
                            Debug.Log(
                                "CURATOR AI: Moving to " +
                                waypoint.name
                            );

                            return;
                        }
                    }
                }
            }

            Debug.LogWarning(
                "CURATOR AI: Skipping invalid waypoint " +
                currentWaypointIndex
            );

            currentWaypointIndex =
                (currentWaypointIndex + 1) %
                patrolWaypoints.Length;
        }

        agent.isStopped = true;
        agent.ResetPath();

        Debug.LogError(
            "CURATOR AI: No reachable patrol waypoints."
        );

        enabled = false;
    }

    private bool HasReachedDestination()
    {
        if (agent.pathPending)
        {
            return false;
        }

        if (float.IsInfinity(agent.remainingDistance))
        {
            return false;
        }

        if (agent.remainingDistance >
            agent.stoppingDistance + 0.05f)
        {
            return false;
        }

        return agent.velocity.sqrMagnitude <= 0.01f;
    }

    private void BeginWaypointWait()
    {
        agent.isStopped = true;

        isWaiting = true;
        waitTimer = config.waypointWaitTime;

        Debug.Log(
            "CURATOR AI: Reached " +
            patrolWaypoints[currentWaypointIndex].name +
            ". Waiting."
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null ||
            !config.showDebugGizmos)
        {
            return;
        }

        if (patrolWaypoints == null ||
            patrolWaypoints.Length == 0)
        {
            return;
        }

        for (int i = 0;
             i < patrolWaypoints.Length;
             i++)
        {
            Transform waypoint = patrolWaypoints[i];

            if (waypoint == null)
            {
                continue;
            }

            Gizmos.color =
                i == currentWaypointIndex
                ? Color.green
                : new Color(0.85f, 0.65f, 0.25f);

            Gizmos.DrawSphere(
                waypoint.position,
                0.18f
            );

            Gizmos.DrawWireSphere(
                waypoint.position,
                0.4f
            );

            int nextIndex =
                (i + 1) % patrolWaypoints.Length;

            Transform nextWaypoint =
                patrolWaypoints[nextIndex];

            if (nextWaypoint != null)
            {
                Gizmos.DrawLine(
                    waypoint.position,
                    nextWaypoint.position
                );
            }
        }
    }
}
