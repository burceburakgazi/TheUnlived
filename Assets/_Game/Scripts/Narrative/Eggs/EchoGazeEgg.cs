using UnityEngine;

// Echo speaks up after being looked at from nearby. Looking away only drains the timer slowly,
// because Echo rarely stands still.
public sealed class EchoGazeEgg : MonoBehaviour
{
    [Min(1f)] public float range = 7f;
    [Range(5f, 45f)] public float angle = 22f;
    [Min(.5f)] public float seconds = 2.5f;

    LuciaEcho111 echo;
    float watched;

    public void Build(LuciaEcho111 target) => echo = target;

    void Update()
    {
        var cam = Camera.main;
        if (!echo || !echo.figure || !echo.figure.gameObject.activeInHierarchy || !cam || Time.timeScale <= 0f)
            return;
        var to = echo.figure.position + Vector3.up * 1.1f - cam.transform.position;
        bool looking = to.magnitude < range && Vector3.Angle(cam.transform.forward, to) < angle;
        watched = Mathf.Max(0f, watched + (looking ? Time.deltaTime : -Time.deltaTime * .5f));
        if (watched < seconds || MuseumEasterEggs.Has(MuseumEasterEggs.Egg.Echo)) return;
        echo.Confide("You keep looking at me, Jason. She used to, too.");
        MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Echo);
    }
}
