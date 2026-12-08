package io.github.egecan33.galiosden.game;

/** Receives everything the rules report. The rules never print; a view decides what to show. */
@FunctionalInterface
public interface GameView {

    /** Shows nothing; used for headless simulation. */
    GameView SILENT = event -> {
    };

    void show(GameEvent event);
}
