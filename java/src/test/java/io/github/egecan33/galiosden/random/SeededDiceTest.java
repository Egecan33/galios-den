package io.github.egecan33.galiosden.random;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

class SeededDiceTest {

    @Test
    void sameSeedReplaysTheSameSequence() {
        Dice a = new SeededDice(7);
        Dice b = new SeededDice(7);
        List<Integer> first = IntStream.range(0, 50).mapToObj(i -> a.roll(1, 100)).toList();
        List<Integer> second = IntStream.range(0, 50).mapToObj(i -> b.roll(1, 100)).toList();
        assertEquals(first, second);
    }

    @Test
    void differentSeedsDiverge() {
        Dice a = new SeededDice(1);
        Dice b = new SeededDice(2);
        List<Integer> first = IntStream.range(0, 20).mapToObj(i -> a.roll(1, 1000)).toList();
        List<Integer> second = IntStream.range(0, 20).mapToObj(i -> b.roll(1, 1000)).toList();
        assertNotEquals(first, second);
    }

    @Test
    void rollIsInclusiveOnBothEnds() {
        Dice dice = new SeededDice(42);
        Set<Integer> seen = new HashSet<>();
        for (int i = 0; i < 2_000; i++) {
            int value = dice.roll(8, 12);
            assertTrue(value >= 8 && value <= 12, "out of range: " + value);
            seen.add(value);
        }
        assertEquals(Set.of(8, 9, 10, 11, 12), seen);
    }

    @Test
    void chanceRespectsTheExtremes() {
        Dice dice = new SeededDice(3);
        for (int i = 0; i < 500; i++) {
            assertFalse(dice.chance(0));
            assertTrue(dice.chance(100));
        }
    }

    @Test
    void pickReturnsAnElementOfTheList() {
        Dice dice = new SeededDice(5);
        List<String> options = List.of("a", "b", "c");
        for (int i = 0; i < 100; i++) {
            assertTrue(options.contains(dice.pick(options)));
        }
    }

    @Test
    void rangeRejectsInvertedBounds() {
        assertThrows(IllegalArgumentException.class, () -> new Range(5, 4));
        Range range = new Range(8, 42);
        assertTrue(range.contains(8));
        assertTrue(range.contains(42));
        assertFalse(range.contains(43));
        assertEquals("8-42", range.toString());
    }
}
