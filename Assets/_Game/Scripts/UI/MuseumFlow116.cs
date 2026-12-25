using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-800)]
public sealed class MuseumFlow116 : MonoBehaviour
{
    public static MuseumFlow116 Instance {get;private set;}
    enum Mode { Game, Title, Intro, Pause, Offer, Settings }
    Mode settingsReturn;
    Mode mode;
    LuciaJournal journal;
    Behaviour[] controls;
    bool[] saved;
    float scale=1, started;
    bool locked, resetting, relock;
    System.Action offerComplete;
    string offerText;
    static bool restart;
    AudioSource audioSource, musicSource;
    float masterVolume, effectsVolume, musicVolume;
    GUIStyle head,body,small;
    Texture2D panel,hover,down,brass,background;
    public static bool Protected => Instance && Instance.mode!=Mode.Game;
    public static float Effects => Instance ? Instance.effectsVolume : 1f;
    public static float MusicLevel => Instance ? Instance.musicVolume : 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded-=Loaded;
        SceneManager.sceneLoaded+=Loaded;
        Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    static void Loaded(Scene scene,LoadSceneMode m)
    {
        if(scene.name!="Museum" || Instance)return;
        new GameObject("Museum Game Manager").AddComponent<MuseumFlow116>();
    }

    void Awake()
    {
        Instance=this;
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.ignoreListenerPause=true;
        musicSource=gameObject.AddComponent<AudioSource>();musicSource.playOnAwake=false;musicSource.ignoreListenerPause=true;
        masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("Museum117.Master",1));
        effectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("Museum117.Effects",.85f));
        musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("Museum117.Music",.7f));
        ApplyAudio();
    }
    void ApplyAudio()
    {
        AudioListener.volume=masterVolume;
        audioSource.volume=effectsVolume;
        musicSource.volume=musicVolume;
    }
    void OpenSettings()
    {
        settingsReturn=mode;Enter(Mode.Settings);
    }
    void CloseSettings()
    {
        PlayerPrefs.SetFloat("Museum117.Master",masterVolume);
        PlayerPrefs.SetFloat("Museum117.Effects",effectsVolume);
        PlayerPrefs.SetFloat("Museum117.Music",musicVolume);
        PlayerPrefs.Save();
        Enter(settingsReturn);
    }
    void Start()
    {
        journal=Object.FindAnyObjectByType<LuciaJournal>();
        gameObject.AddComponent<MuseumDetails116>();
        if(!journal){enabled=false;return;}
        gameObject.AddComponent<MuseumUI117>().Install(journal);
        gameObject.AddComponent<MuseumAudio>();
        if(!journal.GetComponent<LuciaOrbLabels>())journal.gameObject.AddComponent<LuciaOrbLabels>();
        controls=journal.controls.Where(c=>c).Distinct().ToArray();
        if(restart){restart=false;mode=Mode.Game;return;}
        Enter(Mode.Title);
    }
    public static void Sound(string name,float volume=1)
    {
        if(!Instance)return;
        var clip=Resources.Load<AudioClip>("Museum116/"+name);
        if(clip)Instance.audioSource.PlayOneShot(clip,volume);
    }
    public static void SoundAt(string name,Vector3 position,float volume=1)
    {
        if(!Instance)return;
        var clip=Resources.Load<AudioClip>("Museum116/"+name);
        if(clip)
        {
            // A short sound at the exhibit itself; it can finish if the orb is picked up.
            var emitter=new GameObject("Museum spatial cue").AddComponent<AudioSource>();
            emitter.transform.position=position;
            emitter.playOnAwake=false;
            emitter.spatialBlend=1;
            emitter.rolloffMode=AudioRolloffMode.Linear;
            emitter.minDistance=1.5f;emitter.maxDistance=14f;
            emitter.dopplerLevel=0;emitter.volume=volume*Instance.effectsVolume;
            emitter.clip=clip;emitter.Play();
            Instance.StartCoroutine(Instance.DisposeCue(emitter.gameObject,clip.length+.2f));
        }
    }
    IEnumerator DisposeCue(GameObject cue,float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if(cue)Destroy(cue);
    }
    public static void Music(string name)
    {
        if(!Instance)return;
        var clip=Resources.Load<AudioClip>("Museum116/"+name);
        if(clip){Instance.musicSource.Stop();Instance.musicSource.clip=clip;Instance.musicSource.Play();}
    }
    public static void Restart()
    {
        if(Instance && Instance.resetting)return;
        if(Instance)Instance.resetting=true;
        restart=true;
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        var scene=SceneManager.GetActiveScene();
        if(scene.buildIndex>=0)SceneManager.LoadScene(scene.buildIndex);
#if UNITY_EDITOR
        else UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,new LoadSceneParameters(LoadSceneMode.Single));
