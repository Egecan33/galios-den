package io.github.egecan33.galiosden.domain;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.random.Range;
import io.github.egecan33.galiosden.random.ScriptedDice;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.EnumMap;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import org.junit.jupiter.api.Test;

class EnemyCatalogTest {

    @Test
    void rosterIsTheCuratedTwentyEightAcrossEightArchetypes() {
        var roster = EnemyCatalog.COMMON_ROSTER;
        assertEquals(28, roster.size());
        assertEquals(28, roster.stream().map(RosterEntry::name).distinct().count());
        assertEquals(Set.of(Archetype.values()), roster.stream().map(RosterEntry::archetype).collect(Collectors.toSet()));
        var goldRats = roster.stream().filter(e -> e.kind() == EnemyKind.GOLD_RAT).toList();
        assertEquals(1, goldRats.size());
        assertEquals(new RosterEntry("Gold Rat", Archetype.RAT, EnemyKind.GOLD_RAT), goldRats.getFirst());
    }

    @Test
    void floorOneOnlySpawnsCommonEnemies() {
        EnemyCatalog catalog = new EnemyCatalog(new SeededDice(11));
        for (int depth = 1; depth <= 5; depth++) {
            for (int i = 0; i < 400; i++) {
                Enemy enemy = catalog.regular(1, depth);
                assertTrue(enemy.kind() == EnemyKind.COMMON || enemy.kind() == EnemyKind.GOLD_RAT, enemy.name());
                assertTrue(Balance.commonHp(depth).contains(enemy.maxHp()));
                assertEquals(Balance.commonAttack(depth), enemy.attackRange());
            }
        }
    }

    @Test
    void floorOneDoesNotRollForSpecialEnemies() {
        // Only two dice calls: roster pick and HP. A d100 kind roll would exhaust the script.
        ScriptedDice dice = new ScriptedDice(0, 50);
        Enemy enemy = new EnemyCatalog(dice).regular(1, 1);
        assertEquals("Skeletons", enemy.name());
        assertEquals(50, enemy.hp());
        assertEquals(0, dice.remaining());
    }

    @Test
    void fromFloorTwoTheKindRollPicksMonkThenServantThenCommon() {
        assertInstanceOf(OneHitMonk.class, new EnemyCatalog(new ScriptedDice(1)).regular(2, 6));
        assertInstanceOf(OneHitMonk.class, new EnemyCatalog(new ScriptedDice(8)).regular(2, 6));
        assertInstanceOf(ServantOfGalio.class, new EnemyCatalog(new ScriptedDice(9, 40)).regular(2, 6));
        assertInstanceOf(ServantOfGalio.class, new EnemyCatalog(new ScriptedDice(18, 40)).regular(2, 6));
        Enemy common = new EnemyCatalog(new ScriptedDice(19, 0, 40)).regular(2, 6);
        assertInstanceOf(CommonEnemy.class, common);
    }

    @Test
    void floorTwoOddsAreRoughlyEightAndTenPercent() {
        EnemyCatalog catalog = new EnemyCatalog(new SeededDice(2024));
        Map<EnemyKind, Integer> counts = new EnumMap<>(EnemyKind.class);
        int spawns = 20_000;
        for (int i = 0; i < spawns; i++) {
            counts.merge(catalog.regular(2, 7).kind(), 1, Integer::sum);
        }
        double monk = counts.getOrDefault(EnemyKind.ONE_HIT_MONK, 0) * 100.0 / spawns;
        double servant = counts.getOrDefault(EnemyKind.SERVANT_OF_GALIO, 0) * 100.0 / spawns;
        assertEquals(8.0, monk, 1.0);
        assertEquals(10.0, servant, 1.0);
        assertFalse(counts.containsKey(EnemyKind.GATEKEEPER_GALIO));
    }

    @Test
    void servantUsesCommonStats() {
        Enemy servant = new EnemyCatalog(new ScriptedDice(10, 55)).regular(4, 20);
        assertEquals(EnemyKind.SERVANT_OF_GALIO, servant.kind());
        assertEquals(55, servant.hp());
        assertEquals(new Range(40, 122), Balance.commonHp(20));
        assertEquals(Balance.commonAttack(20), servant.attackRange());
        assertEquals(40, servant.goldOnKill(4));
    }

    @Test
    void monkHasOneHpAndAFixedCounterThatUsesNoDice() {
        Enemy monk = new EnemyCatalog(new ScriptedDice(5)).regular(3, 12);
        assertEquals(1, monk.hp());
        assertEquals(new Range(80, 80), monk.attackRange());
        assertEquals(80, monk.rollAttack(new ScriptedDice()));
        assertEquals(150, monk.goldOnKill(3));
    }

    @Test
    void galioIsTheBossWithServantScaledHp() {
        GatekeeperGalio galio = new EnemyCatalog(new ScriptedDice()).boss(15, 2);
        assertTrue(galio.isBoss());
        assertEquals(185 + 75 + 150, galio.hp());
        assertEquals(new Range(10, 53), galio.attackRange());
        assertEquals(450, galio.goldOnKill(3));
    }

    @Test
    void enemyHpClampsAtZero() {
        Enemy enemy = new EnemyCatalog(new ScriptedDice(0, 30)).regular(1, 1);
        assertFalse(enemy.isDefeated());
        enemy.takeDamage(45);
        assertEquals(0, enemy.hp());
        assertTrue(enemy.isDefeated());
        assertFalse(enemy.isBoss());
    }
}
