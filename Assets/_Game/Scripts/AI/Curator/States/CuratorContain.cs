using UnityEngine;

// The player has been caught; the containment sequence takes over from here.
public sealed class CuratorContain : CuratorBehaviour
{
    public CuratorContain(CuratorAI owner) : base(owner) { }

    public override bool Enter()
    {
        Debug.LogWarning("CURATOR: PLAYER CONTAINED!", curator);
        curator.Capture();
        return true;
    }

    public override void Tick() => curator.Motor.Stop();
}
