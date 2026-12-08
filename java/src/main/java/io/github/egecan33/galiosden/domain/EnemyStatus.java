package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/** Immutable snapshot of an enemy, safe to hand to views and players. */
public record EnemyStatus(String name, EnemyKind kind, int hp, int maxHp, Range attack) {

    public boolean isBoss() {
        return kind == EnemyKind.GATEKEEPER_GALIO;
    }
}
