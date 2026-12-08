package io.github.egecan33.galiosden.bot;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.random.Range;

/**
 * Plays like a careful human: never takes an exchange it could die in if it can heal or leave,
 * saves rage for Galio, and only descends with enough HP in reserve.
 */
public final class CautiousBot implements BotPlayer {

    // Picked by sweeping both thresholds over 2,000 seeds. Mean banked gold stayed within
    // 150-158 for every pair, so these are "careful and near the best", not finely tuned.

    /** HP plus potion healing needed to descend to an ordinary floor. */
    static final int FLOOR_RESERVE = 90;
    /** HP plus potion healing needed to descend to a floor that ends with Galio. */
    static final int BOSS_FLOOR_RESERVE = 300;

    @Override
    public CombatAction chooseAction(CombatSnapshot snapshot) {
        HeroStatus hero = snapshot.hero();
        EnemyStatus enemy = snapshot.enemy();
        boolean couldDie = hero.hp() <= enemy.attack().max();
        boolean canHeal = hero.healthPotions() > 0 && !hero.isFullHealth();
        return switch (enemy.kind()) {
            case COMMON, GOLD_RAT, SERVANT_OF_GALIO -> {
                if (!couldDie) {
                    yield CombatAction.ATTACK;
                }
                yield canHeal ? CombatAction.DRINK_HEALTH : CombatAction.RUN;
            }
            case ONE_HIT_MONK -> {
                if (!couldDie) {
                    yield CombatAction.ATTACK;
                }
                int healedHp = Math.min(hero.maxHp(), hero.hp() + Balance.healAmount(snapshot.progress().depth()));
                yield canHeal && healedHp > enemy.attack().max() ? CombatAction.DRINK_HEALTH : CombatAction.RUN;
            }
            case GATEKEEPER_GALIO -> againstGalio(snapshot, couldDie, canHeal);
        };
    }

    private static CombatAction againstGalio(CombatSnapshot snapshot, boolean couldDie, boolean canHeal) {
        HeroStatus hero = snapshot.hero();
        if (hero.ragePotions() > 0 && !hero.isRaging()) {
            return CombatAction.DRINK_RAGE;
        }
        if (!couldDie) {
            return CombatAction.ATTACK;
        }
        if (canHeal) {
            return CombatAction.DRINK_HEALTH;
        }
        int surestStrike = snapshot.heroAttack().min() * (hero.isRaging() ? Balance.RAGE_DAMAGE_MULTIPLIER : 1);
        boolean sureKill = surestStrike >= snapshot.enemy().hp();
        boolean betterThanACoinFlip = deathChance(hero.hp(), snapshot.enemy().attack()) < Balance.MERCY_PERCENT / 100.0;
        return sureKill && betterThanACoinFlip ? CombatAction.ATTACK : CombatAction.BEG;
    }

    /** Chance that one uniform roll from {@code attack} takes all of {@code hp}. */
    static double deathChance(int hp, Range attack) {
        int lethalRolls = attack.max() - Math.max(hp, attack.min()) + 1;
        return Math.max(0, lethalRolls) / (double) (attack.max() - attack.min() + 1);
    }

    @Override
    public FloorChoice chooseAfterFloor(FloorSnapshot snapshot) {
        HeroStatus hero = snapshot.hero();
        int reserve = hero.hp() + hero.healthPotions() * Balance.healAmount(snapshot.depth() + 1);
        int needed = snapshot.nextFloorHasBoss() ? BOSS_FLOOR_RESERVE : FLOOR_RESERVE;
        return reserve >= needed ? FloorChoice.DESCEND : FloorChoice.ESCAPE;
    }
}
