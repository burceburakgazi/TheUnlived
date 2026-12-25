// A hidden object the player can press E on.
public sealed class MuseumEggSpot : Interactable
{
    public string prompt;
    public System.Action use;
    public override string InteractionPrompt => prompt;
    public override void Interact() => use?.Invoke();
}
