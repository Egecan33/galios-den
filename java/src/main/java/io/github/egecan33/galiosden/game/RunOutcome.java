package io.github.egecan33.galiosden.game;

/** How a run ended. */
public enum RunOutcome {
    /** Left the den (after a floor, or by Galio's mercy). The run's gold is banked. */
    ESCAPED,
    /** HP reached 0. The run's gold is lost: no loot for whom does not exist. */
    FALLEN
}
