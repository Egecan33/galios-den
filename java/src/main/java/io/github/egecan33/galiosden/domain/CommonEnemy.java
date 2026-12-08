package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/** A Common enemy from the roster: depth-scaled HP and attack, {@code 10 * floor} gold. */
public final class CommonEnemy extends Enemy {

    private final Archetype archetype;

    public CommonEnemy(String name, Archetype archetype, int hp, Range attack) {
        super(name, hp, attack);
        this.archetype = archetype;
    }

    public Archetype archetype() {
        return archetype;
    }

    @Override
    public EnemyKind kind() {
        return EnemyKind.COMMON;
    }
}
