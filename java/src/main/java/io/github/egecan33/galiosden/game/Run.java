package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.Enemy;
import io.github.egecan33.galiosden.domain.EnemyCatalog;
import io.github.egecan33.galiosden.domain.Hero;
import io.github.egecan33.galiosden.domain.Loot;
import io.github.egecan33.galiosden.domain.ServantOfGalio;
import io.github.egecan33.galiosden.random.Dice;
import java.util.Objects;

/**
 * One trip into the den: floors of encounters until the hero escapes or falls. It owns the run's
 * progress and economy (depth, gold, loot, servants met) and delegates each fight to an
 * {@link Encounter}.
 */
public final class Run {

    private final Player player;
    private final GameView view;
    private final Dice dice;
    private final Hero hero;
    private final EnemyCatalog catalog;

    private int depth;
    private int gold;
    private int servantsMet;
    private boolean played;

    /** A run with a fresh hero. */
    public Run(Player player, GameView view, Dice dice) {
        this(player, view, dice, new Hero());
    }

    public Run(Player player, GameView view, Dice dice, Hero hero) {
        this.player = Objects.requireNonNull(player);
        this.view = Objects.requireNonNull(view);
        this.dice = Objects.requireNonNull(dice);
        this.hero = Objects.requireNonNull(hero);
        this.catalog = new EnemyCatalog(dice);
    }

    public RunResult play() {
        if (played) {
            throw new IllegalStateException("a run is played once; start a new Run");
        }
        played = true;
        view.show(new GameEvent.RunStarted(hero.status()));
        Floor floor = Floor.first();
        while (true) {
            view.show(new GameEvent.FloorEntered(floor.number(), floor.hasBoss()));
            for (int encounter = 1; encounter <= floor.encounters(); encounter++) {
                EncounterOutcome outcome = playEncounter(floor, encounter);
                switch (outcome) {
                    case WON, FLED -> {
                        // the floor goes on
                    }
                    case FELL -> {
                        return end(RunOutcome.FALLEN, floor);
                    }
                    case SPARED -> {
                        return end(RunOutcome.ESCAPED, floor);
                    }
                }
            }
            view.show(new GameEvent.FloorCleared(floor.number(), gold, hero.status()));
            FloorSnapshot snapshot = new FloorSnapshot(floor.number(), depth, hero.status(), gold, floor.next().hasBoss());
            if (player.chooseAfterFloor(snapshot) == FloorChoice.ESCAPE) {
                return end(RunOutcome.ESCAPED, floor);
            }
            view.show(new GameEvent.Descended(floor.next().number(), floor.hasBoss()));
            floor = floor.next();
        }
    }

    private EncounterOutcome playEncounter(Floor floor, int encounter) {
        depth++;
        Progress progress = new Progress(floor.number(), encounter, depth);
        Enemy enemy = spawn(floor, encounter);
        view.show(new GameEvent.EncounterStarted(progress, enemy.status()));
        if (enemy instanceof ServantOfGalio) {
            servantsMet++;
            view.show(new GameEvent.GalioEmpowered(servantsMet));
        }
        EncounterOutcome outcome = new Encounter(hero, enemy, progress, dice, player, view).resolve();
        if (outcome == EncounterOutcome.WON) {
            collectRewards(enemy, floor);
        }
        return outcome;
    }

    /** Galio takes the servants met since the previous Galio; the count then starts over. */
    private Enemy spawn(Floor floor, int encounter) {
        if (floor.isBossEncounter(encounter)) {
            Enemy galio = catalog.boss(depth, servantsMet);
            servantsMet = 0;
            return galio;
        }
        return catalog.regular(floor.number(), depth);
    }

    private void collectRewards(Enemy enemy, Floor floor) {
        int reward = enemy.goldOnKill(floor.number());
        gold += reward;
        view.show(new GameEvent.EnemyDefeated(enemy.status(), reward, gold, hero.status()));
        Loot loot = Loot.roll(dice, depth);
        if (!loot.isEmpty()) {
            hero.collect(loot);
            view.show(new GameEvent.LootFound(enemy.status(), loot, hero.status()));
        }
    }

    private RunResult end(RunOutcome outcome, Floor floor) {
        return new RunResult(outcome, gold, depth, floor.number());
    }
}
