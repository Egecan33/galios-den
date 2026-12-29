# Gabalio's Den

*Formerly "Galio's Den". The repository, the web addresses and the code still use the old spelling (`galios-den`, `GaliosDen`).*

[![Java edition](https://github.com/Egecan33/galios-den/actions/workflows/java.yml/badge.svg)](https://github.com/Egecan33/galios-den/actions/workflows/java.yml)
[![Unity core](https://github.com/Egecan33/galios-den/actions/workflows/unity-core.yml/badge.svg)](https://github.com/Egecan33/galios-den/actions/workflows/unity-core.yml)

<a href="https://egecan33.github.io/galios-den/trailer/"><img src="docs/media/trailer-loop.webp" alt="A short loop from the Gabalio's Den trailer; opens the trailer page" width="270"></a>

[Watch the trailer (82 s)](https://egecan33.github.io/galios-den/trailer/) · [portrait cut](https://egecan33.github.io/galios-den/media/gabalios-den-trailer-portrait.mp4)

**Play it in the browser: <https://egecan33.github.io/galios-den/play/>** (built for a phone held upright; on a computer it fills the window and plays with the mouse, the keyboard or a controller).

Downloads (web build, a Mac app and an Android APK) are on the [latest release page](https://github.com/Egecan33/galios-den/releases/latest). The game's own page is <https://egecan33.github.io/galios-den/>.

<img src="docs/media/hall-wide.jpg" alt="The Hall in a wide window: the heir by the fire, the den's mouth behind them, the cards in a column at the right" width="820">

<img src="docs/media/hall.jpg" alt="The Hall: the den's mouth, the heir by the fire, the Today banner, the DESCEND card and the tab bar" width="180"> <img src="docs/media/fight-swing.jpg" alt="A stagger in the Crypt: the finisher arrows beside a Bone Hound" width="180"> <img src="docs/media/boss.jpg" alt="Gatekeeper Gabalio on floor 3 as his second phase starts" width="180"> <img src="docs/media/den-event.jpg" alt="A den event: the Tithe Bowl and its three choices" width="180"> <img src="docs/media/sense-colorblind.jpg" alt="The Colorblind gene: the whole den drawn in grey" width="180"> <img src="docs/media/sense-upside-down.jpg" alt="The Topsy-Turvy gene: the whole game drawn upside down" width="180">

<img src="docs/media/family-tree.jpg" alt="The family tree of a house in its 97th year, with the heir marked" width="180"> <img src="docs/media/armory-shiny.jpg" alt="The Armory of a finished house: shiny legendary gear, worn and in the stash" width="180"> <img src="docs/gallery/boards.jpg" alt="The board of the week: houses of other players and the game's own" width="180"> <img src="docs/gallery/heir-picker-living-family.jpg" alt="Who goes down? Five of the family stand by the fire" width="180"> <img src="docs/gallery/manor-tab.jpg" alt="The Manor on its hill at dusk" width="180"> <img src="docs/gallery/run-summary.jpg" alt="The page after an escape: the heir walks out into the morning" width="180">

The Hall on a computer and on a phone, a stagger, a boss, a den event, two genes that change how the screen looks (Colorblind, Topsy-Turvy), the family tree, the Armory, the board of the week, the choice of the next heir, the Manor and an escape. More frames are in the [gallery](docs/GALLERY.md).

## What it is

Gabalio's Den is a roguelite timing duel made in Unity (C#) for the web and phones. You go down a den floor by floor. Each fight is a short exchange of turns: the enemy throws a combo, you answer every attack by tapping or swiping on time, and then you hit back. You play one heir at a time. There is a story behind the den, told in short scenes, by the wardens themselves and on pages found on the stairs. When an heir falls or escapes, the next one comes from the family, and every person in that family has a class and genes that change both the rules and the way the character looks.

It grew out of a Java console game that Egecan Aktan wrote while learning the language. The Java version is still in the repository (see [Origin](#origin-the-java-console-game)).

## How it plays

- **Enemy turn.** The enemy throws a combo of one to four attacks. Each attack shows its verb over the enemy as it starts (TAP, HOLD, SWIPE, MASH, WIGGLE, TRACE, REPEAT, DODGE, FLICK). You **parry** (a tap with tight timing) or **dodge** (a swipe with a wider window). What works depends on the attack. There are 14 attack patterns, and the same patterns drive the bosses.
- **Stagger.** Parry a whole combo and the enemy reels. You get free slashes and a three-arrow finisher.
- **Your turn.** A chain of beat markers slides toward a strike line to a drum. You swipe the arrow's direction as each one arrives. A Perfect is a crit. Perfects also fill Focus. When Focus is full, the class ability replaces the chain.
- **Floors.** Floors come in biomes of three. The third floor of a biome ends at its boss. Between fights there are mini-game rooms and den events.
- **Know when to leave.** Gold and gear you carry are banked in full only if you escape at a floor gate. If you fall, a fifth of the gold still goes home (30 to 50% with the Family Vault), and the first item found in a descent always comes home; the rest of the gear stays on the body.
- **Continue your descent.** If the browser tab or the app is closed mid-descent, the Hall offers to continue it from the last safe point (between rooms or at a gate).

The full rules and every number are in [`unity/DESIGN.md`](unity/DESIGN.md).

## What is in it

**The family**
- **Heirs.** Each heir has one of five classes (Knight, Duelist, Brute, Alchemist, Bard), each with its own ability, and up to three genes. Each class's ability is explained where it is used: on the heir's card, in the picker and the first time it is ready in a fight. Buying a class at the Manor brings a cousin of that class home.
- **Genes.** 62 genes in three kinds: gifts (upsides), burdens (they make a run harder and pay extra gold) and quirks (a trade). 16 named combos appear when two genes meet in one heir. Genes show on the character's body.
- **Senses.** Seven genes are senses that stay on for the whole descent and change what the player sees or hears: Tone-Deaf, Night-Blind, Colorblind, Nearsighted, Seasick, Word-Blind (words turn to gibberish) and Topsy-Turvy (the whole game is drawn upside down, and touch is turned to match). The effect covers the Hall, the fights and the menus. Settings, lesson cards, the Codex and the credits are left alone so that nobody gets stuck.
- **The living family.** The house keeps a calendar ("Year 37"). People age, marry, have children and die of old age. The player arranges matches and pays dowries, and picks who goes down from everyone of the blood who is old enough. Each of them has a Power and a Potential score, worked out from thousands of simulated descents: how deep they are likely to go today, and how good they can still become. People who married in can never be sent down. The family tree shows the house one generation to a row, each person with one mark and one short line (heir, can go down, too young, married in, fell, died at home), in three views: LIVING (the default), LINE (the heir's own forebears and children) and ALL, with FIND for a name; it pans, pinches to zoom and has a fit-all view, and stays readable for a house of 200 people. A chronicle lists what the years brought.
- **Family choices.** A match can be made within the house (a cousin of the blood: true-bred genes, but hidden flaws doubled) or with an outsider (new genes). Anyone who has been down can take a younger relative as a pupil: two descents of lessons give a might head start and a technique from the teacher's class, and a teacher who falls cuts them short. Deaths leave marks: a child whose parent or teacher fell has a score to settle with that foe, and one who lost both parents young is raised by the house. The choices show on the card, the tree, the picker and in the chronicle.

**The story**
- **Scenes.** An opening, a short scene where each warden falls for the first time, and two longer ones after the First Keeper and at the true end. They are played by the game's own models in the game's own places, can be skipped, and can be watched again from the Codex.
- **The wardens talk.** Each boss has lines of its own for the walk-in, for a change of phase, for winning and for losing, and says them aloud in English and Turkish. They remember the house: who fell to them last, whose child has come, how often you have met. The dead of the family speak too.
- **The ledger.** 24 pages in the Hexmother's hand turn up one at a time, at milestones, and are kept in order on a Codex shelf. The late ones change what the early ones meant.

**In the den**
- **Enemies.** 48 common enemies across five biomes (the Crypt, the Hex Library, the Ossuary Forge, the Shadow Court and the Deep), the Servant, the One-Hit Monk, and elites with nine extra traits. The Fallen Kin are shades of the family's own dead heirs, drawn from their class and genes.
- **Bosses.** Gatekeeper Gabalio, the Hexmother, the Bone Colossus, the Shade Knight and the First Keeper, plus a secret sixth boss. Bosses change phase and add moves.
- **Rooms and events.** 9 mini-game rooms (Lockpick, Spike Run, Rune Door, Brew, Rat Chase, Temper, Skull Cups, Dart Gallery, Chain Haul), each played with the same inputs as the fights. The rooms and attacks that are played by ear (Chant, Shadow Strike, Temper, Brew, Chain Haul) have distinct sound cues made to carry on a phone speaker and lower the music while they listen. Their cues also show on screen, so they can be won with the sound off; Shadow Strike stays a game for the ear and shows its beats only when the sound is off, the heir is Tone-Deaf or the Visual sound cues switch is on. A muted player is told so and offered a SOUND ON button. 10 den events are choice cards where each choice states its cost and its prize.
- **Gear.** Six slots, 54 base items in five rarities, durability and repair, a shrine and four item packs, all paid for in gold. The first kill of every descent drops an item. Any item can come **shiny** (1 in 40): 15% stronger, wearing 25% slower, worth five times as much, and drawn with a gleam on its card, its sheet and on the heir. Gear carried by an heir who falls stays on the body, and a later heir can find it. The Armory tab manages it.

**Between runs**
- **The Manor.** Eight buildings bought with gold (40,750 gold in all; the first level of each combat building costs 50 to 150; the Forge and the Infirmary go to level 8), five boss heirlooms, eight optional Den Curses, and 27 feats. Gear levels go to +8.
- **The Legacy.** Every deed of the house (a deeper floor, a boss's first fall, a feat, each descent) earns legacy points that are never lost. They buy five boons every later heir is born with: Vigor (health), Edge (attack), Clear Mind (Focus), Brew (stronger potions) and Second Wind (once a descent, a killing blow leaves the heir at half health). Maxing the Manor and the Legacy takes about 140 descents.
- **Boss spoils.** Each boss felled in a descent adds attack for the rest of that descent and heals half the heir's health, so the deep floors stay reachable for a built house. A sworn pact takes the spoils away as its Blight rises.
- **Pact of Damnation.** Once a Bloodline heir has felled the Bone Colossus (the third boss, floor 9), the family can swear 20 optional conditions that make the den crueler, each worth Blight points, for better gold, loot and score.
- **Today.** A daily gift, three deeds drawn from the date, a rule of the day, a 50-rank House Rank, 28-day seasons and a wardrobe of looks. All of it follows the UTC date. Nothing is sold and nothing is lost by skipping days.
- **Modes.** Bloodline, Daily Den (the same heir and den for everyone, no manor), Boss Rush, Gauntlet, Classic (the original rules) and a Training Yard.
- **Boards with other players.** Five boards where your house stands next to everyone else's (house name and score only). While few houses have played, simulated rivals fill the board and are marked as such. Without a network the device's own boards show.
- **Cloud save.** The family is kept online under a house key, with no account: enter the key on another phone or computer and go on from there. If two devices have both played on, the game shows both houses and asks which one to keep. Settings > Online turns the boards and the cloud save off. What is sent, and every check the server makes: [`docs/LEADERBOARDS.md`](docs/LEADERBOARDS.md).

**Teaching and polish**
- **Lessons.** A rule is taught once, the first time it appears, on a short card with a small moving picture.
- **Codex.** A picture book with 27 collapsible sections. Creatures, bosses, genes and gear appear as photos of their 3D models, and an entry stays a dark silhouette until the family has met it.
- **Settings.** Volume of music and effects, Visual sound cues, Reduced motion, Graphics (Auto, High, Light) and (on phones) haptics; a Tips switch that turns the lesson cards off; a Music list that names every track and lets you choose the Hall's music; and Reset all progress, behind three confirmations.
- **Keyboard and controller.** The whole game, menus included, can be played without a mouse. The keys show on screen only while they are in use (Settings > Controls lists them).
- **Keeping a house.** The summary of a run can be saved or shared as a picture. Settings > Save backup writes the whole family as a code that can be pasted on another device. The web game keeps a copy for playing offline and can be installed from the browser.
- **Languages.** English, Turkish, German, Spanish, French, Italian and Portuguese, switchable at any time (see [Languages](#languages)).
- **Also.** A loading screen, a credits roll of about a minute over the 3D Hall (hold to hurry it) with its own song played once, haptics on phones, graphics diagnostics for odd devices (`?gfx=` switches, below), and a developer house (`?dev=1`: everything open and bought, an old tree that shows every family choice, a purse that never runs dry, kept in its own save).

## Engineering

### Two assemblies

The rules and the presentation are separate assemblies.

| Assembly | Folder | What it holds | Size |
| --- | --- | --- | --- |
| `GaliosDen.Core` | `unity/Assets/GaliosDen/Scripts/Core` | Every rule: combat, the 14 attack patterns, the mini-games, heirs and genes, the family, gear, the Manor, the pact, the daily side, the run, the simulator. Plain C# with `noEngineReferences` set, so it cannot touch `UnityEngine`. | 180 files, about 44,000 lines |
| `GaliosDen.Game` | `unity/Assets/GaliosDen/Scripts/Game` | Presentation: the scene, characters, world, UI, sound, input, platform services. It reads the core's events and draws them. | 338 files, about 117,000 lines |

Some consequences:
- A `Challenge` (one attack, one mini-game) runs on its own clock. It takes `PlayerAction`s and returns verdicts, and knows nothing about screens. `Duel` advances only when `Tick(dt)` is called. The same code runs in the game, in tests at any speed, and in the simulator.
- All rules draw from one seeded random source, so a seed and a sequence of inputs replay the same run. Presentation effects, den events and the pact use their own streams, so adding one of them does not change an old seed's fights.
- Every challenge can plan its own solution at a given skill level (`PlanSolution`). The autopilot, the simulator and the balance tests use that plan, so every pattern and mini-game is played by a bot in the tests.
- An enemy is data: a name, an archetype for its model and a chain of traits (`EnemyCatalog`). There is no subclass per enemy.

### Tests

| Suite | Count | Where |
| --- | --- | --- |
| EditMode (NUnit) | 2193 passed | `unity/Assets/GaliosDen/Tests/EditMode`, `Tests/EditModeGame` and `Tests/Platform` |
| PlayMode | 697 passed | `unity/Assets/GaliosDen/Tests/PlayMode` |
| Core rules on plain .NET 8 | 1979 passed | the EditMode suite without the platform tests, compiled against the core by [`unity/CoreTests`](unity/CoreTests) |

These are the counts from the latest full run. The EditMode suite covers rules, formulas, every attack pattern and mini-game, the family and its save migration, gear, the pact, the daily side and balance. The PlayMode suite loads the real scene: the Codex layout (every label checked for overflow at two screen sizes), the Hall and its tabs, the fight views, and an autopilot run. The platform tests cover the phone save file, the safe area on simulated notched screens and the back button.

The core suite needs no Unity licence. CI runs it on every push that touches the core or its tests ([`unity-core.yml`](.github/workflows/unity-core.yml)). To run it yourself:

```bash
dotnet test unity/CoreTests/GaliosDen.Core.Tests.csproj
# or without a local .NET SDK:
docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:8.0 dotnet test unity/CoreTests/GaliosDen.Core.Tests.csproj
```

### Balance is measured

Balance is checked by simulation. `RunSimulator` plays seeded runs with three pilots (Novice, Human, Perfect) that answer every challenge through its own plan, and a bot that decides when to drink, use the ability and leave. `BalanceReport` prints the tables in [`docs/BALANCE.md`](docs/BALANCE.md), and band tests keep the main targets in CI. Examples of targets:

- A human with a new family beats the first boss 45 to 65% of the time (measured 54%).
- A perfect player beats every boss at least 95% of the time (measured 100%).
- Every class goes about as deep as the Knight, within 12%.
- Every gene and combo is run alone against a gene-free heir.
- A daily player's live-side income stays under a cap, checked over 28 simulated days.

The balance report also lists what misses its target. Some gift genes were tuned before gear existed and are still outside their band (see "Known misses" in the report).

### Art and sound made in code

- **Characters and world.** Heroes, enemies, props and rooms are built at runtime from shaped primitives (`CastBuilder`, `HeroModelFactory`, `WorldMeshBuilder`) and animated by spring rigs. Genes, gear and looks are extra shapes on the same model. UI panels, buttons, icons and ornaments are drawn by `UiKit` and `SpriteFactory`.
- **Codex photos.** A hidden camera photographs each 3D model at runtime into an atlas, so the Codex needs no stored images.
- **Sound.** Everything musical is synthesised at startup by `SoundSynth`, built on the Hicaz makam: a plucked-string oud, a darbuka that counts every windup, zils, a ney. The sounds a game is played by are always these, so a cue never changes. Blows, coins, paper and the den's own air are recordings (`SoundPack`: 37 takes of 17 effects and one loop), each set to the loudness of the sound it took over from.
- **What is imported.** Three open-licence fonts (Cinzel, Inter, IM Fell English); seven music tracks, composed by Egecan Aktan; 426 spoken lines and the recorded effects, made with ElevenLabs. Music and voices are fetched when they are first needed. There is no imported picture or model: the app icons are rendered from the game itself.

### The web build

`GaliosDen.Editor.BuildScript.BuildWebGL` builds the player into `docs/play` with gzip compression and a custom page template that holds the loading screen. GitHub Pages serves the `docs` folder of `main` directly, with no workflow, so the build committed on `main` is the one that is live. Music and voices are not part of the first download.

### The servers

Two small Cloudflare Workers, each with its own D1 database, both on the free plan. The game plays the same without them.

| Folder | What it does | What it keeps |
| --- | --- | --- |
| [`backend/cloudflare`](backend/cloudflare) | The boards and the cloud save ([`docs/LEADERBOARDS.md`](docs/LEADERBOARDS.md)) | House names, scores, saved houses. The player's id and house key are kept only as hashes. |
| [`backend/players`](backend/players/README.md) | Counts page opens, players and minutes of the browser version | Daily totals, no ids. `?count=off` leaves a browser out. |

What the game sends is written out in the [privacy page](https://egecan33.github.io/galios-den/privacy.html).

### Languages

The game reads in English, Turkish, German, Spanish, French, Italian and Portuguese, chosen on the naming sheet or under Settings > Language, or with `&lang=tr` in the page address. English stays in the code as the key; each label translates itself when it is drawn, from a PO table per language in `unity/Assets/GaliosDen/Resources/Loc`. A switch is live, even with a sheet open or mid-fight. Tests check that every player-facing string has an entry in every language, that the fonts draw every letter, and that the Hall, the picker and the HUD fit at four phone sizes in each language. How to add a string or a language, the missing report and the glossaries: [`docs/LOCALIZATION.md`](docs/LOCALIZATION.md).

### Limits

- Nothing has been built or run on a real iOS or Android device. The code paths exist (file save, safe area, back button, haptics, app icons, privacy manifest) and are covered by tests; [`docs/MOBILE.md`](docs/MOBILE.md) lists what is still unverified.
- The German, Spanish, French, Italian and Portuguese text has not been reviewed by a native speaker (Turkish has been written and edited to native standard).
- The balance of the gift genes was not redone after gear was added.

## Origin: the Java console game

The project began in March 2023 as a single Java game file of about 390 lines (tag `v1.0-console`), written while learning the language. The `java/` folder holds the rebuilt version: the rules split from the console, tests, seeds, a bot balance simulator, and four bugs from the first version fixed (listed in [`java/README.md`](java/README.md#from-v1-to-v2)). The Unity game took over its rules and its vocabulary (Run, Floor, Encounter, Hero, Enemy, Loot). The shared rules are in [`docs/GAME_RULES.md`](docs/GAME_RULES.md). The Unity edition's combat, family, gear and everything after the base rules go beyond what the Java edition does.

```bash
cd java && ./gradlew -q run     # needs JDK 21 or newer
```

## Repository layout

```text
unity/                          Unity 6000.3.30f1 project
  DESIGN.md                     the design document: rules, tables, decisions
  Assets/GaliosDen/Scripts/Core    engine-free rules and the simulator
  Assets/GaliosDen/Scripts/Game    scene, characters, world, UI, audio, platform
  Assets/GaliosDen/Scripts/Editor  project setup, WebGL and mobile builds, art galleries
  Assets/GaliosDen/Tests           EditMode, PlayMode and Platform tests
  CoreTests/                    .NET project that runs the core and its EditMode tests
java/                           the original console game, rebuilt (Gradle, JUnit 5, JaCoCo)
backend/cloudflare/             the server of the online boards and the cloud save
backend/players/                the server that counts players of the browser version
docs/index.html, docs/site/     the game's own page and its pictures
docs/play/                      the WebGL build that GitHub Pages serves
docs/trailer/                   the trailer page (videos in docs/media/)
docs/GAME_RULES.md              the shared base rules
docs/BALANCE.md                 balance report from simulated runs
docs/MOBILE.md                  iOS and Android: what is ready, what is not, store forms
docs/LEADERBOARDS.md            the online boards and the cloud save: what is sent, checks, client
docs/LOCALIZATION.md            how to add a string or a language; glossaries in docs/localization/
docs/design/                    the art rules and design notes the project started from
docs/GALLERY.md                 screenshots, renders and concept art
docs/media, docs/gallery        images used by the README and the gallery
docs/privacy.html               privacy policy (English and Turkish)
docs/store/                     store listing drafts, icons and the feature graphic
tools/                          mobile builds, the test of the offline copy, a film strip of a scene
.github/workflows/              CI for the Java edition and the core tests
```

## Open it in Unity

1. Install Unity **6000.3.30f1** with Unity Hub.
2. Open the `unity/` folder as a project.
3. Open `Assets/GaliosDen/Scenes/Main.unity` and press Play. The scene is nearly empty: `GameBootstrap` builds the world and the interface in code when it starts. To build the web version from the command line (this also re-runs `ProjectSetup`, which regenerates the materials, the art asset and the player settings):

```bash
Unity -batchmode -nographics -quit -projectPath unity -executeMethod GaliosDen.Editor.BuildScript.BuildWebGL
```

To serve the committed build locally:

```bash
python3 -m http.server 8140 --bind 127.0.0.1 --directory docs/play    # then open http://localhost:8140
```

Run the Unity tests (editor closed):

```bash
Unity -batchmode -projectPath unity -runTests -testPlatform EditMode -testResults edit.xml
Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode -testResults play.xml
```

Useful URL options on the web build: `?fresh` (ignore saved progress), `&naming=0` (skip the house-naming sheet), `&seed=7`, `&autopilot=perfect|human|novice`, `&speed=2`, `&lab=1&pick=Sigil` (play one attack pattern or mini-game alone), `&genes=Colorblind`, `&event=TitheBowl`, `&muted=1` (start with the sound off), `&gfx=info` (a line of graphics facts over the screen; `noadd`, `noinst`, `noaa`, `nofog`, `nopost`, `dpr1` and `safe` switch suspects off one by one). The full list is in [`unity/README.md`](unity/README.md) and `WebBridge.cs`.

## License

All rights reserved. © 2026 Egecan Aktan. The source is public to read and the game is free to play, but no part of it may be copied, reused or redistributed without written permission. See [LICENSE](LICENSE).
