package io.github.egecan33.galiosden.bot;

import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.random.Dice;
import java.util.EnumMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;

/**
 * The baseline: picks among the usable menu actions at random, in proportion to fixed weights.
 *
 * <p>This is what is left of v1's {@code LearningAI}, which sampled menu options in proportion to
 * how often they had been chosen before and crashed while every count was still zero. Here the
 * weights are fixed and never zero, and nothing is learned; the bot gives the simulator a
 * "careless player" to compare against.
 */
public final class WeightedRandomBot implements BotPlayer {

    private static final Map<CombatAction, Integer> WEIGHTS = new EnumMap<>(Map.of(
            CombatAction.ATTACK, 6,
            CombatAction.DRINK_HEALTH, 2,
            CombatAction.DRINK_RAGE, 1,
            CombatAction.RUN, 1,
            CombatAction.BEG, 1));
    private static final int DESCEND_PERCENT = 75;

    private final Dice dice;

    public WeightedRandomBot(Dice dice) {
        this.dice = Objects.requireNonNull(dice);
    }

    @Override
    public CombatAction chooseAction(CombatSnapshot snapshot) {
        List<CombatAction> usable = snapshot.options().stream().filter(action -> usable(action, snapshot.hero())).toList();
        int total = usable.stream().mapToInt(WEIGHTS::get).sum();
        int roll = dice.roll(1, total);
        for (CombatAction action : usable) {
            roll -= WEIGHTS.get(action);
            if (roll <= 0) {
                return action;
            }
        }
        throw new IllegalStateException("weights do not cover the roll");
    }

    /** Skips potions the rules would refuse, so the bot never stalls a turn. */
    private static boolean usable(CombatAction action, HeroStatus hero) {
        return switch (action) {
            case DRINK_HEALTH -> hero.healthPotions() > 0 && !hero.isFullHealth();
            case DRINK_RAGE -> hero.ragePotions() > 0;
            case ATTACK, RUN, BEG -> true;
        };
    }

    @Override
    public FloorChoice chooseAfterFloor(FloorSnapshot snapshot) {
        return dice.chance(DESCEND_PERCENT) ? FloorChoice.DESCEND : FloorChoice.ESCAPE;
    }
}
