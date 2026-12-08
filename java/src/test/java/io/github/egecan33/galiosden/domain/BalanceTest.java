package io.github.egecan33.galiosden.domain;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.random.Range;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

class BalanceTest {

    @Test
    void heroStartsWithTheTableStats() {
        assertEquals(100, Balance.HERO_MAX_HP);
        assertEquals(3, Balance.STARTING_HEALTH_POTIONS);
        assertEquals(0, Balance.STARTING_RAGE_POTIONS);
        assertEquals(5, Balance.ENCOUNTERS_PER_FLOOR);
    }

    @ParameterizedTest(name = "depth {0} -> attack [8, {1}]")
    @CsvSource({"1, 42", "2, 42", "3, 43", "5, 43", "6, 44", "30, 52"})
    void heroAttackGrowsEveryThirdDepth(int depth, int max) {
        assertEquals(new Range(8, max), Balance.heroAttack(depth));
    }

    @ParameterizedTest(name = "depth {0} -> heals {1}")
    @CsvSource({"1, 40", "2, 40", "3, 59", "6, 78", "9, 97"})
    void healthPotionHealsMoreDeeperDown(int depth, int heal) {
        assertEquals(heal, Balance.healAmount(depth));
    }

    @Test
    void commonEnemyRangesScaleWithDepth() {
        assertEquals(new Range(21, 84), Balance.commonHp(1));
        assertEquals(new Range(6, 27), Balance.commonAttack(1));
        assertEquals(new Range(30, 102), Balance.commonHp(10));
        assertEquals(new Range(6, 36), Balance.commonAttack(10));
    }

    @ParameterizedTest(name = "floor {0} -> monk hits {1}")
    @CsvSource({"1, 20", "2, 45", "3, 80", "4, 125"})
    void monkCounterIsFiveTimesFloorPlusOneSquared(int floor, int damage) {
        assertEquals(damage, Balance.monkAttack(floor));
        assertEquals(1, Balance.MONK_HP);
    }

    @Test
    void galioHpAddsSeventyFivePerServantInsteadOfSettingIt() {
        assertEquals(260, Balance.galioHp(15, 0));
        assertEquals(335, Balance.galioHp(15, 1));
        assertEquals(410, Balance.galioHp(15, 2));
        // The v1 bug `galioHealth = +75` set the HP to exactly 75 instead of adding 75.
        assertEquals(Balance.galioHp(15, 0) + 75, Balance.galioHp(15, 1));
        assertNotEquals(75, Balance.galioHp(15, 1));
        assertEquals(new Range(10, 53), Balance.galioAttack(15));
    }

    @ParameterizedTest(name = "{0} on floor {1} drops {2} gold")
    @CsvSource({
        "COMMON, 1, 10", "COMMON, 2, 20",
        "GOLD_RAT, 1, 30", "GOLD_RAT, 2, 60",
        "SERVANT_OF_GALIO, 2, 20",
        "ONE_HIT_MONK, 2, 100",
        "GATEKEEPER_GALIO, 3, 450", "GATEKEEPER_GALIO, 6, 900"
    })
    void goldOnKillIsKindTimesFloor(EnemyKind kind, int floor, int gold) {
        assertEquals(gold, Balance.goldOnKill(kind, floor));
    }

    @ParameterizedTest(name = "depth {0} -> health drop {1}%")
    @CsvSource({"1, 47", "3, 45", "6, 43", "54, 11", "57, 10", "60, 10", "300, 10"})
    void healthPotionDropChanceShrinksButNeverBelowTen(int depth, int percent) {
        assertEquals(percent, Balance.healthPotionDropPercent(depth));
        assertEquals(12, Balance.RAGE_POTION_DROP_PERCENT);
    }

    @Test
    void everyThirdFloorEndsWithTheBoss() {
        assertFalse(Balance.isBossFloor(1));
        assertFalse(Balance.isBossFloor(2));
        assertTrue(Balance.isBossFloor(3));
        assertFalse(Balance.isBossFloor(4));
        assertTrue(Balance.isBossFloor(6));
        assertTrue(Balance.isBossFloor(9));
    }

    @Test
    void rageAndEncounterOddsMatchTheRules() {
        assertEquals(3, Balance.RAGE_CHARGES_PER_POTION);
        assertEquals(2, Balance.RAGE_DAMAGE_MULTIPLIER);
        assertEquals(8, Balance.MONK_PERCENT);
        assertEquals(10, Balance.SERVANT_PERCENT);
        assertEquals(50, Balance.MERCY_PERCENT);
    }
}
