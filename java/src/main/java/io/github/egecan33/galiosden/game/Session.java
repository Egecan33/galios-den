package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.random.Dice;
import java.util.Objects;

/** Runs back to back for one player, keeping the best banked score across them. */
public final class Session {

    /** What a session amounted to. */
    public record Summary(int runsPlayed, int bestBanked) {
    }

    private final Player player;
    private final GameView view;
    private final Dice dice;

    public Session(Player player, GameView view, Dice dice) {
        this.player = Objects.requireNonNull(player);
        this.view = Objects.requireNonNull(view);
        this.dice = Objects.requireNonNull(dice);
    }

    public Summary play() {
        view.show(new GameEvent.SessionStarted());
        player.sessionStarted();
        int runs = 0;
        int best = 0;
        boolean again;
        do {
            RunResult result = new Run(player, view, dice).play();
            runs++;
            best = Math.max(best, result.bankedGold());
            view.show(new GameEvent.RunEnded(result, best));
            again = player.playAgain(result, best);
        } while (again);
        view.show(new GameEvent.SessionEnded(runs, best));
        return new Summary(runs, best);
    }
}
