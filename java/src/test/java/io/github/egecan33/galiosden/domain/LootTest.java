package io.github.egecan33.galiosden.domain;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.random.ScriptedDice;
import org.junit.jupiter.api.Test;

class LootTest {

    @Test
    void bothDropsAreRolledIndependently() {
        // depth 1: health drops on a d100 roll <= 47, rage on <= 12
        assertEquals(new Loot(1, 1), Loot.roll(new ScriptedDice(47, 12), 1));
        assertEquals(new Loot(0, 1), Loot.roll(new ScriptedDice(48, 1), 1));
        assertEquals(new Loot(1, 0), Loot.roll(new ScriptedDice(1, 13), 1));
        assertEquals(Loot.NONE, Loot.roll(new ScriptedDice(100, 100), 1));
    }

    @Test
    void healthDropChanceFollowsDepth() {
        // depth 9: 47 - 2 * 3 = 41 percent
        assertEquals(new Loot(1, 0), Loot.roll(new ScriptedDice(41, 50), 9));
        assertEquals(Loot.NONE, Loot.roll(new ScriptedDice(42, 50), 9));
    }

    @Test
    void emptinessIsReported() {
        assertTrue(Loot.NONE.isEmpty());
        assertFalse(new Loot(0, 1).isEmpty());
    }
}
