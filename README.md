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
| Left click | Throw a brass coin |

## Goal, winning and losing

Restore the three memories, bring them to the engine and read Lucia's last letter. Choosing one of the two final stands wins the game. The Curator hunts the player; losing every heart ends the run ("Memory lost") and opens the game over screen with **Try again** and **Main menu**. After the credits a win screen offers the same choices.

## Features by rubric criterion

**NPC and AI**
- *The Curator*: NavMesh agent with a finite state machine (patrol, investigate, chase and more), vision cone with line-of-sight raycast, hearing of the player's footsteps.
- *Echo*: a guide NPC with its own state machine (arrive, wander, investigate, approach, guide, wait, warn, retreat, hide). It takes cover from the Curator, warns with the Curator's direction, and on H gives a faint hint and lights the path.
- Brass coins can be thrown to make a noise somewhere else; both NPCs hear it.
- Animator locomotion follows agent velocity. Behaviour values are in `NPCConfig` ScriptableObjects and the Inspector.

**Player control and camera**: CharacterController with the Input System, sprint and jump; Cinemachine camera with near-plane collision handling.

**Core loop and game state**: title screen, opening sequence, pause, settings, win, loss and restart, controlled by `MuseumFlow116`.

**Level and environment**: one museum with distinct areas, two realities that change the exhibits, baked NavMesh, four named areas with trigger volumes whose light follows the player, and a raised viewing gallery with a ramp at each end.

**Physics and interaction**: raycast interaction, pick-ups and throwable coins with Rigidbody and continuous collision, trigger zones, physics layers, sockets, reality terminal, drawer and key, clock and word puzzles.

**UI and HUD**: objective and memory tracker, hearts, world-space interaction prompts, journal, pop-ups with mouse and keyboard support.

**Animation and feedback**: blend-tree locomotion, capture sequence, particles, post-processing volume.

**Audio**: title music, exploration music that turns tense during a chase, 3D footsteps and voices for the NPCs, room ambience, event sounds, volume sliders for master, effects and music.

**Code architecture**: small components, settings in ScriptableObjects (`Resources/Data`), events between systems (noise, lives, journal progress, objective changes, landed coins, entered areas).

**Extras**: eight hidden Easter eggs.

## Third-party assets

| Asset | Author / source | Licence |
|---|---|---|
| Cinzel font | The Cinzel Project Authors | SIL Open Font License (`Assets/_Game/Fonts/Licenses`) |
| Cormorant Garamond font | The Cormorant Project Authors | SIL Open Font License (`Assets/_Game/Fonts/Licenses`) |
| Liberation Sans (TextMesh Pro) | Red Hat | SIL Open Font License |
| Footstep recordings (`Resources/Footsteps`) | "Fantozzi's Footsteps", https://opengameart.org/content/fantozzis-footsteps-grasssand-stone | CC0 |
| Radio music (`Resources/Music/Radio.wav`, 25 s excerpt) | "80s Vice Synthwave" by Osynthw, https://pixabay.com/music/synthwave-80s-vice-synthwave-647709/ | Pixabay Content License |
| Ending theme, acceptance (`Resources/Music/EndingAccept.mp3`) | "Last Night in March" by HD-Studio, https://pixabay.com/music/traditional-jazz-last-night-in-march-201786/ | Pixabay Content License |
| Ending theme, staying (`Resources/Music/EndingStay.mp3`) | "Love in the Air" by HD-Studio, https://pixabay.com/music/traditional-jazz-love-in-the-air-223967/ | Pixabay Content License |
| Coin landing (`Resources/Music/CoinLand.mp3`) | "Coin Drop" by Rickmk2 (Freesound, via Pixabay), https://pixabay.com/sound-effects/film-special-effects-coin-drop-39914/ | Pixabay Content License |
| Title cover, opening pictures and wall paintings (`Resources/Menu`, `Resources/Art`) | TODO: add source | TODO |
| Sounds in `Resources/Museum116` and `Portrait.png` | TODO: add source | TODO |
| Cinemachine, ProBuilder, Input System, URP, TextMesh Pro | Unity Technologies | Unity package licences |
