package io.github.egecan33.galiosden.game;

/**
 * Whoever makes the choices: a human at the console or a bot. The rules ask, the player answers;
 * the player never touches game state directly.
 */
public interface Player {

    /** Called once before the first run of a session. */
    default void sessionStarted() {
    }

    CombatAction chooseAction(CombatSnapshot snapshot);

    FloorChoice chooseAfterFloor(FloorSnapshot snapshot);

    /** Asked after every run. Bots stop after one run by default. */
    default boolean playAgain(RunResult last, int bestBanked) {
        return false;
    }
}
