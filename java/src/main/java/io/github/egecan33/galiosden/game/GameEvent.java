package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.domain.Loot;
import io.github.egecan33.galiosden.domain.Refusal;
import io.github.egecan33.galiosden.domain.Strike;

/** Immutable facts the rules report to a {@link GameView}, in the order they happen. */
public sealed interface GameEvent {

    record SessionStarted() implements GameEvent {
    }

    record RunStarted(HeroStatus hero) implements GameEvent {
    }

    record FloorEntered(int floor, boolean bossFloor) implements GameEvent {
    }

    record EncounterStarted(Progress progress, EnemyStatus enemy) implements GameEvent {
    }

    /** A Servant of Galio was met; {@code servantsMet} counts them since the last Galio. */
    record GalioEmpowered(int servantsMet) implements GameEvent {
    }

    record TurnStarted(HeroStatus hero, EnemyStatus enemy) implements GameEvent {
    }

    /** One attack: the hero's strike and the enemy's simultaneous retaliation. */
    record Exchanged(Strike strike, int damageTaken, HeroStatus hero, EnemyStatus enemy) implements GameEvent {
    }

    record HealthPotionDrunk(int restored, HeroStatus hero) implements GameEvent {
    }

    record RagePotionDrunk(HeroStatus hero) implements GameEvent {
    }

    record ActionRefused(Refusal reason, EnemyStatus enemy) implements GameEvent {
    }

    record Fled(EnemyStatus enemy) implements GameEvent {
    }

    record BegAnswered(boolean mercy) implements GameEvent {
    }

    record HeroSlain(EnemyStatus killer) implements GameEvent {
    }

    record EnemyDefeated(EnemyStatus enemy, int gold, int runGold, HeroStatus hero) implements GameEvent {
    }

    record LootFound(EnemyStatus enemy, Loot loot, HeroStatus hero) implements GameEvent {
    }

    record FloorCleared(int floor, int runGold, HeroStatus hero) implements GameEvent {
    }

    record Descended(int floor, boolean afterGalio) implements GameEvent {
    }

    record RunEnded(RunResult result, int bestBanked) implements GameEvent {
    }

    record SessionEnded(int runsPlayed, int bestBanked) implements GameEvent {
    }
}
