using System.Collections;
using UnityEngine;

public sealed class LuciaLockedMemory : MonoBehaviour
{
    public LuciaDeskView desk;
    public PickupObject key;
    public Transform drawer, keySlot;
    public GameObject letter;
    public DecisionOrb opportunity;
    public LuciaExhibitClue hint, offer;
    public Collider frontHit;
    public bool IsOpen { get; private set; }
    public bool OfferRead { get; private set; }
    public bool Opening => opening;
    private bool opening;
    private LuciaJournal archive;
    public void KeyTaken()
    {
        if (archive) archive.RecordKey();
    }

    private Transform home;
    private Vector3 homePosition;
    private Quaternion homeRotation;

    private void Awake()
    {
        archive = GetComponent<LuciaJournal>();
        home = key.transform.parent;
        homePosition = key.transform.localPosition;
        homeRotation = key.transform.localRotation;
        opportunity.gameObject.SetActive(false);
        letter.SetActive(false);
    }

    private bool Ready => desk.manager && !desk.manager.IsTransitioning &&
        desk.manager.CurrentReality == RealityType.B && drawer.gameObject.activeInHierarchy;

    public bool UseKey(PickupObject held, RealityAnchor anchor, bool atLock)
    {
        if (held != key || !key.IsHeld || opening || IsOpen) return false;
        if (atLock && (!Ready || !key.IsAnchored)) return false;
        if (key.IsAnchored && (!anchor || anchor.AnchoredObject != key ||
            !anchor.ToggleAnchor(key))) return false;
        if (!atLock)
        {
            key.Drop();
            var rb = key.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            key.transform.SetParent(home, false);
            key.transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            return true;
        }
        if (!key.PlaceInSocket(keySlot))
        {
            if (anchor) anchor.ToggleAnchor(key);
            return false;
        }
        archive.RecordLock();
        opening = true;
        StartCoroutine(OpenDrawer());
        return true;
    }

    private IEnumerator OpenDrawer()
    {
        var start = drawer.localPosition;
        var end = start + Vector3.back * .39f;
        for (float t = 0; t < 1; t += Time.deltaTime / .35f)
        {
            keySlot.parent.localRotation = Quaternion.Euler(0,0,90 * Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        keySlot.parent.localRotation = Quaternion.Euler(0,0,90);
        letter.SetActive(true);
        for (float t = 0; t < 1; t += Time.deltaTime / .75f)
        {
            drawer.localPosition = Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        drawer.localPosition = end;
        opening = false;
        IsOpen = true;
        frontHit.enabled = false;
        Debug.Log("LUCIA: Drawer unlocked", this);
    }

    public void Inspect()
    {
        if (!Ready || opening || reading) return;
        if (!IsOpen)
        {
            archive.RecordLock();
            hint.Interact();
            return;
        }
        string text=offer.detail.Replace("The Unlived","Platform 17");
        if(OfferRead){MuseumFlow116.ReadOffer(text,null);return;}
        reading=MuseumFlow116.ReadOffer(text,()=>StartCoroutine(RevealOffer()));
    }
    bool reading;
    IEnumerator RevealOffer()
    {
        yield return new WaitForSeconds(1.25f);
        OfferRead=true;
        archive.RecordOffer();
        opportunity.gameObject.SetActive(true);
        reading=false;
    }
}
