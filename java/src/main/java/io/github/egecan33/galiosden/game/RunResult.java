package io.github.egecan33.galiosden.game;

import java.util.Objects;

/**
 * The end state of a run.
 *
 * @param gold  gold the hero carried when the run ended
 * @param depth encounters started in the run
 * @param floor floor the run ended on
 */
public record RunResult(RunOutcome outcome, int gold, int depth, int floor) {

    public RunResult {
        Objects.requireNonNull(outcome);
    }

    /** The score: carried gold if the hero escaped, nothing if the hero fell. */
    public int bankedGold() {
        return outcome == RunOutcome.ESCAPED ? gold : 0;
    }
}
