# Galio's Den: Java edition

The console edition of Galio's Den, rebuilt as a layered, tested Gradle project. It implements the shared rules and the turn-based console combat from [`docs/GAME_RULES.md`](../docs/GAME_RULES.md). A Unity edition with the same domain vocabulary lives in [`unity/`](../unity).

Fight through floors of five encounters, drink potions, run when you must, and decide after every floor whether to descend or escape with your gold. Every third floor ends with Gatekeeper Galio, who does not let you run. Fall, and the gold is lost: no loot for whom does not exist.

## Run it

You need JDK 21 or newer. The Gradle wrapper downloads Gradle itself.

```bash
cd java
./gradlew -q run                              # play (a random seed is printed so you can replay it)
./gradlew -q run --args='--seed 7'            # play a reproducible den
./gradlew -q run --args='--simulate 500'      # bots play 500 seeded runs each; prints a balance report
./gradlew test                                # run the tests
./gradlew build                               # compile, test, and write the coverage report
```

`-q` hides Gradle's progress lines. The coverage report lands in `build/reports/jacoco/test/html/index.html`.

The same seed and the same inputs always replay the same game, so a run can be scripted:

```bash
printf '1\n1\n1\n1\n1\n1\n1\n2\n' | ./gradlew -q run --args='--seed 7'
```

`--simulate` starts at seed 1, or at `--seed` if given. The report for seeds 1-500:

```text
Galio's Den balance report: 500 seeded runs per bot (seeds 1-500)

bot               escaped   fallen  mean banked gold  mean depth  best banked
cautious            95.4%     4.6%             159.8        9.93         1060
weighted-random     11.2%    88.8%               4.6        5.68          130
```

A careful player almost always gets out, but usually after floor 1 or 2: the cautious bot rarely finds a Galio floor worth the risk. A careless one almost never banks anything.

## Design

The rules know nothing about the console. They ask a `Player` for choices and report what happened to a `GameView` as immutable `GameEvent` records. All randomness goes through one `Dice`.

| Package | Contents |
| --- | --- |
| `random` | `Dice` (the single source of randomness), `SeededDice`, `Range` |
| `domain` | `Balance` (every formula from the rules), `Hero`, the sealed `Enemy` hierarchy, `EnemyCatalog` (roster and encounter odds), `Potion`, `Loot` |
| `game` | `Session`, `Run`, `Floor`, `Encounter`, the `Player` and `GameView` ports, `GameEvent`, outcomes and snapshots |
| `console` | `ConsolePlayer` (numbered menus over a `Scanner`) and `ConsoleView` (the transcript and the original flavour text) |
| `bot` | `CautiousBot`, `WeightedRandomBot`, `Simulator` |

```mermaid
classDiagram
    direction LR

    class Main
    class Session {
        +play() Summary
    }
    class Run {
        +play() RunResult
    }
    class Encounter {
        +resolve() EncounterOutcome
    }
    class Floor {
        <<record>>
        +hasBoss() boolean
        +isBossEncounter(int) boolean
    }
    class Player {
        <<interface>>
        +chooseAction(CombatSnapshot) CombatAction
        +chooseAfterFloor(FloorSnapshot) FloorChoice
    }
    class GameView {
        <<interface>>
        +show(GameEvent)
    }
    class GameEvent {
        <<sealed>>
    }
    class Dice {
        <<interface>>
        +roll(int, int) int
        +chance(int) boolean
    }
    class Balance {
        <<utility>>
    }
    class Hero {
        +strike(int) Strike
        +drink(Potion, int) DrinkResult
    }
    class Enemy {
        <<sealed>>
        +rollAttack(Dice) int
        +isBoss() boolean
    }
    class BotPlayer {
        <<sealed>>
    }

    Main --> Session : play
    Main --> Simulator : simulate
    Session --> Run : one per run
    Run --> Floor
    Run --> EnemyCatalog
    Run --> Encounter : one per enemy
    Run --> Hero
    Encounter --> Enemy
    Encounter --> Player : asks
    Encounter --> GameView : reports
    GameView ..> GameEvent
    EnemyCatalog --> Dice
    EnemyCatalog ..> Enemy : spawns
    Run --> Dice
    Hero ..> Balance
    EnemyCatalog ..> Balance

    Enemy <|-- CommonEnemy
    Enemy <|-- GoldRat
    Enemy <|-- ServantOfGalio
    Enemy <|-- OneHitMonk
    Enemy <|-- GatekeeperGalio

    Dice <|.. SeededDice
    Player <|.. ConsolePlayer
    Player <|-- BotPlayer
    BotPlayer <|.. CautiousBot
    BotPlayer <|.. WeightedRandomBot
    GameView <|.. ConsoleView
    Simulator --> Run
```

A few choices worth knowing:

- **One `Balance` class** holds every number and formula from the rules, so balancing the game never means hunting through combat code.
- **Events, not prints.** `Encounter` and `Run` emit records such as `Exchanged`, `EnemyDefeated` and `RunEnded`. `ConsoleView` renders them with an exhaustive `switch` over the sealed `GameEvent`; the simulator uses a silent view; tests record them.
- **Refusals are rules.** Drinking at full HP, running from Galio and begging a Common enemy are refused by the rules themselves, not hidden by the menu. A refused action costs nothing and the player chooses again.
- **Bots are strategies, not AI.** `CautiousBot` follows rules of thumb (heal or leave before a lethal hit, save rage for Galio, only descend with HP in reserve). `WeightedRandomBot` picks actions at random with fixed weights; it is the honest remainder of v1's `LearningAI`. Each bot gets its own seeded random stream, so its choices never shift the game's dice.

## Tests

JUnit 5, all deterministic: seeded dice or a `ScriptedDice` test double that also checks every scripted value lies inside the range the rules ask for. They cover the formulas in `Balance`, potion rules (heal cap, refusal at full HP, rage doubling and charge use), Servant stacking on Galio's HP and its reset, floor and boss scheduling, run outcomes (Fallen loses the gold, Escaped banks it, mercy or death on Beg), the console menus and transcript text, the bots and the simulator. `GameEndToEndTest` plays whole games through `Main` with scripted input on seed 7 and checks the transcript.

## From v1 to v2

v1 (git tag `v1.0-console`) was one 390-line `main` with labelled loops, plus an unconnected `LearningAI` helper. v2 splits it into the layers above, adds tests and seeds, and implements the written rules. Bugs fixed on the way:

- **Servant bug.** `galioHealth = +75` set Galio's HP to 75 instead of adding 75. Each Servant met now adds 75 HP to the next Galio.
- **Zero-damage rolls.** `rand.nextInt(max)` could roll 0 for the hero and for enemies. Every roll is now an inclusive range with a real minimum.
- **Unscaled attack.** The hero's maximum attack was computed once, before the first fight, so it never grew. It now scales with depth.
- **`LearningAI` cold start.** With no recorded choices it called `nextInt(0)` and crashed. Its idea survives as `WeightedRandomBot`, whose weights are fixed and never zero.

Game created by: Egecan Aktan
