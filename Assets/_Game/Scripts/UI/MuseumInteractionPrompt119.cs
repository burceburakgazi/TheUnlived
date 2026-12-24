using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A presentation-only layer over PlayerInteraction's authoritative raycast and message.
// One real World Space canvas follows the hit; a screen-space fallback handles carrying,
// close-up geometry and long messages. No new ray can interact with anything.
[DefaultExecutionOrder(975)]
[DisallowMultipleComponent]
public sealed class MuseumInteractionPrompt119 : MonoBehaviour
{
    private static readonly Color Night = new Color32(10,21,26,238);
    private static readonly Color Brass = new Color32(222,185,113,255);
    private static readonly Color Ivory = new Color32(249,239,216,255);
    private static readonly Color Mint = new Color32(132,226,205,255);
    private const float DesignHeight = 1080f;
    private const float WorldWidth = 430f;
    private const float WorldHeight = 83f;
    private const float HudWidth = 660f;
    private const float HudHeight = 108f;
    private static readonly float[] WorldOffsets = {-105f, 105f};

    private PlayerInteraction owner;
    private Camera view;
    private TMP_Text legacy;
    private float legacyAlpha;
    private bool ready;
    private PromptPanel worldPanel, hudPanel;
    private string previousMessage;
    private string keyLabel;
    private string displayMessage;
    private float pressedAt = -10f;
    private readonly Vector3[] corners = new Vector3[4];

    private sealed class PromptPanel
    {
        public Canvas canvas;
        public RectTransform canvasRect;
        public RectTransform plate;
        public RectTransform key;
        public Image keyFill;
        public TMP_Text keyText;
        public TMP_Text actionText;
        public float width, height;
        public void SetVisible(bool visible)
        {
            if (canvas && canvas.gameObject.activeSelf != visible)
                canvas.gameObject.SetActive(visible);
        }
    }

    public void Initialize(PlayerInteraction interaction, Camera camera, TMP_Text prompt)
    {
        if (ready || !interaction || !camera || !prompt) return;
        var font = prompt.font ? prompt.font : TMP_Settings.defaultFontAsset;
        if (!font) return; // Original UI remains available.
        owner = interaction;
        view = camera;
        legacy = prompt;
        legacyAlpha = legacy.alpha;

        worldPanel = BuildPanel("Interaction Prompt 119 - World Space", true, WorldWidth, WorldHeight, font);
        hudPanel = BuildPanel("Interaction Prompt 119 - Carry HUD", false, HudWidth, HudHeight, font);
        ready = true;
        worldPanel.SetVisible(false);
        hudPanel.SetVisible(false);
    }

