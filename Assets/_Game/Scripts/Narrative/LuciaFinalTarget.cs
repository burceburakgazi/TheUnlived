public sealed class LuciaFinalTarget : Interactable
{
    public LuciaFinalLetter letter;
    public int side;
    public override void Interact() { if(side==0 && letter) letter.Take(); }
}
