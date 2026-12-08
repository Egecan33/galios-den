package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Range;

/**
 * Every number and formula from {@code docs/GAME_RULES.md}, in one place. Divisions are integer
 * divisions, exactly as the rules write them. {@code depth} is the number of encounters started
 * in the run (1 for the first), {@code floor} starts at 1.
 */
public final class Balance {

    // Hero
    public static final int HERO_MAX_HP = 100;
    public static final int STARTING_HEALTH_POTIONS = 3;
    public static final int STARTING_RAGE_POTIONS = 0;
    public static final int RAGE_CHARGES_PER_POTION = 3;
    public static final int RAGE_DAMAGE_MULTIPLIER = 2;

    // Run shape
    public static final int ENCOUNTERS_PER_FLOOR = 5;
    public static final int BOSS_FLOOR_INTERVAL = 3;

    // Encounter odds from floor 2 on (percent)
    public static final int MONK_PERCENT = 8;
    public static final int SERVANT_PERCENT = 10;

    // Enemies
    public static final int MONK_HP = 1;
    public static final int GALIO_HP_PER_SERVANT = 75;
    public static final int MERCY_PERCENT = 50;

    // Loot
    public static final int RAGE_POTION_DROP_PERCENT = 12;

    private Balance() {
    }

    /** Hero attack roll: {@code [8, 42 + depth / 3]}. */
    public static Range heroAttack(int depth) {
        return new Range(8, 42 + depth / 3);
    }

    /** Health potion heal before the max-HP cap: {@code 40 + 19 * (depth / 3)}. */
    public static int healAmount(int depth) {
        return 40 + 19 * (depth / 3);
    }

    /** HP of Common, Gold Rat and Servant of Galio: {@code [20 + depth, 82 + 2 * depth]}. */
    public static Range commonHp(int depth) {
        return new Range(20 + depth, 82 + 2 * depth);
    }

    /** Attack of Common, Gold Rat and Servant of Galio: {@code [6, 26 + depth]}. */
    public static Range commonAttack(int depth) {
        return new Range(6, 26 + depth);
    }

    /** The One-Hit Monk's fixed counter: {@code 5 * (floor + 1)^2}. */
    public static int monkAttack(int floor) {
        return 5 * (floor + 1) * (floor + 1);
    }

    /** Gatekeeper Galio's HP: {@code 185 + 5 * depth + 75 * servantsMet}. */
    public static int galioHp(int depth, int servantsMet) {
        return 185 + 5 * depth + GALIO_HP_PER_SERVANT * servantsMet;
    }

    /** Gatekeeper Galio's attack: {@code [10, 23 + 2 * depth]}. */
    public static Range galioAttack(int depth) {
        return new Range(10, 23 + 2 * depth);
    }

    /** Gold for a kill: a per-kind multiplier times the floor number. */
    public static int goldOnKill(EnemyKind kind, int floor) {
        int perFloor = switch (kind) {
            case COMMON, SERVANT_OF_GALIO -> 10;
            case GOLD_RAT -> 30;
            case ONE_HIT_MONK -> 50;
            case GATEKEEPER_GALIO -> 150;
        };
        return perFloor * floor;
    }

    /** Health potion drop chance after a kill: {@code max(10, 47 - 2 * (depth / 3))} percent. */
    public static int healthPotionDropPercent(int depth) {
        return Math.max(10, 47 - 2 * (depth / 3));
    }

    /** Floors 3, 6, 9, ... end with Gatekeeper Galio. */
    public static boolean isBossFloor(int floor) {
        return floor % BOSS_FLOOR_INTERVAL == 0;
    }
}
