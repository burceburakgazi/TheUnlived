using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post-processing that answers the Curator: the edges close in during a chase and flare on capture.
public sealed class DangerFeedback : MonoBehaviour
{
    [Range(0f, 1f)] public float chaseVignette = .42f;
    [Range(0f, 1f)] public float captureAberration = .6f;

    CuratorAI curator;
    CuratorContainment containment;
    Volume volume;
    VolumeProfile profile;
    Vignette vignette;
    ChromaticAberration aberration;
    float amount;

    public void Setup(CuratorAI guard, CuratorContainment capture)
    {
        curator = guard;
        containment = capture;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vignette = profile.Add<Vignette>();
        vignette.color.Override(new Color(.35f, 0f, .04f));
        vignette.smoothness.Override(.6f);
        vignette.intensity.Override(chaseVignette);
        aberration = profile.Add<ChromaticAberration>();
        aberration.intensity.Override(0f);
        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 20f;
        volume.weight = 0f;
        volume.sharedProfile = profile;
    }

    void Update()
    {
        bool caught = containment && containment.IsProcessing;
        bool chased = curator && curator.isActiveAndEnabled && curator.IsChasing;
        amount = Mathf.MoveTowards(amount, caught ? 1f : chased ? .8f : 0f, Time.unscaledDeltaTime * 2f);
        // A slow pulse, like a heartbeat, while being chased.
        float pulse = chased && !caught ? .85f + .15f * Mathf.Sin(Time.time * 6f) : 1f;
        volume.weight = amount * pulse;
        aberration.intensity.value = caught ? captureAberration : .15f;
    }

    void OnDestroy()
    {
        if (profile) Destroy(profile);
    }
}
