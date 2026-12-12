
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CuratorMovementTest : MonoBehaviour
{
    [Header("Movement Test")]
    [SerializeField] private Transform target;

    private NavMeshAgent agent;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("CURATOR: Agent is not on the NavMesh.");
            return;
        }

        if (target == null)
        {
            Debug.LogError("CURATOR: Test target is missing.");
            return;
        }

        NavMeshPath path = new NavMeshPath();

        bool pathFound = agent.CalculatePath(
            target.position,
            path
        );

        if (!pathFound ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError("CURATOR: No complete path found.");
            return;
        }

        agent.SetDestination(target.position);

        Debug.Log("CURATOR: Movement test started.");
    }
}
