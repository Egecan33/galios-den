package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/**
 * Fights like a Common enemy. Meeting one adds 75 HP to the next Gatekeeper Galio; the run keeps
 * that count (see {@code Run}).
 */
public final class ServantOfGalio extends Enemy {

    public static final String NAME = "Servant of Galio";

    public ServantOfGalio(int hp, Range attack) {
        super(NAME, hp, attack);
    }

    @Override
    public EnemyKind kind() {
        return EnemyKind.SERVANT_OF_GALIO;
    }
}
