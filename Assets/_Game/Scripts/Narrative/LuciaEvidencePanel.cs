using UnityEngine;
using TMPro;

public sealed class LuciaEvidencePanel : MonoBehaviour
{
    public LuciaDeskView desk;
    public CanvasGroup group;
    public TMP_Text heading;
    public TMP_Text body;
    public bool HasBothTickets => tickets == 3;
    public bool HasTicketIn(bool writer) => (tickets & (writer ? 1 : 2)) != 0;
    private int tickets;
    private float hideAt;
    private bool sourceA;

    public void Show(LuciaExhibitClue clue)
    {
        if (!desk || !desk.manager || !group || !body || !heading) return;
        sourceA = desk.manager.CurrentReality == RealityType.A;
        if (sourceA != clue.writer) { group.alpha = 0; return; }
        var archive = desk.GetComponent<LuciaJournal>();
        if (archive) archive.Record(clue);
        if (clue.ticket) tickets |= sourceA ? 1 : 2;
        bool compare = clue.ticket && HasBothTickets;
        heading.text = compare ? "LONDON   /   L-17   /   LUCIA" : clue.caption;
        body.text = compare ? "Used: 18 : __       |       Unused: __ : 45" : clue.detail;
        if (clue.name == "Clock")
        {
            var clock = desk.GetComponent<LuciaStationClock>();
            if (clock && clock.Active) { group.alpha=0; return; }
            if (sourceA)
                body.text="This clock is broken. Check both tickets, then use the clock in life B.";
            else if (!archive || !clock || !clock.isActiveAndEnabled || clock.source != clue)
            {
                Debug.LogWarning("LUCIA: L-17 clock - check LuciaDeskSpot > LuciaStationClock and Source (B_Bookseller/PersonalBelongings/Clock).",clue);
            }
            else if (!archive.BothTickets)
                body.text=tickets==1 ? "Read the unused ticket beside the cup on this desk."
                    : tickets==2 ? "Read the used ticket in life A, then return to this clock."
                    : "Read the train ticket on each desk, then return here.";
            else if (!clock.Solved)
                Debug.LogWarning("LUCIA: L-17 clock blocked. Check journal, controls, pause and reality transition.",clock);
        }
        hideAt = Time.time + (compare ? 6f : 4.5f);
        group.alpha = 1;
        if (clue.ticket) Debug.Log("LUCIA: Ticket " + (sourceA ? "A" : "B") + " | Both: " + HasBothTickets,this);
    }

    private void LateUpdate()
    {
        if (!group || group.alpha <= 0) return;
        if (!desk || !desk.manager || (desk.manager.CurrentReality == RealityType.A) != sourceA)
        {
            group.alpha=0;
            return;
        }
        group.alpha=Mathf.Clamp01((hideAt-Time.time)*3);
    }

    private void OnDisable() { if(group) group.alpha=0; }
}
