package io.github.egecan33.galiosden.game;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static io.github.egecan33.galiosden.game.CombatAction.BEG;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.Hero;
import io.github.egecan33.galiosden.random.ScriptedDice;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.Collections;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

class RunTest {

    /** A hero who cannot realistically die, so a seeded run reaches deep floors. */
    private static Hero immortal() {
        return new Hero(1_000_000, 0, 0);
    }

    /** Attacks everything, descends until the given floor is cleared, then escapes. */
    private static ScriptedPlayer attackUntilFloor(int lastFloor) {
        return ScriptedPlayer.policy(
                snapshot -> ATTACK,
                floor -> floor.floorCleared() < lastFloor ? FloorChoice.DESCEND : FloorChoice.ESCAPE);
    }

    @Test
    void escapingAfterAFloorBanksTheRunsGold() {
        Hero hero = new Hero();
        RecordingView view = new RecordingView();
        ScriptedDice dice = new ScriptedDice(Scripts.floorOneSweep());
        ScriptedPlayer player = ScriptedPlayer.queued(Collections.nCopies(5, ATTACK), List.of(FloorChoice.ESCAPE));

        RunResult result = new Run(player, view, dice, hero).play();

        assertEquals(new RunResult(RunOutcome.ESCAPED, 70, 5, 1), result);
        assertEquals(70, result.bankedGold());
        assertEquals(0, dice.remaining());
        assertEquals(70, hero.hp());
        assertEquals(4, hero.healthPotions());
        assertEquals(1, hero.ragePotions());
        assertEquals(List.of(10, 30, 10, 10, 10), view.all(GameEvent.EnemyDefeated.class).stream().map(GameEvent.EnemyDefeated::gold).toList());
        assertEquals(2, view.all(GameEvent.LootFound.class).size());
        FloorSnapshot cleared = player.floorSnapshots.getFirst();
        assertEquals(1, cleared.floorCleared());
        assertEquals(70, cleared.runGold());
    }

    @Test
    void fallingLosesTheRunsGold() {
        Hero hero = new Hero(30, 0, 0);
        RecordingView view = new RecordingView();
        RunResult result = new Run(ScriptedPlayer.actions(ATTACK, ATTACK), view, new ScriptedDice(Scripts.fallOnSecondEncounter()), hero).play();

        assertEquals(RunOutcome.FALLEN, result.outcome());
        assertEquals(10, result.gold());
        assertEquals(0, result.bankedGold());
        assertEquals(2, result.depth());
        assertTrue(view.all(GameEvent.FloorCleared.class).isEmpty());
    }

    @Test
    void floorsAndTheBossFollowTheSchedule() {
        RecordingView view = new RecordingView();
        RunResult result = new Run(attackUntilFloor(9), view, new SeededDice(5), immortal()).play();

        List<GameEvent.EncounterStarted> encounters = view.all(GameEvent.EncounterStarted.class);
        assertEquals(45, encounters.size());
        assertEquals(IntStream.rangeClosed(1, 45).boxed().toList(), encounters.stream().map(e -> e.progress().depth()).toList());
        for (GameEvent.EncounterStarted encounter : encounters) {
            Progress at = encounter.progress();
            boolean bossSlot = at.floor() % 3 == 0 && at.encounter() == 5;
            assertEquals(bossSlot, encounter.enemy().kind() == EnemyKind.GATEKEEPER_GALIO, at.toString());
            if (at.floor() == 1) {
                assertTrue(encounter.enemy().kind() == EnemyKind.COMMON || encounter.enemy().kind() == EnemyKind.GOLD_RAT, at.toString());
            }
        }
        assertEquals(List.of(1, 2, 3, 4, 5, 6, 7, 8, 9), view.all(GameEvent.FloorEntered.class).stream().map(GameEvent.FloorEntered::floor).toList());
        assertEquals(List.of(false, false, true, false, false, true, false, false),
                view.all(GameEvent.Descended.class).stream().map(GameEvent.Descended::afterGalio).toList());

        int goldFromKills = view.all(GameEvent.EnemyDefeated.class).stream().mapToInt(GameEvent.EnemyDefeated::gold).sum();
        assertEquals(new RunResult(RunOutcome.ESCAPED, goldFromKills, 45, 9), result);
    }

