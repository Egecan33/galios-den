# Galio's Den

[![Java edition](https://github.com/Egecan33/Galio-s-Den/actions/workflows/java.yml/badge.svg)](https://github.com/Egecan33/Galio-s-Den/actions/workflows/java.yml)
[![Unity core](https://github.com/Egecan33/Galio-s-Den/actions/workflows/unity-core.yml/badge.svg)](https://github.com/Egecan33/Galio-s-Den/actions/workflows/unity-core.yml)

A dungeon game by Egecan Aktan, in two editions that share one set of rules: descend floor by floor, fight what you meet, and decide when to leave with your gold. Every third floor ends at a boss. Fall, and the gold is lost: no loot for whom does not exist.

<img src="docs/media/fight.jpg" alt="The Unity edition: a Raging Warrior winds up while the ring closes" width="320"> <img src="docs/gallery/galio-fight-phase1.jpg" alt="Bloodline: the heir faces Gatekeeper Galio" width="320">

Renders of the Bloodline expansion (Galio, heirs and genes, enemies, biomes, the Hall) are in the [gallery](docs/GALLERY.md).

| Edition | What it is | Start here |
| --- | --- | --- |
| [Unity](unity) | One-tap hypercasual remake for WebGL and mobile. A timing duel against 34 characters, each with its own fighting style, four rotating bosses, procedural art and synthesised Hicaz music. | [`unity/README.md`](unity/README.md) |
| [Java](java) | The original console game rebuilt as a layered, tested Gradle project. Turn-based menus, seeded replays and a bot balance simulator. | [`java/README.md`](java/README.md) |

Both editions implement [`docs/GAME_RULES.md`](docs/GAME_RULES.md) and use the same domain vocabulary (Run, Floor, Encounter, Hero, Enemy, Loot, Balance). A class in one edition has a counterpart in the other. Every random roll goes through one seeded source, so a seed and an input sequence replay the same game in either edition.

## Quick start

```bash
# Unity edition, prebuilt for the web
python3 -m http.server 8140 --bind 127.0.0.1 --directory docs/play   # then open http://localhost:8140

# Java edition (JDK 21+)
cd java && ./gradlew -q run
```

## Repository

```text
docs/GAME_RULES.md   shared rules, formulas and rosters
docs/GALLERY.md      renders of the Bloodline expansion
docs/BALANCE.md      balance report from simulated runs
docs/play/           Unity WebGL build
java/                console edition (Gradle, JUnit 5, JaCoCo)
unity/               Unity 2022.3 project; Core rules are engine-free C#
unity/CoreTests/     .NET project that runs the Unity rules tests in CI
```

## History

- **v1** (tag `v1.0-console`): one 390-line Java `main` with labelled loops, written while learning the language.
- **v2, Java**: the same game split into rules, console I/O and bots, with tests, seeds and four bugs fixed. See [From v1 to v2](java/README.md#from-v1-to-v2).
- **v2, Unity**: the rules ported to engine-free C#, and the menu turned into a timing duel built for one thumb.

The original roster included a few third-party characters and one slur. They were removed or renamed; One Punch Man became the One-Hit Monk.

## License

[MIT](LICENSE)
