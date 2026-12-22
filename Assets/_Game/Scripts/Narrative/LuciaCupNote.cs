using UnityEngine;

public sealed class LuciaCupNote : Interactable
{
    public LuciaDeskView desk;
    public bool fromWriter;

    public override void Interact()
    {
        if (!desk || !desk.manager || (desk.manager.CurrentReality == RealityType.A) != fromWriter) return;
        desk.ReadCup(fromWriter);
        var archive = desk.GetComponent<LuciaJournal>();
        if (archive) archive.RecordCup(fromWriter);
    }
}
