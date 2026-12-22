public sealed class LuciaLockedDrawer : Interactable
{
    public LuciaLockedMemory puzzle;
    public override void Interact()
    {
        if (puzzle) puzzle.Inspect();
    }
}
