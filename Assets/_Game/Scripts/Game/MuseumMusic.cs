using UnityEngine;

// Exploration theme that hands over to a tense pulse while the Curator is chasing.
public sealed class MuseumMusic : MonoBehaviour
{
    MusicSettings settings;
    CuratorAI curator;
    CuratorContainment containment;
    AudioSource calm, tension;

    public void Setup(MusicSettings data, CuratorAI guard, CuratorContainment capture)
    {
        settings = data;
        curator = guard;
        containment = capture;
        calm = Loop(ProceduralMusic.Calm());
        tension = Loop(ProceduralMusic.Tension());
    }

    AudioSource Loop(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        source.playOnAwake = false;
        source.Play();
        return source;
    }

    void Update()
    {
        if (!calm) return;
        bool quiet = MuseumFlow116.Protected || Time.timeScale <= 0f || (containment && containment.InEntrance) ||
                     (LuciaFinalLetter.Current && LuciaFinalLetter.Current.Ending);
        bool chased = curator && curator.isActiveAndEnabled && curator.IsChasing;
        float level = quiet ? 0f : MuseumFlow116.MusicLevel;
        float step = Time.unscaledDeltaTime / settings.fadeSeconds;
        calm.volume = Mathf.MoveTowards(calm.volume, chased ? 0f : level * settings.calmVolume, step);
        tension.volume = Mathf.MoveTowards(tension.volume, chased ? level * settings.tensionVolume : 0f, step * 2f);
    }
}
