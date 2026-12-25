using UnityEngine;

// Pursues the player until they are caught, far enough away or out of sight for too long.
public sealed class CuratorChase : CuratorBehaviour
{
    float closestDistance;
    float repathTimer;

    public CuratorChase(CuratorAI owner) : base(owner) { }

    public override bool Enter()
    {
        closestDistance = curator.DistanceToTarget;
        repathTimer = 0f;
        curator.Agent.speed = curator.PursuitSpeed > 0 ? curator.PursuitSpeed : curator.Config.chaseSpeed;
        curator.LostTargetTimer = 0f;
        curator.Hearing.ClearRecentNoise();
        curator.Motor.TryMoveTo(curator.LastKnownTargetPosition);
        return true;
    }

    public override void Tick()
    {
        var perception = curator.Perception;
        float distance = curator.DistanceToTarget;

        // Keep long-range sightings meaningful. A distant player has to
        // open the gap, not just stand still at the edge of the sight cone.
        closestDistance = Mathf.Min(closestDistance, distance);
        float limit = Mathf.Max(curator.EscapeDistance, closestDistance + 1f);
        if (distance >= limit || (distance >= curator.EscapeDistance && !perception.CanSeeTarget))
        {
            curator.GiveUp();
            return;
        }

        if (perception.CanSeeTarget)
        {
            curator.LostTargetTimer = 0f;
            curator.LastKnownTargetPosition = perception.LastKnownPosition;

            if (curator.ProtectedTarget && distance < 3.2f)
            {
                if (!curator.Agent.isStopped) curator.Motor.Stop();
                repathTimer = 0f;
                return;
            }
            if (!curator.ProtectedTarget && distance <= curator.Config.interactionDistance)
            {
                curator.ChangeState(CuratorState.Contain);
                return;
            }
        }
        else
        {
            curator.LostTargetTimer += Time.deltaTime;
            if (curator.LostTargetTimer >= curator.Config.lostTargetDuration)
            {
                curator.InvestigationPosition = curator.LastKnownTargetPosition;
                curator.Hearing.ClearRecentNoise();
                curator.ChangeState(CuratorState.Investigate);
                return;
            }
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = curator.Config.repathInterval;
            if (!curator.Motor.TryMoveTo(curator.LastKnownTargetPosition)) curator.Motor.Stop();
        }
    }
}
