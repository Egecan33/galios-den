package io.github.egecan33.galiosden.bot;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static io.github.egecan33.galiosden.game.CombatAction.BEG;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_HEALTH;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_RAGE;
import static io.github.egecan33.galiosden.game.CombatAction.RUN;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.game.Progress;
import io.github.egecan33.galiosden.random.Range;
import java.util.List;
import org.junit.jupiter.api.Test;

class CautiousBotTest {

    private final CautiousBot bot = new CautiousBot();

    private static HeroStatus hero(int hp, int healthPotions, int ragePotions, int rageCharges) {
        return new HeroStatus(hp, 100, healthPotions, ragePotions, rageCharges);
    }

    private static CombatSnapshot vsCommon(HeroStatus hero, int enemyHp) {
        EnemyStatus enemy = new EnemyStatus("Ghoul", EnemyKind.COMMON, enemyHp, 80, Balance.commonAttack(4));
        return new CombatSnapshot(new Progress(1, 4, 4), hero, enemy, Balance.heroAttack(4),
                List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
    }

    private static CombatSnapshot vsMonk(HeroStatus hero, int floor) {
        int hit = Balance.monkAttack(floor);
        EnemyStatus monk = new EnemyStatus("One-Hit Monk", EnemyKind.ONE_HIT_MONK, 1, 1, new Range(hit, hit));
        return new CombatSnapshot(new Progress(floor, 1, floor * 5 - 4), hero, monk, Balance.heroAttack(6),
                List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
    }

    private static CombatSnapshot vsGalio(HeroStatus hero, int galioHp) {
        EnemyStatus galio = new EnemyStatus("Gatekeeper Galio", EnemyKind.GATEKEEPER_GALIO, galioHp, 260, Balance.galioAttack(15));
        return new CombatSnapshot(new Progress(3, 5, 15), hero, galio, Balance.heroAttack(15),
                List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, BEG));
    }

    @Test
    void attacksWhileOneHitCannotKillIt() {
        assertEquals(ATTACK, bot.chooseAction(vsCommon(hero(31, 0, 0, 0), 50)));
    }

    @Test
    void healsWhenTheNextHitCouldKill() {
        assertEquals(DRINK_HEALTH, bot.chooseAction(vsCommon(hero(30, 1, 0, 0), 50)));
    }

    @Test
    void runsFromACommonWhenItCannotHeal() {
        assertEquals(RUN, bot.chooseAction(vsCommon(hero(30, 0, 0, 0), 50)));
    }

    @Test
    void killsAMonkItCanSurvive() {
        assertEquals(ATTACK, bot.chooseAction(vsMonk(hero(46, 0, 0, 0), 2)));
    }

    @Test
    void runsFromAMonkWhoseCounterIsLethal() {
        assertEquals(RUN, bot.chooseAction(vsMonk(hero(100, 3, 0, 0), 4)));
        assertEquals(RUN, bot.chooseAction(vsMonk(hero(45, 0, 0, 0), 2)));
    }

    @Test
    void healsUpToSurviveAMonk() {
        assertEquals(DRINK_HEALTH, bot.chooseAction(vsMonk(hero(40, 1, 0, 0), 2)));
    }

    @Test
    void ragesUpBeforeFightingGalio() {
        assertEquals(DRINK_RAGE, bot.chooseAction(vsGalio(hero(100, 2, 1, 0), 260)));
        assertEquals(ATTACK, bot.chooseAction(vsGalio(hero(100, 2, 1, 2), 260)));
    }

    @Test
    void begsGalioWhenDoomed() {
        assertEquals(BEG, bot.chooseAction(vsGalio(hero(20, 0, 0, 0), 200)));
    }

    @Test
    void goesForTheKillWhenItIsSureAndLikelySurvivable() {
        // Galio hits 10-53; at 50 HP only rolls of 50-53 kill (4 of 44). A minimum strike of 8 finishes him.
        assertEquals(ATTACK, bot.chooseAction(vsGalio(hero(50, 0, 0, 0), 8)));
    }

    @Test
    void escapesWhenTooWeakForTheNextFloor() {
        assertEquals(FloorChoice.ESCAPE, bot.chooseAfterFloor(new FloorSnapshot(1, 5, hero(30, 0, 0, 0), 50, false)));
        assertEquals(FloorChoice.DESCEND, bot.chooseAfterFloor(new FloorSnapshot(1, 5, hero(90, 2, 0, 0), 50, false)));
    }

    @Test
    void needsMoreReserveBeforeABossFloor() {
        HeroStatus decent = hero(90, 1, 0, 0);
        assertEquals(FloorChoice.DESCEND, bot.chooseAfterFloor(new FloorSnapshot(1, 5, decent, 50, false)));
        assertEquals(FloorChoice.ESCAPE, bot.chooseAfterFloor(new FloorSnapshot(2, 10, decent, 150, true)));
    }
}
