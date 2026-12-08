package io.github.egecan33.galiosden;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.nio.charset.StandardCharsets;
import org.junit.jupiter.api.Test;

class MainTest {

    /** Output and exit status of one invocation of the program. */
    record Invocation(int status, String out, String err) {
    }

    static Invocation invoke(String input, String... args) {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        ByteArrayOutputStream err = new ByteArrayOutputStream();
        int status = Main.run(args,
                new ByteArrayInputStream(input.getBytes(StandardCharsets.UTF_8)),
                new PrintStream(out, true, StandardCharsets.UTF_8),
                new PrintStream(err, true, StandardCharsets.UTF_8));
        return new Invocation(status, out.toString(StandardCharsets.UTF_8), err.toString(StandardCharsets.UTF_8));
    }

    @Test
    void helpPrintsUsage() {
        Invocation result = invoke("", "--help");
        assertEquals(0, result.status());
        assertTrue(result.out().contains("--simulate <runs>"));
    }

    @Test
    void badArgumentsExitWithUsage() {
        Invocation result = invoke("", "--simulate", "zero");
        assertEquals(2, result.status());
        assertTrue(result.err().contains("Usage"));
    }

    @Test
    void simulatePrintsAReproducibleReport() {
        Invocation first = invoke("", "--simulate", "40", "--seed", "3");
        assertEquals(0, first.status());
        assertTrue(first.out().contains("40 seeded runs per bot (seeds 3-42)"), first.out());
        assertTrue(first.out().contains("cautious"));
        assertTrue(first.out().contains("weighted-random"));
        assertEquals(first.out(), invoke("", "--simulate", "40", "--seed", "3").out());
    }

    @Test
    void closingInputQuitsCleanly() {
        Invocation result = invoke("1\n", "--seed", "7");
        assertEquals(0, result.status());
        assertTrue(result.out().contains("Input closed"), result.out());
    }

    @Test
    void printsTheSeedSoARunCanBeReplayed() {
        Invocation result = invoke("", "--seed", "123");
        assertTrue(result.out().startsWith("Seed 123"), result.out());
    }
}
