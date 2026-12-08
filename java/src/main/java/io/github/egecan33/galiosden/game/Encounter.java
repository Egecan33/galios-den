package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.DrinkResult;
import io.github.egecan33.galiosden.domain.Enemy;
import io.github.egecan33.galiosden.domain.Hero;
import io.github.egecan33.galiosden.domain.Potion;
import io.github.egecan33.galiosden.domain.Refusal;
import io.github.egecan33.galiosden.domain.Strike;
import io.github.egecan33.galiosden.random.Dice;
import java.util.List;
import java.util.Objects;
import java.util.Optional;

/**
 * Turn-based combat against one enemy (the console edition's combat rules). It ends when the
 * enemy dies, the hero dies, the hero runs, or Galio answers a plea. Rewards are the
 * {@link Run}'s business.
 */
public final class Encounter {

    private static final List<CombatAction> AGAINST_COMMON =
            List.of(CombatAction.ATTACK, CombatAction.DRINK_HEALTH, CombatAction.DRINK_RAGE, CombatAction.RUN);
    private static final List<CombatAction> AGAINST_GALIO =
            List.of(CombatAction.ATTACK, CombatAction.DRINK_HEALTH, CombatAction.DRINK_RAGE, CombatAction.BEG);

    private final Hero hero;
    private final Enemy enemy;
    private final Progress progress;
    private final Dice dice;
    private final Player player;
    private final GameView view;

    public Encounter(Hero hero, Enemy enemy, Progress progress, Dice dice, Player player, GameView view) {
        this.hero = Objects.requireNonNull(hero);
        this.enemy = Objects.requireNonNull(enemy);
        this.progress = Objects.requireNonNull(progress);
        this.dice = Objects.requireNonNull(dice);
        this.player = Objects.requireNonNull(player);
        this.view = Objects.requireNonNull(view);
    }

    public EncounterOutcome resolve() {
        while (true) {
            view.show(new GameEvent.TurnStarted(hero.status(), enemy.status()));
            CombatAction action = Objects.requireNonNull(player.chooseAction(snapshot()), "player chose no action");
            Optional<EncounterOutcome> outcome = switch (action) {
                case ATTACK -> exchangeBlows();
                case DRINK_HEALTH -> drink(Potion.HEALTH);
                case DRINK_RAGE -> drink(Potion.RAGE);
                case RUN -> flee();
                case BEG -> beg();
            };
            if (outcome.isPresent()) {
                return outcome.get();
            }
        }
    }

    private CombatSnapshot snapshot() {
        List<CombatAction> options = enemy.isBoss() ? AGAINST_GALIO : AGAINST_COMMON;
        return new CombatSnapshot(progress, hero.status(), enemy.status(), Balance.heroAttack(progress.depth()), options);
    }

    /** Both sides hit at the same moment; a dead hero loses even if the enemy also died. */
    private Optional<EncounterOutcome> exchangeBlows() {
        Strike strike = hero.strike(dice.roll(Balance.heroAttack(progress.depth())));
        int retaliation = enemy.rollAttack(dice);
        enemy.takeDamage(strike.damage());
        hero.takeDamage(retaliation);
        view.show(new GameEvent.Exchanged(strike, retaliation, hero.status(), enemy.status()));
        if (!hero.isAlive()) {
            view.show(new GameEvent.HeroSlain(enemy.status()));
            return Optional.of(EncounterOutcome.FELL);
        }
        return enemy.isDefeated() ? Optional.of(EncounterOutcome.WON) : Optional.empty();
    }

    /** Potions never draw retaliation. */
    private Optional<EncounterOutcome> drink(Potion potion) {
        GameEvent event = switch (hero.drink(potion, progress.depth())) {
            case DrinkResult.Healed healed -> new GameEvent.HealthPotionDrunk(healed.restored(), hero.status());
            case DrinkResult.Enraged enraged -> new GameEvent.RagePotionDrunk(hero.status());
            case DrinkResult.Refused refused -> new GameEvent.ActionRefused(refused.reason(), enemy.status());
        };
        view.show(event);
        return Optional.empty();
    }

    private Optional<EncounterOutcome> flee() {
        if (enemy.isBoss()) {
            return refuse(Refusal.CANNOT_FLEE_GALIO);
        }
        view.show(new GameEvent.Fled(enemy.status()));
        return Optional.of(EncounterOutcome.FLED);
    }

    private Optional<EncounterOutcome> beg() {
        if (!enemy.isBoss()) {
            return refuse(Refusal.ONLY_GALIO_HEARS_BEGGING);
        }
        boolean mercy = dice.chance(Balance.MERCY_PERCENT);
        view.show(new GameEvent.BegAnswered(mercy));
        if (mercy) {
            return Optional.of(EncounterOutcome.SPARED);
        }
        hero.fall();
        return Optional.of(EncounterOutcome.FELL);
    }

    private Optional<EncounterOutcome> refuse(Refusal reason) {
        view.show(new GameEvent.ActionRefused(reason, enemy.status()));
        return Optional.empty();
    }
}