    private static RectTransform Rect(Transform parent,string name,float width,float height,float x=0,float y=0)
    {
        var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent,false);
        t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,.5f);
        t.sizeDelta=new Vector2(width,height);
        t.anchoredPosition=new Vector2(x,y);
        return t;
    }

    private static Image Block(Transform parent,string name,float width,float height,Color color,float x=0,float y=0)
    {
        var img=Rect(parent,name,width,height,x,y).gameObject.AddComponent<Image>();
        img.color=color;
        img.raycastTarget=false;
        return img;
    }

    private static TMP_Text Text(Transform parent,string name,float w,float h,TMP_FontAsset font,
        float size, Color color,TextAlignmentOptions align)
    {
        var t=Rect(parent,name,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;
        t.color=color;
        t.fontSize=size;
        t.fontSizeMin=20;
        t.fontSizeMax=size;
        t.enableAutoSizing=true;
        t.alignment=align;
        t.raycastTarget=false;
        t.textWrappingMode=TextWrappingModes.Normal;
        t.overflowMode=TextOverflowModes.Ellipsis;
        return t;
    }

    private PromptPanel BuildPanel(string name,bool world,float width,float height,TMP_FontAsset font)
    {
        var g=new GameObject(name,typeof(RectTransform),typeof(Canvas));
        var canvas=g.GetComponent<Canvas>();
        var r=(RectTransform)g.transform;
        canvas.renderMode=world ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        if (world)
        {
            canvas.worldCamera=view;
            r.sizeDelta=new Vector2(width,height);
            r.localScale=Vector3.one*.002f;
        }
        else
        {
            canvas.sortingOrder=30;
            var scaler=g.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Height-based sizing maintains the same vertical fraction at other aspect ratios.
            scaler.matchWidthOrHeight=1f;
        }
        // Do not add a GraphicRaycaster, Collider or Rigidbody.
        var plate=Rect(r,"Prompt",width,height);
        if (!world) plate.anchoredPosition=new Vector2(0,-144);
        Block(plate,"Background",width,height,Night);
        Block(plate,"Gold edge",width-2,2,Brass,0,-height*.5f+1);
        Block(plate,"Left edge",3,height-2,Brass,-width*.5f+1.5f,0);

        var cap=Rect(plate,"Key cap",58,56,-width*.5f+43,0);
        var fill=Block(cap,"Brass key",58,56,Brass);
        Block(cap,"Key recess",54,52,new Color32(28,48,48,255));
        var label=Text(cap,"Key",50,50,font,32,Ivory,TextAlignmentOptions.Center);
        var action=Text(plate,"Action",width-102,height-14,font,28,Ivory,TextAlignmentOptions.Left);
        action.rectTransform.anchoredPosition=new Vector2(35,0);
        return new PromptPanel{canvas=canvas,canvasRect=r,plate=plate,key=cap,
            keyFill=fill,keyText=label,actionText=action,width=width,height=height};
    }

    private static bool IsSupportedKey(char ch) => ch=='E'||ch=='Q'||ch=='R'||ch=='H';
    private static void Parse(string message,out string key,out string action)
    {
        key="";
        action=message.Trim();
        // Leave all multi-key instructions intact; never hide a required input.
        if (action.IndexOf('|')>=0) return;
        if (action.Length>=4&&action[0]=='['&&action[2]==']'&&IsSupportedKey(action[1]))
        {
            key=action.Substring(1,1);
            action=action.Substring(3).TrimStart();
        }
        else if (action.StartsWith("Press ",StringComparison.OrdinalIgnoreCase)&&action.Length>9&&
            IsSupportedKey(char.ToUpperInvariant(action[6]))&&action.Substring(7).StartsWith(" to ",StringComparison.OrdinalIgnoreCase))
        {
            key=char.ToUpperInvariant(action[6]).ToString();
            action=action.Substring(11).TrimStart();
        }
        else if (action.Length>2&&action[1]==':'&&IsSupportedKey(action[0]))
        {
            key=action.Substring(0,1);
            action=action.Substring(2).TrimStart();
        }
        if (action.Length==0) {key="";action=message;return;}
        // Preserve the text of every instruction, including actual socket colour/id.
        if (key.Length>0) action=char.ToUpperInvariant(action[0])+action.Substring(1);
    }

    private static void SetText(PromptPanel panel,string key,string action)
    {
        bool hasKey=!string.IsNullOrEmpty(key);
        panel.key.gameObject.SetActive(hasKey);
        panel.keyText.text=key;
        panel.actionText.text=action;
        var rt=panel.actionText.rectTransform;
        rt.sizeDelta=new Vector2(panel.width-(hasKey?102:34),panel.height-14);
        rt.anchoredPosition=new Vector2(hasKey?35:0,0);
        panel.actionText.alignment=hasKey ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
    }

    private static bool Pressed(string key)
    {
        var kb=Keyboard.current;
        if (kb==null) return false;
        switch(key)
        {
            case "E": return kb.eKey.wasPressedThisFrame;
            case "Q": return kb.qKey.wasPressedThisFrame;
            case "R": return kb.rKey.wasPressedThisFrame;
            case "H": return kb.hKey.wasPressedThisFrame;
            default: return false;
        }
    }

    private void Animate(PromptPanel p)
    {
        float t=Mathf.Clamp01((Time.unscaledTime-pressedAt)/.18f);
        float pulse=(1-t)*(1-t);
        p.key.localScale=Vector3.one*(1-.09f*pulse);
        p.keyFill.color=Color.Lerp(Brass,Mint,pulse);
    }

    private bool PlaceWorld(Vector3 hit)
    {
        if (!view || view.orthographic) return false;
        var cameraTransform=view.transform;
        Vector3 screenHit=view.WorldToViewportPoint(hit);
        // Only a real, nearby target from PlayerInteraction can enter this function.
        // Very close targets use the HUD rather than a canvas inside the object.
        if (screenHit.z<.76f||screenHit.z>6f||screenHit.x<.12f||screenHit.x>.88f||
            screenHit.y<.12f||screenHit.y>.88f) return false;

        float depth=screenHit.z-.28f;
        if (depth<=view.nearClipPlane+.12f) return false;
        float unit=2f*depth*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad)/DesignHeight;
        if (unit<=0f) return false;
        worldPanel.canvasRect.localScale=Vector3.one*unit;
        // Keep the card close to the aim point, but below the object's centre
        // so it doesn't overlap the existing orb name plates above the sphere.
        // Try above as an alternative when the floor or table would cover it.
        foreach (float y in WorldOffsets)
        {
            Vector3 pos=hit-cameraTransform.forward*.28f+cameraTransform.up*(y*unit);
            worldPanel.canvasRect.SetPositionAndRotation(pos,cameraTransform.rotation);
            // Bounds and occlusion checks concern only the canvas, never interactables.
            // RectTransform corners are available even before the canvas is made visible.
            worldPanel.canvasRect.GetWorldCorners(corners);
            bool fits=true;
            for (int i=0;i<corners.Length;i++)
            {
                Vector3 v=view.WorldToViewportPoint(corners[i]);
                if (v.z<=view.nearClipPlane || v.x<.025f || v.x>.975f ||
                    v.y<.08f || v.y>.78f || Obstructed(corners[i]))
                {fits=false;break;}
            }
            if (fits && !Obstructed(pos)) return true;
        }
        return false;
    }

    private bool Obstructed(Vector3 point)
    {
        // Same default raycast layers and non-trigger policy as the interaction ray.
        // A foreground wall, plinth or table forces the readable screen HUD.
        // Ignore the player's own hierarchy only (such as the held item).
        Vector3 delta=point-view.transform.position;
        float distance=delta.magnitude;
        if (distance<=.02f) return true;
        if (!Physics.Raycast(view.transform.position,delta/distance,out RaycastHit hit,
            Mathf.Max(.01f,distance-.015f),Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore)) return false;
        if (hit.collider.transform.IsChildOf(owner.transform))
        {
            // Use the full set only if a player collider masks a real obstruction.
            foreach (var h in Physics.RaycastAll(view.transform.position,delta/distance,distance-.015f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(owner.transform)) return true;
            return false;
        }
        return true;
    }

    private void LateUpdate()
    {
        if (!ready) return;
        if (!owner || !view || !legacy || !owner.isActiveAndEnabled||
            !legacy.gameObject.activeInHierarchy || Cursor.lockState!=CursorLockMode.Locked||
            Time.timeScale<=0 || MuseumFlow116.Protected)
        {
            Hide();
            return;
        }
        string message=legacy.text;
        if (string.IsNullOrWhiteSpace(message)) {Hide();return;}
        legacy.alpha=0f; // Show exactly one prompt, while preserving its original data source.
        if (message!=previousMessage)
        {
            previousMessage=message;
            Parse(message,out keyLabel,out displayMessage);
            SetText(worldPanel,keyLabel,displayMessage);
            SetText(hudPanel,keyLabel,displayMessage);
        }
        if (Pressed(keyLabel)) pressedAt=Time.unscaledTime;
        // Long or combined instructions need extra width; drop/anchor/status
        // is screen space even if the player happens to look at an unrelated prop.
        bool contextual=!string.IsNullOrEmpty(keyLabel)&&displayMessage.Length<=50&&
            message.IndexOf('|')<0&&owner.TryGetPromptTarget(out Vector3 hit)&&PlaceWorld(hit);
        worldPanel.SetVisible(contextual);
        hudPanel.SetVisible(!contextual);
        if(contextual)Animate(worldPanel);else Animate(hudPanel);
    }

    private void Hide()
    {
        if(worldPanel!=null)worldPanel.SetVisible(false);
        if(hudPanel!=null)hudPanel.SetVisible(false);
        if(legacy)legacy.alpha=0f;
    }

    private void OnDisable()
    {
        if(!ready)return;
        Hide();
        // When the presentation layer is manually disabled, the original prompt works.
        if(legacy)legacy.alpha=legacyAlpha;
    }

    private void OnDestroy()
    {
        if(legacy)legacy.alpha=legacyAlpha;
        if(worldPanel!=null&&worldPanel.canvas)Destroy(worldPanel.canvas.gameObject);
        if(hudPanel!=null&&hudPanel.canvas)Destroy(hudPanel.canvas.gameObject);
    }
}
