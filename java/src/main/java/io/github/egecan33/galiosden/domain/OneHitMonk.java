package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Dice;
import io.github.egecan33.galiosden.random.Range;

/** One HP and a crushing, fixed counter of {@code 5 * (floor + 1)^2}. Replaces v1's third-party boss. */
public final class OneHitMonk extends Enemy {

    public static final String NAME = "One-Hit Monk";

    public OneHitMonk(int floor) {
        super(NAME, Balance.MONK_HP, fixed(Balance.monkAttack(floor)));
    }

    private static Range fixed(int damage) {
        return new Range(damage, damage);
    }

    /** The counter is fixed, so no dice are rolled. */
    @Override
    public int rollAttack(Dice dice) {
        return attackRange().min();
    }

    @Override
    public EnemyKind kind() {
        return EnemyKind.ONE_HIT_MONK;
    }
}
