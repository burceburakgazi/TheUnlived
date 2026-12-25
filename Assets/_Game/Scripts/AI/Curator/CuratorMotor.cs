using UnityEngine;
using UnityEngine.AI;

// Everything the Curator's states need from the NavMesh agent.
public sealed class CuratorMotor
{
    readonly NavMeshAgent agent;
    readonly NPCConfig config;
    float stuckTimer;

    public CuratorMotor(NavMeshAgent agent, NPCConfig config)
    {
        this.agent = agent;
        this.config = config;
    }

    public void ResetStuck() => stuckTimer = 0f;

    public bool TryMoveTo(Vector3 position)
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

    public bool HasReachedDestination()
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

    public bool NavigationFailed()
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

    public void Stop()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        agent.isStopped = true;
        agent.ResetPath();
    }
}
