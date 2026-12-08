package io.github.egecan33.galiosden.domain;

/** The two potions in the hero's bag. */
public enum Potion {
    /** Heals {@code 40 + 19 * (depth / 3)}, capped at max HP; refused at full HP. */
    HEALTH,
    /** Adds 3 rage charges; each landed strike with a charge deals double damage. */
    RAGE
}
