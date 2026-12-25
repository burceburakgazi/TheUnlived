using UnityEngine;

// Goes to a noise or the last sighting, then searches around it.
public sealed class CuratorInvestigate : CuratorBehaviour
{
    public CuratorInvestigate(CuratorAI owner) : base(owner) { }

    public override bool Enter()
    {
        curator.Agent.speed = curator.Config.investigateSpeed;
        if (curator.Motor.TryMoveTo(curator.InvestigationPosition)) return true;
        curator.ChangeState(CuratorState.Return);
        return false;
    }

    public override void Tick()
    {
        if (!curator.IsWaiting)
        {
            if (curator.Motor.HasReachedDestination())
            {
                curator.Motor.Stop();
                curator.IsWaiting = true;
                curator.WaitTimer = curator.Config.investigationDuration;
            }
            else if (curator.Motor.NavigationFailed())
            {
                curator.ChangeState(CuratorState.Return);
            }
            return;
        }

        if (FollowNewNoise()) return;

        curator.WaitTimer -= Time.deltaTime;
        curator.transform.Rotate(Vector3.up, 70f * Time.deltaTime);
        if (curator.WaitTimer <= 0f) curator.ChangeState(CuratorState.Return);
    }

    bool FollowNewNoise()
    {
        var hearing = curator.Hearing;
        if (!hearing.HasRecentNoise) return false;

        Vector3 noise = hearing.LastHeardPosition;
        hearing.ClearRecentNoise();
        if (Vector3.Distance(noise, curator.InvestigationPosition) < 1f) return false;

        curator.InvestigationPosition = noise;
        if (!curator.Motor.TryMoveTo(noise)) return false;

        curator.IsWaiting = false;
        curator.WaitTimer = 0f;
        return true;
    }
}
