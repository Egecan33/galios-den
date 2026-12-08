package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/** Fights like a Common enemy but pays {@code 30 * floor} gold. */
public final class GoldRat extends Enemy {

    public static final String NAME = "Gold Rat";

    public GoldRat(int hp, Range attack) {
        super(NAME, hp, attack);
    }

    public Archetype archetype() {
        return Archetype.RAT;
    }

    @Override
    public EnemyKind kind() {
        return EnemyKind.GOLD_RAT;
    }
}
