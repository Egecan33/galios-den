package io.github.egecan33.galiosden.game;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.egecan33.galiosden.random.ScriptedDice;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import org.junit.jupiter.api.Test;

class SessionTest {

    @Test
    void bestBankedScoreIsKeptAcrossRuns() {
        // Run 1 escapes floor 1 with 70 gold. Run 2 starts a fresh hero (100 HP), kills one
        // enemy (94 HP left) and falls to four 28-damage hits from an 86-HP enemy.
        ScriptedDice dice = new ScriptedDice(Scripts.floorOneSweep())
                .then(Scripts.SKELETONS, 21, 42, 6, Scripts.NO_DROP, Scripts.NO_DROP)
                .then(Scripts.SKELETONS, 86, 8, 28, 8, 28, 8, 28, 8, 28);
        List<CombatAction> actions = new ArrayList<>(Collections.nCopies(5, ATTACK));
        actions.addAll(Collections.nCopies(5, ATTACK));
        ScriptedPlayer player = ScriptedPlayer.queued(actions, List.of(FloorChoice.ESCAPE)).thenPlayAgain(true, false);
        RecordingView view = new RecordingView();

        Session.Summary summary = new Session(player, view, dice).play();

        assertEquals(new Session.Summary(2, 70), summary);
        List<GameEvent.RunEnded> ended = view.all(GameEvent.RunEnded.class);
        assertEquals(List.of(RunOutcome.ESCAPED, RunOutcome.FALLEN), ended.stream().map(e -> e.result().outcome()).toList());
        assertEquals(List.of(70, 70), ended.stream().map(GameEvent.RunEnded::bestBanked).toList());
        assertEquals(new GameEvent.SessionEnded(2, 70), view.last(GameEvent.SessionEnded.class));
        assertEquals(0, dice.remaining());
    }
}
