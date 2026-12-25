// One state of the Curator's finite state machine.
public abstract class CuratorBehaviour
{
    protected readonly CuratorAI curator;

    protected CuratorBehaviour(CuratorAI owner) => curator = owner;

    // Returns false when the state could not start and has already handed over to another one.
    public virtual bool Enter() => true;

    public abstract void Tick();
}
