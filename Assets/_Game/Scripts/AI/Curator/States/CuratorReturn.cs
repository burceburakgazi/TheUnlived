// Goes back to the route after a chase or a search.
public sealed class CuratorReturn : CuratorBehaviour
{
    public CuratorReturn(CuratorAI owner) : base(owner) { }

    public override bool Enter()
    {
        curator.Agent.speed = curator.Config.patrolSpeed;
        curator.MoveToWaypoint();
        return true;
    }

    public override void Tick()
    {
        if (curator.TryInvestigateNoise()) return;

        if (curator.Motor.HasReachedDestination())
        {
            curator.ResumeAtStop();
            return;
        }

        if (curator.Motor.NavigationFailed())
        {
            curator.AdvanceWaypoint();
            curator.MoveToWaypoint();
        }
    }
}
