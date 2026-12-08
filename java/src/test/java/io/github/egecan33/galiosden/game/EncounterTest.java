package io.github.egecan33.galiosden.game;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static io.github.egecan33.galiosden.game.CombatAction.BEG;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_HEALTH;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_RAGE;
import static io.github.egecan33.galiosden.game.CombatAction.RUN;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.domain.Archetype;
import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.CommonEnemy;
import io.github.egecan33.galiosden.domain.Enemy;
import io.github.egecan33.galiosden.domain.GatekeeperGalio;
import io.github.egecan33.galiosden.domain.Hero;
import io.github.egecan33.galiosden.domain.OneHitMonk;
import io.github.egecan33.galiosden.domain.Refusal;
import io.github.egecan33.galiosden.random.Dice;
import io.github.egecan33.galiosden.random.ScriptedDice;
import java.util.List;
import org.junit.jupiter.api.Test;

class EncounterTest {

    private final RecordingView view = new RecordingView();

    private static Enemy skeletons(int hp) {
        return new CommonEnemy("Skeletons", Archetype.UNDEAD, hp, Balance.commonAttack(1));
    }

    private static GatekeeperGalio galio() {
        return new GatekeeperGalio(Balance.galioHp(15, 0), Balance.galioAttack(15));
    }

    private EncounterOutcome fight(Hero hero, Enemy enemy, Progress progress, Dice dice, Player player) {
        return new Encounter(hero, enemy, progress, dice, player, view).resolve();
    }

    private EncounterOutcome fight(Hero hero, Enemy enemy, Dice dice, Player player) {
        return fight(hero, enemy, new Progress(1, 1, 1), dice, player);
    }

    @Test
    void attackTradesBlowsAtTheSameMoment() {
        Hero hero = new Hero();
        Enemy enemy = skeletons(50);
        // hero rolls 30, enemy rolls 10; then the hero finishes it with 20 and takes 6
        EncounterOutcome outcome = fight(hero, enemy, new ScriptedDice(30, 10, 20, 6), ScriptedPlayer.actions(ATTACK, ATTACK));

        assertEquals(EncounterOutcome.WON, outcome);
        assertEquals(100 - 10 - 6, hero.hp());
        List<GameEvent.Exchanged> exchanges = view.all(GameEvent.Exchanged.class);
        assertEquals(2, exchanges.size());
        assertEquals(30, exchanges.getFirst().strike().damage());
        assertEquals(10, exchanges.getFirst().damageTaken());
        assertEquals(20, exchanges.getFirst().enemy().hp());
    }

    @Test
    void killingBlowStillTakesTheRetaliation() {
        Hero hero = new Hero();
        EncounterOutcome outcome = fight(hero, skeletons(21), new ScriptedDice(42, 27), ScriptedPlayer.actions(ATTACK));
        assertEquals(EncounterOutcome.WON, outcome);
        assertEquals(73, hero.hp());
    }

    @Test
    void heroFallsEvenIfTheEnemyDiesInTheSameExchange() {
        Hero hero = new Hero();
        hero.takeDamage(95);
        Enemy enemy = skeletons(21);
        EncounterOutcome outcome = fight(hero, enemy, new ScriptedDice(42, 6), ScriptedPlayer.actions(ATTACK));

        assertEquals(EncounterOutcome.FELL, outcome);
        assertTrue(enemy.isDefeated());
        assertFalse(hero.isAlive());
        assertEquals("Skeletons", view.last(GameEvent.HeroSlain.class).killer().name());
    }

    @Test
    void ragePotionDoublesTheNextThreeStrikes() {
        Hero hero = new Hero(100, 0, 1);
        Enemy enemy = skeletons(78);
        // rage potion costs no retaliation, so the first dice values are the first attack
        EncounterOutcome outcome = fight(hero, enemy, new ScriptedDice(10, 6, 10, 6, 10, 6, 10, 6, 8, 6),
                ScriptedPlayer.actions(DRINK_RAGE, ATTACK, ATTACK, ATTACK, ATTACK, ATTACK));

        assertEquals(EncounterOutcome.WON, outcome);
        List<GameEvent.Exchanged> exchanges = view.all(GameEvent.Exchanged.class);
        assertEquals(List.of(20, 20, 20, 10, 8), exchanges.stream().map(e -> e.strike().damage()).toList());
        assertEquals(List.of(true, true, true, false, false), exchanges.stream().map(e -> e.strike().raging()).toList());
        assertEquals(0, hero.rageCharges());
    }

    @Test
    void healthPotionHealsWithoutRetaliation() {
        Hero hero = new Hero();
        hero.takeDamage(70);
        ScriptedDice dice = new ScriptedDice(42, 6);
        fight(hero, skeletons(30), dice, ScriptedPlayer.actions(DRINK_HEALTH, ATTACK));

        GameEvent.HealthPotionDrunk drink = view.last(GameEvent.HealthPotionDrunk.class);
        assertEquals(40, drink.restored());
        assertEquals(70, drink.hero().hp());
        assertEquals(64, hero.hp());
        assertEquals(0, dice.remaining());
    }

