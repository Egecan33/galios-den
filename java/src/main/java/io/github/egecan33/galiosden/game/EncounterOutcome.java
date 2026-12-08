package io.github.egecan33.galiosden.game;

/** How a single encounter ended. */
public enum EncounterOutcome {
    /** The enemy died and the hero survived the exchange. */
    WON,
    /** The hero ran: no gold, no loot, but the encounter counts toward the floor. */
    FLED,
    /** The hero's HP reached 0, in combat or by Galio's refusal. */
    FELL,
    /** Galio granted mercy: the hero leaves the den with the run's gold. */
    SPARED
}