#else
        else SceneManager.LoadScene("Museum");
#endif
    }
    public static bool ReadOffer(string detail,System.Action complete)
    {
        if(!Instance || Instance.mode!=Mode.Game)return false;
        Instance.offerText=detail;
        Instance.offerComplete=complete;
        Instance.Enter(Mode.Offer);
        return true;
    }
    void Enter(Mode next)
    {
        if(!locked)
        {
            saved=controls.Select(c=>c.enabled).ToArray();
            for(int i=0;i<controls.Length;i++)controls[i].enabled=false;
            scale=Time.timeScale;locked=true;
        }
        mode=next;started=Time.unscaledTime;
        Time.timeScale=0;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void Resume()
    {
        mode=Mode.Game;
        if(locked)
        {
            for(int i=0;i<controls.Length;i++)if(controls[i])controls[i].enabled=saved[i];
            Time.timeScale=scale;locked=false;
        }
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;relock=true;
    }
    void LateUpdate(){if(relock){relock=false;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}}
    void Update()
    {
        if(!journal || Keyboard.current==null)return;
        var k=Keyboard.current;
        if(mode==Mode.Game)
        {
            if(k.escapeKey.wasPressedThisFrame && Time.timeScale>0 && journal.interaction.isActiveAndEnabled &&
               !journal.IsOpen && (!journal.inspection || (!journal.inspection.IsOpen && !journal.inspection.IsAnimating)) &&
               !journal.desk.manager.IsTransitioning) {Enter(Mode.Pause);Sound("Press");}
            return;
        }
        if(mode==Mode.Intro && Time.unscaledTime-started>=30){Resume();return;}
        if(Time.unscaledTime-started<.2f)return;
        if(mode==Mode.Pause && k.escapeKey.wasPressedThisFrame){Sound("Press");Resume();}
        if(mode==Mode.Settings && k.escapeKey.wasPressedThisFrame){Sound("Press");CloseSettings();}
        if(mode==Mode.Offer && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))FinishOffer();
        if(mode==Mode.Intro && k.spaceKey.wasPressedThisFrame){Sound("Press");Resume();}
    }
    void FinishOffer()
    {
        var cb=offerComplete;offerComplete=null;
        Sound("Press");Resume();cb?.Invoke();
    }
    Texture2D Tex(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
    void Styles()
    {
        if(head!=null)return;
        Color gold=new Color32(222,188,118,255),ivory=new Color32(248,237,213,255);
        panel=Tex(new Color32(11,27,31,250));hover=Tex(new Color32(45,79,77,255));down=Tex(new Color32(130,100,54,255));
        brass=Tex(new Color32(196,157,84,255));background=Tex(new Color32(7,17,21,255));
        head=new GUIStyle(GUI.skin.label){fontSize=58,alignment=TextAnchor.MiddleCenter,wordWrap=true,fontStyle=FontStyle.Bold};head.normal.textColor=gold;
        body=new GUIStyle(GUI.skin.label){fontSize=29,alignment=TextAnchor.MiddleCenter,wordWrap=true};body.normal.textColor=ivory;
        small=new GUIStyle(body){fontSize=21};small.normal.textColor=gold;
    }
    bool Button(Rect rect,string label)
    {
        bool over=rect.Contains(Event.current.mousePosition);
        bool pressed=over && Mouse.current!=null && Mouse.current.leftButton.isPressed;
        if(Event.current.type==EventType.Repaint)
        {
            var visual=rect;
            if(pressed){visual.position+=new Vector2(7,4);visual.size-=new Vector2(14,8);}
            GUI.DrawTexture(visual,brass);
            GUI.DrawTexture(new Rect(visual.x+2,visual.y+2,visual.width-4,visual.height-4),
                pressed?down:over?hover:panel);
            GUI.Label(visual,label,body);
        }
        // Input rectangle remains stable while only the visible surface shrinks.
        if(!GUI.Button(rect,GUIContent.none,GUIStyle.none))return false;
        Sound("Press",.65f);return true;
    }
    float VolumeRow(float y,string label,float value)
    {
        var left=new GUIStyle(small){alignment=TextAnchor.MiddleLeft};
        GUI.Label(new Rect(430,y,330,48),label,left);
        float next=GUI.HorizontalSlider(new Rect(755,y+17,310,28),value,0,1);
        GUI.Label(new Rect(1080,y,95,48),Mathf.RoundToInt(next*100)+"%",small);
        return next;
    }
    void OnGUI()
    {
        if(mode==Mode.Game || resetting)return;
        Styles();
        GUI.depth=-100;
        var previous=GUI.matrix;
        float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),background);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*s)/2,(Screen.height-900*s)/2,0),Quaternion.identity,Vector3.one*s);
        GUI.DrawTexture(new Rect(298,88,1004,724),brass);
        GUI.DrawTexture(new Rect(300,90,1000,720),panel);
        GUI.DrawTexture(new Rect(360,232,880,2),brass);
        string title=mode==Mode.Title?"THE UNLIVED":mode==Mode.Pause?"PAUSED":mode==Mode.Offer?"WESTBRIDGE PUBLISHING":mode==Mode.Settings?"SETTINGS":"THE MUSEUM OF UNLIVED CHOICES";
        GUI.Label(new Rect(360,125,880,110),title,head);
        if(mode==Mode.Title)
        {
            GUI.Label(new Rect(380,248,840,65),"Every choice leaves a life behind.",body);
            if(Button(new Rect(580,350,440,70),"Begin")){Enter(Mode.Intro);}
            if(Button(new Rect(580,442,440,70),"Settings"))OpenSettings();
            if(Button(new Rect(580,534,440,70),"Exit"))Quit();
        }
        else if(mode==Mode.Pause)
        {
            if(Button(new Rect(580,280,440,70),"Resume"))Resume();
            if(Button(new Rect(580,372,440,70),"Settings"))OpenSettings();
            if(Button(new Rect(580,464,440,70),"Restart from beginning"))Restart();
            if(Button(new Rect(580,556,440,70),"Exit"))Quit();
        }
        else if(mode==Mode.Settings)
        {
            masterVolume=VolumeRow(290,"Master volume",masterVolume);
            effectsVolume=VolumeRow(385,"Sound effects",effectsVolume);
            musicVolume=VolumeRow(480,"Music",musicVolume);
            ApplyAudio();
            if(Button(new Rect(400,624,345,70),"Reset defaults"))
            { masterVolume=1;effectsVolume=.85f;musicVolume=.7f;ApplyAudio(); }
            if(Button(new Rect(855,624,345,70),"Back"))CloseSettings();
        }
        else if(mode==Mode.Offer)
        {
            GUI.Label(new Rect(400,235,800,45),"LONDON   /   PRIVATE CORRESPONDENCE",small);
            GUI.Label(new Rect(420,310,760,290),offerText,body);
            if(Button(new Rect(580,660,440,70),"Close letter  [E]"))FinishOffer();
        }
        else
        {
            float age=Time.unscaledTime-started;
            string message=age<10?"Jason enters a museum of lives that could have been.\n\nLucia's decision changed everything.":age<20?"Explore both realities. Compare what Lucia left behind.\n\nRestore three memories to reach the final exhibition.":"WASD  Move     SHIFT  Sprint     SPACE  Jump\nE  Interact     Q  Anchor     J  Journal\nZ  Zoom     H  Echo guide     ESC  Pause";
            GUI.Label(new Rect(395,280,810,310),message,body);
            GUI.Label(new Rect(500,605,600,45),Mathf.CeilToInt(30-age)+" seconds",small);
            if(Button(new Rect(580,670,440,70),"Continue  [Space]"))Resume();
        }
        GUI.matrix=previous;
    }
    void Quit(){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy(){if(Instance==this)Instance=null;foreach(var t in new[]{panel,hover,down,brass,background})if(t)Destroy(t);}
}
