using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Labels share the journal canvas, but live independently of the pickup glow.
[DefaultExecutionOrder(900)]
public sealed class LuciaOrbLabels : MonoBehaviour
{
    LuciaJournal journal;
    RectTransform canvas;
    readonly DecisionOrb[] orbs = new DecisionOrb[5];
    readonly PickupObject[] items = new PickupObject[5];
    readonly RectTransform[] labels = new RectTransform[5];
    readonly Rect[] used = new Rect[5];
    const float Width=310, Height=46;

    void Start()
    {
        journal=GetComponent<LuciaJournal>();
        if (!journal || !journal.hud || !journal.world) { enabled=false; return; }
        canvas=journal.hud.transform.parent as RectTransform;
        if (!canvas) { enabled=false; return; }
        var first=GetComponent<LuciaLockedMemory>();
        var second=GetComponent<LuciaStationClock>();
        var third=GetComponent<LuciaLastWord>();
        if(first) Add(0,first.opportunity,"I  -  OPPORTUNITY",new Color32(210,164,255,255));
        if(second) Add(1,second.amber,"II  -  DECISION",new Color32(255,202,99,255));
        if(third) Add(2,third.sapphire,"III  -  CONSEQUENCE",new Color32(124,212,255,255));
        int index=3;
        foreach(var orb in Object.FindObjectsByType<DecisionOrb>(FindObjectsInactive.Include))
        {
            if(index>=5)break;
            if(orb.Type==OrbType.Causality)continue;
            string id=orb.OrbId;
            Add(index++,orb,"REALITY  /  "+id.ToUpperInvariant(),new Color32(125,220,205,255));
        }
    }

    RectTransform Panel(Transform parent,string title,float w,float h,Color color)
    {
        var go=new GameObject(title,typeof(RectTransform),typeof(Image));
        var r=(RectTransform)go.transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.sizeDelta=new Vector2(w,h);
        var image=go.GetComponent<Image>();
        image.color=color;
        image.raycastTarget=false;
        return r;
    }

    void Add(int i,DecisionOrb orb,string title,Color accent)
    {
        if(!orb) return;
        orbs[i]=orb;
        items[i]=orb.GetComponent<PickupObject>();
        var r=Panel(canvas,title,Width,Height,new Color32(8,16,24,239));
        labels[i]=r;
        r.SetAsFirstSibling();
        Panel(r,"Accent",Width-12,2,accent).anchoredPosition=new Vector2(0,-21);
        var go=new GameObject("Inscription",typeof(RectTransform),typeof(TextMeshProUGUI));
        var t=go.GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(r,false);
        t.rectTransform.sizeDelta=new Vector2(Width-14,Height-2);
        t.font=journal.world.font;
        t.color=new Color32(255,230,172,255);
        t.alignment=TextAlignmentOptions.Center;
        t.fontSize=24;
        t.enableAutoSizing=false;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.raycastTarget=false;
        t.text=title;
        r.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        var cam=Camera.main;
        bool show=cam && journal && journal.hud && journal.hud.activeInHierarchy && Time.timeScale>0;
        int count=0;
        for(int i=0;i<5;i++)
        {
            var r=labels[i];
            if(!r) continue;
            bool visible=show && orbs[i] && orbs[i].gameObject.activeInHierarchy &&
                TryPosition(i,cam,ref count);
            if(r.gameObject.activeSelf!=visible) r.gameObject.SetActive(visible);
        }
    }

    bool TryPosition(int i,Camera cam,ref int count)
    {
        var orb=orbs[i].transform;
        Vector3 pos=orb.position;
        Vector3 eye=cam.transform.position;
        float distance=Vector3.Distance(pos,eye);
        if(distance>7f) return false;
        Vector3 v=cam.WorldToViewportPoint(pos);
        if(v.z<=cam.nearClipPlane || v.x<0 || v.x>1 || v.y<0 || v.y>1) return false;
        if((!items[i] || !items[i].IsHeld) &&
            Physics.Linecast(eye,pos,out RaycastHit hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(orb) && !hit.collider.transform.IsChildOf(orb)
            && (!journal.interaction || !hit.collider.transform.IsChildOf(journal.interaction.transform))) return false;
        Vector3 top=cam.WorldToScreenPoint(pos+cam.transform.up*.17f);
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,top,null,out Vector2 p)) return false;
        Rect area=canvas.rect;
        float x=Mathf.Clamp(p.x-Width*.5f,area.xMin+6,area.xMax-Width-6);
        Rect box=new Rect(x,p.y+10,Width,Height);
        for(int k=0;k<count;k++)
        {
            if(!box.Overlaps(used[k])) continue;
            box.y=used[k].yMax+6;
            k=-1;
        }
        if(box.yMax>area.yMax-4) return false;
        used[count++]=box;
        labels[i].anchoredPosition=box.center-area.center;
        return true;
    }

    void OnDisable()
    {
        foreach(var label in labels) if(label) label.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        foreach(var label in labels) if(label) Destroy(label.gameObject);
    }
}
