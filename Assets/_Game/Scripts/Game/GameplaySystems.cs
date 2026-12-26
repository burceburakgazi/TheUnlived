using UnityEngine;

// Creates the run-time gameplay systems and connects them to each other.
public sealed class GameplaySystems : MonoBehaviour
{
    public void Install(LuciaJournal journal)
    {
        new GameObject("Solid decor").AddComponent<SolidDecor>().Build();
        var player = journal.interaction.GetComponentInParent<CharacterController>();
        var guard = FindAnyObjectByType<CuratorAI>(FindObjectsInactive.Include);
        var capture = FindAnyObjectByType<CuratorContainment>();
        var echo = FindAnyObjectByType<LuciaEcho111>(FindObjectsInactive.Include);
        var sample = FindAnyObjectByType<MeshRenderer>();
        var surface = sample ? sample.sharedMaterial : null;
        var font = journal.goal ? journal.goal.font : null;

        new GameObject("Viewing deck").AddComponent<ViewingDeck>().Build(surface, font);
        var throwing = Resources.Load<ThrowableSettings>("Data/ThrowableSettings");
        if (player && throwing)
        {
            var thrower = player.gameObject.AddComponent<TokenThrower>();
            thrower.Setup(throwing);
            gameObject.AddComponent<TokenSpawner>().Spawn(throwing, surface, player);
            var prompt = NoticeCard.Create(transform, "Throw prompt", new Vector2(1f, 0f), new Vector2(-220, 70),
                new Vector2(360, 64), font);
            thrower.HeldChanged += held =>
            {
                if (held) prompt.Show("[Left click]  Throw coin", float.MaxValue);
                else prompt.Hide();
            };
        }

        var areas = Resources.Load<AreaSettings>("Data/AreaSettings");
        if (areas)
        {
            foreach (var area in areas.areas)
                new GameObject("Area - " + area.title).AddComponent<AreaZone>().Setup(area, areas.lightIntensity);
            areaCard = NoticeCard.Create(transform, "Area name", new Vector2(.5f, 1f), new Vector2(0, -90),
                new Vector2(520, 110), journal.world ? journal.world.font : font);
            AreaZone.Entered += Announce;
        }

        var sparks = echo && echo.sparks ? echo.sparks.GetComponent<ParticleSystemRenderer>() : null;
        gameObject.AddComponent<ParticleBursts>().Setup(sparks ? sparks.sharedMaterial : null);

        var music = Resources.Load<MusicSettings>("Data/MusicSettings");
        if (music) gameObject.AddComponent<MuseumMusic>().Setup(music, guard, capture);
        new GameObject("Danger feedback").AddComponent<DangerFeedback>().Setup(guard, capture);
    }

    NoticeCard areaCard;
    AreaZone current;

    void Announce(AreaZone zone)
    {
        if (zone == current) return;
        current = zone;
        areaCard.Show(zone.Title + "\n<size=20><color=#9AAAB2>" + zone.Subtitle + "</color></size>", 3f);
    }

    void OnDestroy() => AreaZone.Entered -= Announce;
}
