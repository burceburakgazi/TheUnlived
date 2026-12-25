using UnityEngine;

// Walks the route and stops to look at the exhibits.
public sealed class CuratorPatrol : CuratorBehaviour
{
    public CuratorPatrol(CuratorAI owner) : base(owner) { }

    public override bool Enter()
    {
        curator.Agent.speed = curator.Config.patrolSpeed;
        curator.MoveToWaypoint();
        return true;
    }

    public override void Tick()
    {
        if (curator.TryInvestigateNoise()) return;

        var agent = curator.Agent;
        if (curator.IsWaiting)
        {
            var marker = curator.ViewMarker;
            if (marker)
            {
                var desired = Quaternion.LookRotation(marker.forward, Vector3.up);
                curator.transform.rotation = Quaternion.RotateTowards(
                    curator.transform.rotation, desired, curator.TurnSpeed * Time.deltaTime);
                // Count the viewing time after turning, not during the turn.
                if (Quaternion.Angle(curator.transform.rotation, desired) > 5f) return;
            }
            curator.WaitTimer -= Time.deltaTime;
            if (curator.WaitTimer <= 0f)
            {
                curator.IsWaiting = false;
                curator.AdvanceWaypoint();
                curator.MoveToWaypoint();
            }
            return;
        }

        if (agent.pathPending) return;

        if (curator.Motor.HasReachedDestination() || curator.IsAtViewMarker)
        {
            curator.Motor.Stop();
            curator.IsWaiting = true;
            curator.WaitTimer = curator.CurrentWait;
            return;
        }

        if (curator.Motor.NavigationFailed())
        {
            curator.AdvanceWaypoint();
            curator.MoveToWaypoint();
        }
    }
}
