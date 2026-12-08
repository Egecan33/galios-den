package io.github.egecan33.galiosden.game;

import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Deque;
import java.util.List;
import java.util.function.Function;

/** Test player: either follows queued choices or a policy function, and records what it was shown. */
final class ScriptedPlayer implements Player {

    private final Function<CombatSnapshot, CombatAction> combat;
    private final Function<FloorSnapshot, FloorChoice> afterFloor;
    private final Deque<Boolean> playAgain = new ArrayDeque<>();
    final List<CombatSnapshot> combatSnapshots = new ArrayList<>();
    final List<FloorSnapshot> floorSnapshots = new ArrayList<>();

    private ScriptedPlayer(Function<CombatSnapshot, CombatAction> combat, Function<FloorSnapshot, FloorChoice> afterFloor) {
        this.combat = combat;
        this.afterFloor = afterFloor;
    }

    static ScriptedPlayer policy(Function<CombatSnapshot, CombatAction> combat, Function<FloorSnapshot, FloorChoice> afterFloor) {
        return new ScriptedPlayer(combat, afterFloor);
    }

    static ScriptedPlayer queued(List<CombatAction> actions, List<FloorChoice> choices) {
        Deque<CombatAction> actionQueue = new ArrayDeque<>(actions);
        Deque<FloorChoice> choiceQueue = new ArrayDeque<>(choices);
        return new ScriptedPlayer(
                snapshot -> next(actionQueue, "combat action"),
                snapshot -> next(choiceQueue, "floor choice"));
    }

    static ScriptedPlayer actions(CombatAction... actions) {
        return queued(Arrays.asList(actions), List.of());
    }

    ScriptedPlayer thenPlayAgain(Boolean... answers) {
        playAgain.addAll(Arrays.asList(answers));
        return this;
    }

    private static <T> T next(Deque<T> queue, String what) {
        if (queue.isEmpty()) {
            throw new IllegalStateException("ScriptedPlayer has no " + what + " left");
        }
        return queue.removeFirst();
    }

    @Override
    public CombatAction chooseAction(CombatSnapshot snapshot) {
        combatSnapshots.add(snapshot);
        return combat.apply(snapshot);
    }

    @Override
    public FloorChoice chooseAfterFloor(FloorSnapshot snapshot) {
        floorSnapshots.add(snapshot);
        return afterFloor.apply(snapshot);
    }

    @Override
    public boolean playAgain(RunResult last, int bestBanked) {
        return !playAgain.isEmpty() && playAgain.removeFirst();
    }
}
