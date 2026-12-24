public sealed class LuciaManuscript : Interactable
{
    public LuciaLastWord puzzle;
    public override void Interact()
    {
        if (puzzle) puzzle.Inspect();
    }
}
