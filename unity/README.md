# Galio's Den: Unity edition

A one-tap hypercasual remake of the console game, built in Unity 2022.3 LTS for WebGL and mobile portrait screens. It plays by the shared rules in [`docs/GAME_RULES.md`](../docs/GAME_RULES.md). The turn-based menu becomes a timing duel: an enemy winds up, a ring closes on it, and you tap on the impact.

Every character has its own trait and line of dialogue. The Hexmother fakes swings, the Shade Knight hides its ring and strikes twice, the Warden shrugs off sloppy hits, the Ghoul heals between swings. Four bosses rotate on every third floor. After each floor you choose to descend, or escape and bank your gold for permanent upgrades.

## Play

The web build is committed in [`docs/play`](../docs/play). Serve it with any static server:

```bash
python3 -m http.server 8140 --bind 127.0.0.1 --directory docs/play
```

Then open <http://localhost:8140>. Tap, click or press Space to strike. H drinks a health potion, R a rage potion, Esc pauses.

URL options, useful for demos and testing:

| Option | Effect |
| --- | --- |
| `?seed=7` | Replays the same den |
| `?autopilot=perfect\|human\|masher` | A bot plays: frame-perfect, human-like (timing noise, potions, sensible exits), or a random tapper |
| `?speed=2` | Game speed, 0.25 to 8 |
| `?fresh` | Ignores and does not touch the saved progress |

While it runs, the page exposes the game state as `window.galiosDen` (screen, floor, HP, enemy, duel state, FPS, frame time).

## Architecture

The rules are plain C# with no reference to UnityEngine (`noEngineReferences` in the assembly definition). Unity only presents them.

```mermaid
flowchart LR
    subgraph Core["GaliosDen.Core (pure C#)"]
        Balance --> Run
        Catalog[EnemyCatalog + EnemyTraits] --> Encounter --> Run
        Run --> Duel
        Run --> Hero
        Run --> Enemy
        Progression
        Simulator[RunSimulator + Pilots]
    end
    subgraph Game["GaliosDen.Game (Unity)"]
        Bootstrap[GameBootstrap] --> Director[GameDirector]
        Director --> Presenter[CombatPresenter]
        Presenter --> Views[Actors, RingView, HudView, Popups]
        Presenter --> Sound[SoundBank + SoundSynth]
        Director --> Platform[SaveService, WebBridge, Autopilot]
    end
    Run -- events --> Presenter
    PlayerInput --> Director --> Run
```

| Assembly | Folder | Contents |
| --- | --- | --- |
| `GaliosDen.Core` | `Scripts/Core` | `Balance` (every formula), the seeded random source, `Hero`, the `Enemy` hierarchy driven by immutable `EnemyTraits`, `EnemyCatalog`, `Run`/`Encounter`, the `Duel` timing state machine, meta `Progression`, a headless `RunSimulator` with bot pilots |
| `GaliosDen.Game` | `Scripts/Game` | `GameBootstrap` (composition root, builds the scene in code), `GameDirector` (screen state machine), `CombatPresenter` (maps core events to animation, sound and UI), procedural characters and dungeon, UI, synthesised audio, platform services |
| `GaliosDen.Editor` | `Scripts/Editor` | `ProjectSetup` (materials, scene, player settings), `BuildScript` (WebGL), `SoundExport` (writes every sound to WAV) |

Some decisions:

- **Traits, not subclasses.** A new enemy is one line in `EnemyCatalog`: a name, an archetype for its model and a fluent trait chain such as `.WithFeints(35)` or `.WithArmor(50).WithHeavySlams(20)`. `Enemy.PlanSwing` turns the traits into a `SwingPlan` (windup, heavy, feint, hidden), and `Run` applies armor, dodge, thorns, regen and life drain when a strike resolves.
- **The core does not know about time.** `Duel` advances only when `Tick(dt)` is called and reports through events, so the same code runs in the game, in tests at any speed, and in the simulator with thousands of runs a second.
- **No imported art or audio.** Characters are built from shaped primitives by `CastBuilder` and animated by spring rigs. Every sound is synthesised at startup by `SoundSynth`. The only third-party asset is the TextMesh Pro font.
- **One seeded random source** feeds all rules, so a seed and a tap sequence replay exactly. Presentation-only randomness (particles, voices) uses its own stream.

## Sound

Sound is generated in code, built on the Hicaz makam (Phrygian dominant on D):

- **Oud.** A Karplus-Strong plucked string. Each strike in a streak climbs the scale, and a Perfect jumps an octave.
- **Darbuka.** It counts every windup: *dum* at the start, *tek, tek*, then the impact. The rhythm also carries hidden-ring swings.
- **Zil and bendir.** Coins, potions and heavy slams.
- **Ney.** It announces each boss.
- **Voices.** Characters babble in band-limited formant syllables, pitched by archetype and size.

Every effect is high-passed, normalised to its own peak and kept free of harsh high end. To listen without the game:

```bash
Unity -batchmode -nographics -quit -projectPath unity -executeMethod GaliosDen.Editor.SoundExport.Run
```

This writes each sound and a 24-second `DemoReel.wav` to `unity/SoundPreview/`, which is ignored by git.

## Tests

- **EditMode (NUnit, 71 tests).** Rules and formulas, the duel timing windows, every trait, the boss rotation, servant stacking, full seeded runs, and balance simulations. One test checks that a perfect pilot beats all four bosses.
- **PlayMode smoke test.** Loads the real scene with the human-like autopilot at 4x speed. It checks that the bot clears floors, reaches the floor gate and the result screen, and that no errors are logged.
- **CI.** [`unity-core.yml`](../.github/workflows/unity-core.yml) compiles the core and its EditMode tests against .NET 8 through [`CoreTests`](CoreTests), so the rules are tested on every push without a Unity license.

Run them locally (Unity 2022.3.27f1):

```bash
Unity -batchmode -projectPath unity -runTests -testPlatform EditMode -testResults edit.xml
Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode -testResults play.xml
```

## Build

Open `unity/` in Unity Hub, or build the web version from the command line:

```bash
Unity -batchmode -nographics -quit -projectPath unity -executeMethod GaliosDen.Editor.BuildScript.BuildWebGL
```

`BuildWebGL` runs `ProjectSetup` first, which generates materials, the game art asset, the `Main` scene and the player settings from code. It then writes the gzip-compressed build to `docs/play` with the custom loader template in `Assets/WebGLTemplates/GaliosDen`.