    @Test
    void healthPotionAtFullHpIsRefusedAndThePlayerChoosesAgain() {
        Hero hero = new Hero();
        ScriptedPlayer player = ScriptedPlayer.actions(DRINK_HEALTH, ATTACK);
        fight(hero, skeletons(21), new ScriptedDice(42, 6), player);

        assertEquals(Refusal.ALREADY_FULL_HEALTH, view.last(GameEvent.ActionRefused.class).reason());
        assertEquals(3, hero.healthPotions());
        assertEquals(2, player.combatSnapshots.size());
    }

    @Test
    void runningSkipsTheEncounterWithoutRolling() {
        ScriptedDice dice = new ScriptedDice();
        EncounterOutcome outcome = fight(new Hero(), skeletons(50), dice, ScriptedPlayer.actions(RUN));
        assertEquals(EncounterOutcome.FLED, outcome);
        assertEquals("Skeletons", view.last(GameEvent.Fled.class).enemy().name());
    }

    @Test
    void youCannotRunFromGalio() {
        Hero hero = new Hero();
        GatekeeperGalio galio = galio();
        ScriptedPlayer player = ScriptedPlayer.actions(RUN, BEG);
        EncounterOutcome outcome = fight(hero, galio, new Progress(3, 5, 15), new ScriptedDice(50), player);

        assertEquals(Refusal.CANNOT_FLEE_GALIO, view.last(GameEvent.ActionRefused.class).reason());
        assertTrue(view.all(GameEvent.Fled.class).isEmpty());
        assertEquals(EncounterOutcome.SPARED, outcome);
        List<CombatAction> offered = player.combatSnapshots.getFirst().options();
        assertFalse(offered.contains(RUN));
        assertTrue(offered.contains(BEG));
    }

    @Test
    void beggingOnlyWorksOnGalio() {
        ScriptedPlayer player = ScriptedPlayer.actions(BEG, RUN);
        EncounterOutcome outcome = fight(new Hero(), skeletons(40), new ScriptedDice(), player);

        assertEquals(Refusal.ONLY_GALIO_HEARS_BEGGING, view.last(GameEvent.ActionRefused.class).reason());
        assertEquals(EncounterOutcome.FLED, outcome);
        assertEquals(List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN), player.combatSnapshots.getFirst().options());
    }

    @Test
    void galioShowsMercyOnHalfTheRolls() {
        Hero hero = new Hero();
        EncounterOutcome outcome = fight(hero, galio(), new Progress(3, 5, 15), new ScriptedDice(50), ScriptedPlayer.actions(BEG));
        assertEquals(EncounterOutcome.SPARED, outcome);
        assertTrue(view.last(GameEvent.BegAnswered.class).mercy());
        assertTrue(hero.isAlive());
    }

    @Test
    void galioSmashesTheOtherHalf() {
        Hero hero = new Hero();
        EncounterOutcome outcome = fight(hero, galio(), new Progress(3, 5, 15), new ScriptedDice(51), ScriptedPlayer.actions(BEG));
        assertEquals(EncounterOutcome.FELL, outcome);
        assertFalse(view.last(GameEvent.BegAnswered.class).mercy());
        assertFalse(hero.isAlive());
    }

    @Test
    void heroAttackScalesWithDepth() {
        // depth 15: hero attack is [8, 47]; 47 would be out of range at depth 1
        Hero hero = new Hero();
        GatekeeperGalio galio = galio();
        fight(hero, galio, new Progress(3, 5, 15), new ScriptedDice(47, 10).then(51), ScriptedPlayer.actions(ATTACK, BEG));
        assertEquals(Balance.galioHp(15, 0) - 47, galio.hp());
    }

    @Test
    void monkCounterIsFixedAndCrushing() {
        Hero hero = new Hero();
        ScriptedDice dice = new ScriptedDice(8);
        EncounterOutcome outcome = fight(hero, new OneHitMonk(2), new Progress(2, 1, 6), dice, ScriptedPlayer.actions(ATTACK));
        assertEquals(EncounterOutcome.WON, outcome);
        assertEquals(100 - 45, hero.hp());
        assertEquals(0, dice.remaining());
    }

    @Test
    void snapshotShowsTheStateBeforeEachChoice() {
        Hero hero = new Hero();
        ScriptedPlayer player = ScriptedPlayer.actions(ATTACK, RUN);
        fight(hero, skeletons(60), new Progress(1, 2, 2), new ScriptedDice(20, 12), player);

        CombatSnapshot second = player.combatSnapshots.get(1);
        assertEquals(new Progress(1, 2, 2), second.progress());
        assertEquals(88, second.hero().hp());
        assertEquals(40, second.enemy().hp());
        assertEquals(Balance.heroAttack(2), second.heroAttack());
    }
}
