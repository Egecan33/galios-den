package io.github.egecan33.galiosden;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.OptionalInt;
import java.util.OptionalLong;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

class CliOptionsTest {

    @Test
    void noArgumentsMeansAFreshInteractiveGame() {
        assertEquals(new CliOptions(OptionalLong.empty(), OptionalInt.empty(), false), CliOptions.parse());
    }

    @Test
    void readsSeedAndSimulateInAnyOrder() {
        CliOptions expected = new CliOptions(OptionalLong.of(7), OptionalInt.of(500), false);
        assertEquals(expected, CliOptions.parse("--seed", "7", "--simulate", "500"));
        assertEquals(expected, CliOptions.parse("--simulate", "500", "--seed", "7"));
        assertEquals(OptionalLong.of(-3), CliOptions.parse("--seed", "-3").seed());
    }

    @Test
    void helpFlag() {
        assertTrue(CliOptions.parse("--help").help());
        assertTrue(CliOptions.parse("-h").help());
        assertFalse(CliOptions.parse("--seed", "1").help());
    }

    @ParameterizedTest
    @ValueSource(strings = {"--seed", "--seed x", "--simulate", "--simulate 0", "--simulate -5", "--simulate many", "--fast", "7"})
    void rejectsBadArguments(String line) {
        assertThrows(IllegalArgumentException.class, () -> CliOptions.parse(line.split(" ")));
    }
}
