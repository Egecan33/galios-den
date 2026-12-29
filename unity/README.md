# Gabalio's Den: Unity edition

A portrait roguelite duel built in Unity 6 (6000.3.30f1) for WebGL and phones, on the shared rules in [`docs/GAME_RULES.md`](../docs/GAME_RULES.md). The **Bloodline** expansion turns each fight into a dance of turns. On the enemy's turn you parry (tap in time) or dodge (swipe) each attack of its combo. Read a whole combo and the enemy staggers for a slash and a finisher. On your turn you swipe a slash chain on the beat. You play one heir at a time. Heirs fall or escape, the family grows, and the next heir is picked from children whose 62 genes change both their rules and their look.

- **Content:** 5 classes, 62 genes and 16 gene combos, 14 attack patterns, 9 event-room minigames and 10 den events. The den has 5 biomes and 56 fixed characters (48 commons, the Servant, the Monk, four bosses, the First Keeper and one secret boss), plus elites and the Fallen Kin (shades of dead heirs). The Armory holds 54 gear bases.
- **Progression:** the Manor, heirlooms, 8 Den Curses, 27 feats and 6 modes.
- **Design and balance:** the design is in [`DESIGN.md`](DESIGN.md), and the balance from simulated runs in [`docs/BALANCE.md`](../docs/BALANCE.md).
- **Art:** renders and concept art are in [`docs/GALLERY.md`](../docs/GALLERY.md). Every model, room and icon is made in code.

## Play

**Online:** <https://egecan33.github.io/galios-den/play/> (GitHub Pages, from [`docs/play`](../docs/play)).

**Locally,** serve the build with any static server and open <http://localhost:8140>:

```bash
python3 -m http.server 8140 --bind 127.0.0.1 --directory docs/play
```

Each attack shows its verb (TAP, HOLD, SWIPE, TRACE, MASH...) and a one-line rule. Tap or click to parry, and swipe or drag to dodge and slash. Space also strikes, H drinks a health potion and R a rage potion.

URL options, useful for demos and testing:

