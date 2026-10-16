# Galio's Den

A Java console dungeon game by Egecan Aktan. Random enemy encounters, attack rolls, health potions, retreat choices and boss fights make a compact project for practicing state, loops and interactive control flow.

## Play locally

Install a Java Development Kit and run these commands from the repository root:

```bash
mkdir -p build
javac -d build gameCode.java LearningAI.java
java -cp build gameCode
```

Follow the numbered console prompts to attack, drink a potion or attempt to run. After surviving an encounter, choose whether to continue or exit. Encounters and combat rolls use `java.util.Random`, so runs are nondeterministic.

## Source map

- `gameCode.java`: playable game entry point and combat/event handling.
- `LearningAI.java`: separate experimental choice-frequency helper with file persistence. It is **not integrated** into the game entry point and should not be presented as a trained game-playing agent. With no recorded choices, its sampling path can fail because the frequency total is zero.

## Validation and next steps

Both Java files compiled successfully with the locally installed JDK. Interactive gameplay was not exercised. There is no full gameplay regression suite or verified game-balance benchmark. Follow-up work includes separating combat rules from console I/O, seedable randomness, weighted boss scoring and the unfinished helper's cold-start behavior. No project-wide license is declared.
