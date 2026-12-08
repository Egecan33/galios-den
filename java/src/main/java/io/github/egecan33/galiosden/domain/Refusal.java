package io.github.egecan33.galiosden.domain;

/** Why the rules turned an action down. A refused action costs nothing and the player chooses again. */
public enum Refusal {
    NO_HEALTH_POTION,
    ALREADY_FULL_HEALTH,
    NO_RAGE_POTION,
    CANNOT_FLEE_GALIO,
    ONLY_GALIO_HEARS_BEGGING
}
