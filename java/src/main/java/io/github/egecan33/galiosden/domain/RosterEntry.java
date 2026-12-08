package io.github.egecan33.galiosden.domain;

import java.util.Objects;

/**
 * One name from the Common roster.
 *
 * @param kind {@link EnemyKind#COMMON}, or {@link EnemyKind#GOLD_RAT} for the richer rat
 */
public record RosterEntry(String name, Archetype archetype, EnemyKind kind) {

    public RosterEntry {
        Objects.requireNonNull(name);
        Objects.requireNonNull(archetype);
        if (kind != EnemyKind.COMMON && kind != EnemyKind.GOLD_RAT) {
            throw new IllegalArgumentException("the roster only holds Common enemies, not " + kind);
        }
    }

    static RosterEntry common(String name, Archetype archetype) {
        return new RosterEntry(name, archetype, EnemyKind.COMMON);
    }
}
