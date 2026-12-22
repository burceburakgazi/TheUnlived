using UnityEngine;

public sealed class LuciaExhibitClue : Interactable
{
    public LuciaEvidencePanel panel;
    public bool writer;
    public bool ticket;
    public string caption;
    [TextArea] public string detail;

    public override void Interact()
    {
        if (panel) panel.Show(this);
    }
}
