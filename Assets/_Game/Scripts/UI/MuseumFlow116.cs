using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-800)]
public sealed partial class MuseumFlow116 : MonoBehaviour
{
    public static MuseumFlow116 Instance {get;private set;}
    enum Mode { Game, Title, Intro, Pause, Offer, Settings, Story, Lost, Won }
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
        gameObject.AddComponent<MuseumPopups>();
        gameObject.AddComponent<MuseumDecor>().Install(journal.desk.manager);
        gameObject.AddComponent<MuseumEasterEggs>().Install(journal);
        gameObject.AddComponent<GameplaySystems>().Install(journal);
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
    public static void Music(AudioClip clip)
    {
        if(!Instance || !clip)return;
        Instance.musicSource.Stop();Instance.musicSource.clip=clip;Instance.musicSource.loop=true;
        Instance.musicSource.Play();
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
    // Lose and win screens. Both offer a new run or the main menu.
    public static bool Lose() => Finish(Mode.Lost);
    public static bool Win() => Finish(Mode.Won);
    static bool Finish(Mode end)
    {
        if(!Instance)return false;
        if(Instance.mode!=end)Instance.Enter(end);
        return true;
    }
    static void MainMenu()
    {
        Restart();
        restart=false;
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
        if(!journal)return;
        UpdateIntroMusic();
        if(Keyboard.current==null)return;
        var k=Keyboard.current;
        if(mode==Mode.Game)
        {
            if(k.escapeKey.wasPressedThisFrame && Time.timeScale>0 && journal.interaction.isActiveAndEnabled &&
               !journal.IsOpen && (!journal.inspection || (!journal.inspection.IsOpen && !journal.inspection.IsAnimating)) &&
               !journal.desk.manager.IsTransitioning) {Enter(Mode.Pause);Sound("Press");}
            return;
        }
        if(mode==Mode.Intro && Time.unscaledTime-started>=30){Resume();return;}
        if(mode==Mode.Story)
        {
            float age=Time.unscaledTime-started;
            bool skip=age>.4f && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame);
            if(skip || age>=ShotSeconds*ShotCount)Enter(Mode.Intro);
            return;
        }
        if(Time.unscaledTime-started<.2f)return;
        if(mode==Mode.Lost || mode==Mode.Won)
        {
            if(Time.unscaledTime-started<1f)return;
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame){Sound("Press");Restart();}
            else if(k.escapeKey.wasPressedThisFrame){Sound("Press");MainMenu();}
            return;
        }
        if(mode==Mode.Pause && k.escapeKey.wasPressedThisFrame){Sound("Press");Resume();}
        if(mode==Mode.Settings && k.escapeKey.wasPressedThisFrame){Sound("Press");CloseSettings();}
        if(mode==Mode.Offer && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))FinishOffer();
        if(mode==Mode.Intro && k.spaceKey.wasPressedThisFrame){Sound("Press");NextIntroPage();}
    }
    // Each press turns one of the three guide pages; the last one starts the game.
    void NextIntroPage()
    {
        int page=(int)((Time.unscaledTime-started)/10f);
        if(page>=2){Resume();return;}
        started=Time.unscaledTime-(page+1)*10f;
    }
    void FinishOffer()
    {
        var cb=offerComplete;offerComplete=null;
        Sound("Press");Resume();cb?.Invoke();
    }
    void Quit(){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy(){if(Instance==this)Instance=null;}
}
