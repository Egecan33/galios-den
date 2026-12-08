package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/** The boss at the end of every third floor. No running away; begging is a coin flip. */
public final class GatekeeperGalio extends Enemy {

    public static final String NAME = "Gatekeeper Galio";

    public GatekeeperGalio(int hp, Range attack) {
        super(NAME, hp, attack);
    }

    @Override
    public boolean isBoss() {
        return true;
    }

    @Override
    public EnemyKind kind() {
        return EnemyKind.GATEKEEPER_GALIO;
    }
}
