package io.github.egecan33.galiosden;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.MainTest.Invocation;
import java.util.stream.Collectors;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * Whole games through the real entry point: CLI flags, console player, console view, seeded dice.
 * java.util.Random is specified by the JDK, so seed 7 plays the same den everywhere.
 */
class GameEndToEndTest {

    /** A careful player on seed 7: one typo, two floors, escape with the gold, then leave. */
    private static final String CAREFUL_SEED_7 = lines(
            "hello",                                                    // not a number: re-prompted
            "1", "1", "1", "1", "1", "1", "2", "1", "1", "2",           // floor 1: attack, heal when low
            "1", "1", "2", "1", "1", "1", "1", "2", "1",
            "1",                                                        // descend to floor 2
            "1", "2", "1", "1", "1", "1", "1", "2", "1", "1", "1",      // floor 2
            "4", "4", "4",                                              // out of potions: run
            "2",                                                        // escape and bank the gold
            "2");                                                       // leave for good

    private static String lines(String... inputs) {
        return Stream.of(inputs).collect(Collectors.joining("\n", "", "\n"));
    }

    @Test
    void carefulPlayEscapesAndBanksTheGold() {
        Invocation game = MainTest.invoke(CAREFUL_SEED_7, "--seed", "7");
        String transcript = game.out();

        assertEquals(0, game.status());
        assertTrue(transcript.startsWith("Seed 7"), transcript);
        assertTrue(transcript.contains("How to play"));
        assertEquals(1, transcript.split("Invalid choice", -1).length - 1);
        assertTrue(transcript.contains("Floor 1 cleared. You carry 50 gold and have 45/100 HP."), transcript);
        assertTrue(transcript.contains("You are not worthy of Galio's presence. He grows stronger."));
        assertTrue(transcript.contains("You defeated the Gold Rat! +60 gold (run total: 130)"));
        assertTrue(transcript.contains("You ran away from the Raging Warrior!"));
        assertTrue(transcript.contains("1. Descend to floor 3, where Gatekeeper Galio waits"));
        assertTrue(transcript.contains("You escaped the den with 130 gold after 10 encounters. It is banked."));
        assertTrue(transcript.contains("Best banked score: 130"));
        assertTrue(transcript.strip().endsWith("Game created by: Egecan Aktan"), transcript);
        assertFalse(transcript.contains("Input closed"));
    }

    @Test
    void recklessPlayFallsAndLosesTheGold() {
        String attackOnly = lines("1", "1", "1", "1", "1", "1", "1", "2");
        Invocation game = MainTest.invoke(attackOnly, "--seed", "7");
        String transcript = game.out();

        assertTrue(transcript.contains("You don't exist anymore."), transcript);
        assertTrue(transcript.contains("You fell on floor 1 after 3 encounters."));
        assertTrue(transcript.contains("No loot for whom does not exist. (20 gold lost)"));
        assertTrue(transcript.contains("Best banked score: 0"));
        assertTrue(transcript.strip().endsWith("Game created by: Egecan Aktan"));
    }

    @Test
    void theSameSeedAndInputReplayTheSameTranscript() {
        assertEquals(MainTest.invoke(CAREFUL_SEED_7, "--seed", "7").out(), MainTest.invoke(CAREFUL_SEED_7, "--seed", "7").out());
    }
}