| Option | Effect |
| --- | --- |
| `?seed=7` | Replays the same den |
| `?autopilot=perfect\|human\|novice` | A pilot plays the real controls: Perfect pushes deep, Human plays and leaves like the balance bot, Novice is sloppy |
| `?speed=2` | Game speed, 0.25 to 8 |
| `?fresh` | Ignores and does not touch the saved progress |
| `?lang=tr` | Plays this session in that language (en, tr, de, fr, es, it, pt) without changing the saved one |
| `?naming=0` | Skips the "Name your house" sheet of a new family and keeps the rolled name |
| `?lab=1&pick=Sigil&depth=7` | Challenge Lab: plays one attack pattern or minigame on its own |
| `?event=TitheBowl` | Deals that den event after the first fight of every floor |
| `?genes=Colorblind,Gambler` | The run's heir carries these genes instead of its own (not on the Daily Den) |
| `?genes=Seasick&hallgenes=1` | The heir by the Hall's fire (and the child highlighted in the picker) wears the `genes` list too, looks and senses (display only) |
| `?menusenses=fight` | A Nearsighted heir's menus keep a fight's full blur, to compare with the readable menu blur |
| `?gfx=nopost,noadd,noinst,noaa,nofog,dpr1,info` | Graphics diagnostics for one device's glitch, each word switching one suspect off for the session: full-screen passes, per-pixel added lights, GPU instancing, MSAA, fog, the canvas's high pixel ratio (`safe` = all of them); `info` draws a line of graphics facts (build, GPU, screen, pixel ratio, MSAA, shader precision) on top. Works with the saved game; never saved |
| `?gfx=high` or `?gfx=light` | Forces the graphics level for the session, whatever Settings says. `noshadow`, `nobloom`, `nograde` and `noblur` switch one part of High off |
| `?gfx=oldgfx,dpr2,nofxaa,oldlights,unlit,near,nodust` | More graphics A/B words. `oldgfx` brings back the picture before the speckle fix all at once: kit parts baked flush (faces on one plane fought in the depth buffer), the canvas capped at pixel ratio 2, no edge smoothing, four per-pixel lights. `dpr2`, `nofxaa`, `oldlights` bring back one part each. `unlit` draws the toon surfaces in plain colour, `near` moves the camera's near plane to 0.3 m, `nodust` hides particle systems. `info` also shows depth bits, the scene's real MSAA samples, smoothing on or off, canvas ratio and frame rate. Never saved |
| `?fresh&stock=1` | A fresh family that has been down a while: every boss but the secret one beaten, curses and the pact open, part of the manor built, gear in the satchel |
| `?fresh&stock=1&autopilot=perfect&mode=BossRush` | The autopilot descends in that mode (BossRush, Gauntlet, DailyDen, Classic) when the family has it |
| `?dev=1` | Developer mode: a seeded old house (several generations, the dead, spouses) with everything open. Its history shows every family choice: matches within the house and with outsiders, a teacher pair that finished and one cut short, a score to settle and a child raised by the house. Every class bought with an adult of each at full might ready to go down, every Manor upgrade at its cap, every boss beaten (the secret one too), so every mode, curse, pack, heirloom and Pact condition and the full Blight are open; every feat, every Codex page, every lesson learned (the Tips switch still works), the best gear of every kind, House Rank 50 and the whole wardrobe; the purse refills to 99,999 so no purchase ever fails. It lives in a save of its own (keys ending `.dev`), so the player's house is never read or written, and a small "DEV" mark stays on screen. It persists between visits and works with the other switches (`lang=`, `gfx=`, `autopilot=`, `seed=` picks another house). Off the web: `-gd-dev` on the desktop build's command line |
| `?dev=1&fresh` | Builds the developer house again (its own slot only; the player's save is untouched) |

While it runs with any launch parameter (`?seed=3`, `?autopilot=human`, ...), the page exposes the game state as `window.galiosDen` (screen, floor, HP, enemy, duel state, FPS, frame time).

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
- **No imported art.** Characters are built from shaped primitives by `CastBuilder` and animated by spring rigs. Everything musical is synthesised at startup by `SoundSynth`; blows, coins and paper are recordings read from one file by `SoundPack` (`Resources/GaliosDenSounds.bytes`). Music and spoken lines are mp3 files in `Assets/StreamingAssets`, fetched when they are first needed. The fonts are open-licence.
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

- **EditMode (NUnit, 2020 tests with the platform tests; 2006 pass and 14 are skipped by design in the last full run).** Rules and formulas, the duel timing windows, every trait, the boss rotation, servant stacking, full seeded runs, and balance simulations. One test checks that a perfect pilot beats all four bosses.
- **PlayMode (664 tests pass in the last full run; the others only draw pictures or print reports when asked to).** They load the real scene: the human-like autopilot clears floors and reaches the gate and the result screen with no errors logged, and the layout tests check every screen from 360x640 to 1080x1920. `GALIOS_OVERFLOW=1` adds a gallery of every screen at seven sizes with a list of text that spills or is cut.
- **Platform tests (EditMode).** [`Tests/Platform`](Assets/GaliosDen/Tests/Platform) covers what a phone needs: the file save and its recovery, launch options without a URL, the safe area on simulated notched screens, the back button, haptics, the mobile player settings, the icon set and the privacy manifest.
- **CI.** [`unity-core.yml`](../.github/workflows/unity-core.yml) compiles the core and its EditMode tests against .NET 8 through [`CoreTests`](CoreTests), so the rules are tested on every push without a Unity license.

Run them locally (Unity 6000.3.30f1):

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

### iOS and Android

The project is prepared for both: saves go to a file on the device, the interface stays inside the safe area, the run pauses and saves when the app is backgrounded, and haptics, icons, player settings and the Apple privacy manifest are in place. With the Unity iOS or Android module installed, each build is one command from the repository root:

```bash
tools/build-ios.sh       # Xcode project in build/ios
tools/build-android.sh   # build/android/galios-den.aab, signed with the keystore named in the environment
```

[`docs/MOBILE.md`](../docs/MOBILE.md) has the rest: what still has to be done by hand, the store forms answered, and what has not been verified on a device.