    @Test
    void servantsStackOnTheNextGalioOnlyAndTheCountResets() {
        boolean someGalioWasEmpowered = false;
        boolean resetMadeADifference = false;
        for (long seed = 1; seed <= 30; seed++) {
            RecordingView view = new RecordingView();
            new Run(attackUntilFloor(9), view, new SeededDice(seed), immortal()).play();

            int sinceLastGalio = 0;
            int sinceRunStart = 0;
            for (GameEvent event : view.events) {
                if (event instanceof GameEvent.GalioEmpowered empowered) {
                    sinceLastGalio++;
                    sinceRunStart++;
                    assertEquals(sinceLastGalio, empowered.servantsMet());
                } else if (event instanceof GameEvent.EncounterStarted started
                        && started.enemy().kind() == EnemyKind.GATEKEEPER_GALIO) {
                    int depth = started.progress().depth();
                    assertEquals(Balance.galioHp(depth, sinceLastGalio), started.enemy().maxHp(), "seed " + seed + " depth " + depth);
                    someGalioWasEmpowered |= sinceLastGalio > 0;
                    resetMadeADifference |= sinceRunStart != sinceLastGalio;
                    sinceLastGalio = 0;
                }
            }
            long servants = view.all(GameEvent.EncounterStarted.class).stream()
                    .filter(e -> e.enemy().kind() == EnemyKind.SERVANT_OF_GALIO).count();
            assertEquals(servants, view.all(GameEvent.GalioEmpowered.class).size());
        }
        assertTrue(someGalioWasEmpowered, "no seed met a servant before Galio");
        assertTrue(resetMadeADifference, "no seed exercised the reset");
    }

    @Test
    void beggingGalioEndsTheRunEitherWay() {
        boolean spared = false;
        boolean smashed = false;
        for (long seed = 1; seed <= 20; seed++) {
            RecordingView view = new RecordingView();
            ScriptedPlayer player = ScriptedPlayer.policy(s -> s.enemy().isBoss() ? BEG : ATTACK, f -> FloorChoice.DESCEND);
            RunResult result = new Run(player, view, new SeededDice(seed), immortal()).play();

            assertEquals(3, result.floor());
            assertEquals(15, result.depth());
            assertTrue(result.gold() > 0);
            if (view.last(GameEvent.BegAnswered.class).mercy()) {
                spared = true;
                assertEquals(RunOutcome.ESCAPED, result.outcome());
                assertEquals(result.gold(), result.bankedGold());
            } else {
                smashed = true;
                assertEquals(RunOutcome.FALLEN, result.outcome());
                assertEquals(0, result.bankedGold());
            }
        }
        assertTrue(spared && smashed, "both mercy and death should occur over 20 seeds");
    }

    @Test
    void sameSeedAndChoicesReplayTheSameRun() {
        RecordingView first = new RecordingView();
        RecordingView second = new RecordingView();
        new Run(attackUntilFloor(4), first, new SeededDice(99), immortal()).play();
        new Run(attackUntilFloor(4), second, new SeededDice(99), immortal()).play();
        assertEquals(first.events, second.events);
    }

    @Test
    void aRunIsPlayedOnce() {
        Run run = new Run(ScriptedPlayer.queued(Collections.nCopies(5, ATTACK), List.of(FloorChoice.ESCAPE)),
                GameView.SILENT, new ScriptedDice(Scripts.floorOneSweep()), new Hero());
        run.play();
        assertThrows(IllegalStateException.class, run::play);
    }
}
