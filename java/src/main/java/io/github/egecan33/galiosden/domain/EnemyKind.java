package io.github.egecan33.galiosden.domain;

/** The rows of the enemy table in {@code docs/GAME_RULES.md}. */
public enum EnemyKind {
    COMMON("Common"),
    GOLD_RAT("Gold Rat"),
    SERVANT_OF_GALIO("Servant of Galio"),
    ONE_HIT_MONK("One-Hit Monk"),
    GATEKEEPER_GALIO("Gatekeeper Galio");

    private final String label;

    EnemyKind(String label) {
        this.label = label;
    }

    public String label() {
        return label;
    }
}
