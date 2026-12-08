package io.github.egecan33.galiosden.bot;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.game.GameView;
import io.github.egecan33.galiosden.game.Player;
import io.github.egecan33.galiosden.game.Run;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.List;
import org.junit.jupiter.api.Test;

class SimulatorTest {

    @Test
    void reportsAreReproducibleForTheSameSeeds() {
        for (BotPlayer.Kind kind : BotPlayer.Kind.values()) {
            SimulationReport first = Simulator.simulate(kind, 100, 1);
            SimulationReport second = Simulator.simulate(kind, 100, 1);
            assertEquals(first, second);
            assertEquals(100, first.escaped() + first.fallen());
            assertEquals(100.0, first.escapeRate() + first.fallRate(), 1e-9);
            assertTrue(first.meanDepth() >= 1.0);
            assertTrue(first.bestBanked() >= first.meanBankedGold());
        }
    }

    @Test
    void botsOnlyChooseWhatTheMenuOffers() {
        for (BotPlayer.Kind kind : BotPlayer.Kind.values()) {
            for (long seed = 1; seed <= 200; seed++) {
                BotPlayer bot = kind.create(seed);
                Player guarded = new Player() {
                    @Override
                    public CombatAction chooseAction(CombatSnapshot snapshot) {
                        CombatAction action = bot.chooseAction(snapshot);
                        assertTrue(snapshot.options().contains(action), kind + " chose " + action);
                        return action;
                    }

                    @Override
                    public FloorChoice chooseAfterFloor(FloorSnapshot snapshot) {
                        return bot.chooseAfterFloor(snapshot);
                    }
                };
                new Run(guarded, GameView.SILENT, new SeededDice(seed)).play();
            }
        }
    }

    @Test
    void tableListsEveryBotWithTheFourBalanceNumbers() {
        String table = Simulator.report(50, 1);
        assertTrue(table.contains("50 seeded runs per bot (seeds 1-50)"), table);
        for (String header : List.of("escaped", "fallen", "mean banked gold", "mean depth")) {
            assertTrue(table.contains(header), header);
        }
        for (BotPlayer.Kind kind : BotPlayer.Kind.values()) {
            assertTrue(table.contains(kind.label()), kind.label());
        }
        assertEquals(table, Simulator.report(50, 1));
    }

    @Test
    void needsAtLeastOneRun() {
        assertThrows(IllegalArgumentException.class, () -> Simulator.simulate(BotPlayer.Kind.CAUTIOUS, 0, 1));
    }
}
