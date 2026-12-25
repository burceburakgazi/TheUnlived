using TMPro;
using UnityEngine;

// The row of hearts in the Curator banner. Redraws only when the containment reports a change.
public sealed class CuratorHeartsHud : MonoBehaviour
{
    CuratorContainment source;
    UnityEngine.UI.Image[] hearts;
    Sprite heartFull, heartEmpty;

    public void Build(CuratorContainment containment, RectTransform panel, TMP_Text label, int count)
    {
        source = containment;
        heartFull = MakeHeart(true);
        heartEmpty = MakeHeart(false);
        hearts = new UnityEngine.UI.Image[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Heart", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var r = (RectTransform)go.transform;
            r.SetParent(panel, false);
            r.anchorMin = r.anchorMax = new Vector2(.04f, .5f);
            r.pivot = new Vector2(0f, .5f);
            r.anchoredPosition = new Vector2(48 * i - 6, 0);
            r.sizeDelta = new Vector2(46, 46);
            hearts[i] = go.GetComponent<UnityEngine.UI.Image>();
            hearts[i].raycastTarget = false;
        }
        label.rectTransform.offsetMin = new Vector2(48 * count + 18, 3);
        source.LivesChanged += Refresh;
    }

    void Refresh(int lives)
    {
        for (int i = 0; i < hearts.Length; i++) hearts[i].sprite = i < lives ? heartFull : heartEmpty;
    }

    // Glossy red heart, or a dim hollow one for a lost life. Rendered large and sampled down.
    Sprite MakeHeart(bool full)
    {
        const int n=256;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,true){filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        var colors=new Color[n*n];
        float Curve(float u,float v)
        {
            float q=u*u+v*v-1;
            return q*q*q-u*u*v*v*v;
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f-n*.5f)/(n*.39f),v=(y+.5f-n*.48f)/(n*.37f);
            // Dividing by the slope gives an even, one-pixel soft edge all the way round.
            float f=Curve(u,v), e=.002f;
            float slope=new Vector2(Curve(u+e,v)-f,Curve(u,v+e)-f).magnitude/e;
            float inside=-f/Mathf.Max(.05f,slope)*n*.38f;
            float alpha=Mathf.Clamp01(inside+.5f);
            Color c;
            if(full)
            {
                c=Color.Lerp(new Color32(176,34,66,255),new Color32(255,112,128,255),Mathf.Clamp01(v*.5f+.55f));
                float shine=Mathf.Clamp01(1-new Vector2((u+.48f)*2.6f,(v-.52f)*3.4f).magnitude);
                c=Color.Lerp(c,Color.white,shine*.75f);
                c=Color.Lerp(new Color32(255,214,196,255),c,Mathf.Clamp01((inside-5)/3));
            }
            else
            {
                c=Color.Lerp(new Color(.55f,.42f,.48f),new Color(.11f,.09f,.14f),Mathf.Clamp01((inside-9)/3));
            }
            c.a=alpha;
            colors[y*n+x]=c;
        }
        t.SetPixels(colors);t.Apply(true);
        return Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f);
    }
    void OnDestroy()
    {
        if (source) source.LivesChanged -= Refresh;
        if (heartFull) { Destroy(heartFull.texture); Destroy(heartFull); }
        if (heartEmpty) { Destroy(heartEmpty.texture); Destroy(heartEmpty); }
    }
}
