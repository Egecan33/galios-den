package io.github.egecan33.galiosden.console;

import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.domain.Loot;
import io.github.egecan33.galiosden.domain.Refusal;
import io.github.egecan33.galiosden.domain.Strike;
import io.github.egecan33.galiosden.game.GameEvent;
import io.github.egecan33.galiosden.game.Progress;
import io.github.egecan33.galiosden.game.RunOutcome;
import io.github.egecan33.galiosden.game.RunResult;
import io.github.egecan33.galiosden.random.Range;
import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.nio.charset.StandardCharsets;
import org.junit.jupiter.api.Test;

class ConsoleViewTest {

    private static final HeroStatus HERO = new HeroStatus(80, 100, 2, 1, 0);
    private static final EnemyStatus SKELETONS = new EnemyStatus("Skeletons", EnemyKind.COMMON, 0, 50, new Range(6, 27));
    private static final EnemyStatus GALIO = new EnemyStatus("Gatekeeper Galio", EnemyKind.GATEKEEPER_GALIO, 260, 260, new Range(10, 53));
    private static final EnemyStatus MONK = new EnemyStatus("One-Hit Monk", EnemyKind.ONE_HIT_MONK, 1, 1, new Range(125, 125));

    private String render(GameEvent... events) {
        ByteArrayOutputStream buffer = new ByteArrayOutputStream();
        ConsoleView view = new ConsoleView(new PrintStream(buffer, true, StandardCharsets.UTF_8));
        for (GameEvent event : events) {
            view.show(event);
        }
        return buffer.toString(StandardCharsets.UTF_8);
    }

    @Test
    void creditsCloseTheSession() {
        String text = render(new GameEvent.SessionEnded(1, 70));
        assertTrue(text.contains("THANKS FOR PLAYING"));
        assertTrue(text.contains("Game created by: Egecan Aktan"));
    }

    @Test
    void fallingCostsTheGold() {
        String text = render(new GameEvent.RunEnded(new RunResult(RunOutcome.FALLEN, 120, 9, 2), 0));
        assertTrue(text.contains("No loot for whom does not exist."), text);
        assertTrue(text.contains("120 gold"), text);
    }

    @Test
    void escapingBanksTheGold() {
        String text = render(new GameEvent.RunEnded(new RunResult(RunOutcome.ESCAPED, 70, 5, 1), 70));
        assertTrue(text.contains("You escaped the den with 70 gold"), text);
        assertTrue(text.contains("Best banked score: 70"), text);
    }

    @Test
    void servantsWarnAboutGalio() {
        assertTrue(render(new GameEvent.GalioEmpowered(2)).contains("You are not worthy of Galio's presence. He grows stronger."));
    }

    @Test
    void galioTauntsWhenYouTryToRun() {
        String text = render(new GameEvent.ActionRefused(Refusal.CANNOT_FLEE_GALIO, GALIO));
        assertTrue(text.contains("You cannot run away from me"), text);
    }

    @Test
    void exchangesReportBothBlowsAndRage() {
        String text = render(new GameEvent.Exchanged(new Strike(40, true), 12, HERO, SKELETONS));
        assertTrue(text.contains("You strike the Skeletons for 40 damage"), text);
        assertTrue(text.contains("Rage"), text);
        assertTrue(text.contains("You received 12 in retaliation."), text);
    }

    @Test
    void fixedHitsShowAsOneNumber() {
        String text = render(new GameEvent.TurnStarted(HERO, MONK));
        assertTrue(text.contains("hits 125"), text);
        assertTrue(!text.contains("125-125"), text);
    }

    @Test
    void lootNamesEveryPotion() {
        String text = render(new GameEvent.LootFound(SKELETONS, new Loot(1, 1), HERO));
        assertTrue(text.contains("a health potion and a rage potion"), text);
    }

    @Test
    void phrasingWorksForPluralNamesAndForGalio() {
        EnemyStatus cyclops = new EnemyStatus("Hungry Cyclops", EnemyKind.COMMON, 0, 70, new Range(6, 27));
        String text = render(
                new GameEvent.EncounterStarted(new Progress(1, 1, 1), cyclops),
                new GameEvent.EnemyDefeated(cyclops, 10, 10, HERO),
                new GameEvent.Exchanged(new Strike(30, false), 20, HERO, GALIO));
        assertTrue(text.contains("An enemy appears: Hungry Cyclops"), text);
        assertTrue(text.contains("You defeated the Hungry Cyclops! +10 gold"), text);
        assertTrue(text.contains("You strike Gatekeeper Galio for 30 damage."), text);
    }

    @Test
    void galioMercyAndWrath() {
        assertTrue(render(new GameEvent.BegAnswered(true)).contains("Galio has mercy after all"));
        assertTrue(render(new GameEvent.BegAnswered(false)).contains("Galio has no mercy for insects such as you!"));
    }
}
