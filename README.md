# The Unlived — Museum of Unwritten Choices

A first-person narrative puzzle game with light stealth. Jason walks through a museum of the life Lucia chose and the life she never lived, restores three memories and decides how her story ends.

- **Course:** CSE 4213 Game Programming, final project
- **Track:** 3D
- **Engine:** Unity 6000.6.4f1, Universal Render Pipeline
- **Play time:** about 5–10 minutes

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look |
| Shift | Sprint |
| Space | Jump |
| E | Interact / pick up / place |
| Q | Anchor the held object |
| R | Return the held object |
| J | Journal |
| Z | Zoom |
| H | Ask Echo for a hint |
| Esc | Pause |

## Goal, winning and losing

Restore the three memories, bring them to the engine and read Lucia's last letter. Choosing one of the two final stands wins the game. The Curator hunts the player; losing every heart ends the run ("Memory lost") and restarts it.

## Features by rubric criterion

**NPC and AI**
- *The Curator*: NavMesh agent with a finite state machine (patrol, investigate, chase and more), vision cone with line-of-sight raycast, hearing of the player's footsteps.
- *Echo*: a guide NPC with its own state machine (arrive, wander, investigate, approach, guide, wait, warn, retreat, hide). It takes cover from the Curator, warns with the Curator's direction, and on H gives a faint hint and lights the path.
- Animator locomotion follows agent velocity. Behaviour values are in `NPCConfig` ScriptableObjects and the Inspector.

**Player control and camera**: CharacterController with the Input System, sprint and jump; Cinemachine camera with near-plane collision handling.

**Core loop and game state**: title screen, opening sequence, pause, settings, win, loss and restart, controlled by `MuseumFlow116`.

**Level and environment**: one museum with distinct areas, two realities that change the exhibits, baked NavMesh, lighting along the route.

**Physics and interaction**: raycast interaction, pick-ups with Rigidbody, sockets, reality terminal, drawer and key, clock and word puzzles.

**UI and HUD**: objective and memory tracker, hearts, world-space interaction prompts, journal, pop-ups with mouse and keyboard support.

**Animation and feedback**: blend-tree locomotion, capture sequence, particles, post-processing volume.

**Audio**: title music, 3D footsteps and voices for the NPCs, room ambience, event sounds, volume sliders for master, effects and music.

**Extras**: eight hidden Easter eggs.

## Third-party assets

| Asset | Author / source | Licence |
|---|---|---|
| Cinzel font | The Cinzel Project Authors | SIL Open Font License (`Assets/_Game/Fonts/Licenses`) |
| Cormorant Garamond font | The Cormorant Project Authors | SIL Open Font License (`Assets/_Game/Fonts/Licenses`) |
| Liberation Sans (TextMesh Pro) | Red Hat | SIL Open Font License |
| Footstep recordings (`Resources/Footsteps`) | "Fantozzi's Footsteps", https://opengameart.org/content/fantozzis-footsteps-grasssand-stone | CC0 |
| Radio music (`Resources/Music/Radio.wav`, 25 s excerpt) | "80s vice synthwave" — TODO: add author and page link | TODO |
| Title cover, opening pictures and wall paintings (`Resources/Menu`, `Resources/Art`) | TODO: add source | TODO |
| Sounds in `Resources/Museum116` and `Portrait.png` | TODO: add source | TODO |
| Cinemachine, ProBuilder, Input System, URP, TextMesh Pro | Unity Technologies | Unity package licences |
