package io.github.egecan33.galiosden.console;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static io.github.egecan33.galiosden.game.CombatAction.BEG;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_HEALTH;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_RAGE;
import static io.github.egecan33.galiosden.game.CombatAction.RUN;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.game.Progress;
import io.github.egecan33.galiosden.game.RunOutcome;
import io.github.egecan33.galiosden.game.RunResult;
import io.github.egecan33.galiosden.random.Range;
import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Scanner;
import org.junit.jupiter.api.Test;

class ConsolePlayerTest {

    private final ByteArrayOutputStream buffer = new ByteArrayOutputStream();

    private ConsolePlayer player(String input) {
        return new ConsolePlayer(new Scanner(input), new PrintStream(buffer, true, StandardCharsets.UTF_8));
    }

    private String output() {
        return buffer.toString(StandardCharsets.UTF_8);
    }

    private static CombatSnapshot against(EnemyStatus enemy, List<CombatAction> options) {
        return new CombatSnapshot(new Progress(1, 1, 1), new HeroStatus(100, 100, 3, 0, 0), enemy, new Range(8, 42), options);
    }

    private static CombatSnapshot againstSkeletons() {
        return against(new EnemyStatus("Skeletons", EnemyKind.COMMON, 50, 50, new Range(6, 27)), List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
    }

    private static CombatSnapshot againstGalio() {
        return against(new EnemyStatus("Gatekeeper Galio", EnemyKind.GATEKEEPER_GALIO, 260, 260, new Range(10, 53)),
                List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, BEG));
    }

    @Test
    void readsTheNumberedAction() {
        assertEquals(ATTACK, player("1\n").chooseAction(againstSkeletons()));
        assertTrue(output().contains("1. Attack (8-42)"));
        assertTrue(output().contains("2. Drink health potion (3 left)"));
        assertTrue(output().contains("4. Run"));
    }

    @Test
    void rePromptsUntilTheInputIsAMenuNumber() {
        assertEquals(DRINK_RAGE, player("\nabc\n0\n6\n 3 \n").chooseAction(againstSkeletons()));
        assertEquals(4, output().split("Invalid choice", -1).length - 1);
    }

    @Test
    void galioMenuOffersBeggingInsteadOfRunning() {
        assertEquals(BEG, player("5\n").chooseAction(againstGalio()));
        assertTrue(output().contains("5. Beg forgiveness"));
        assertFalse(output().contains("4. Run"));
    }

    @Test
    void anUnlistedActionNumberIsPassedToTheRulesToRefuse() {
        // The rules answer with Galio's taunt; the console does not hide the attempt.
        assertEquals(RUN, player("4\n").chooseAction(againstGalio()));
    }

    @Test
    void floorChoiceRePromptsAndReads() {
        FloorSnapshot snapshot = new FloorSnapshot(2, 10, new HeroStatus(60, 100, 1, 0, 0), 150, true);
        assertEquals(FloorChoice.ESCAPE, player("descend\n2\n").chooseAfterFloor(snapshot));
        assertTrue(output().contains("1. Descend to floor 3"));
        assertTrue(output().contains("Gatekeeper Galio"));
        assertTrue(output().contains("2. Escape and bank your 150 gold"));
        assertTrue(output().contains("Invalid choice"));
    }

    @Test
    void asksWhetherToPlayAgain() {
        RunResult last = new RunResult(RunOutcome.ESCAPED, 50, 5, 1);
        assertTrue(player("1\n").playAgain(last, 50));
        assertFalse(player("2\n").playAgain(last, 50));
    }

    @Test
    void explainsTheGameOnStart() {
        player("").sessionStarted();
        assertTrue(output().contains("How to play"));
        assertTrue(output().contains("Beg forgiveness"));
    }

    @Test
    void closedInputEndsThePromptLoop() {
        assertThrows(EndOfInputException.class, () -> player("x\n").chooseAction(againstSkeletons()));
    }
}
