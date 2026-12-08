package io.github.egecan33.galiosden.game;

/**
 * Dice scripts for whole runs. Per floor-1 encounter the rules roll, in order: roster pick, enemy
 * HP, then per attack the hero roll and the enemy roll, then after a kill the health-potion drop
 * (d100) and the rage-potion drop (d100).
 */
final class Scripts {

    static final int SKELETONS = 0;
    static final int BABY_ZOMBIE = 1;
    static final int ZOMBIE = 2;
    static final int GHOUL = 3;
    static final int GOLD_RAT = 21;
    static final int NO_DROP = 100;

    private Scripts() {
    }

    /**
     * Floor 1, five one-hit kills, each enemy hitting back for 6. Gold: 10 + 30 + 10 + 10 + 10 = 70.
     * The Gold Rat drops a health potion and the third kill drops a rage potion.
     */
    static int[] floorOneSweep() {
        return new int[] {
            SKELETONS, 21, 42, 6, NO_DROP, NO_DROP,  // depth 1
            GOLD_RAT, 22, 42, 6, 1, NO_DROP,        // depth 2, health potion drops
            BABY_ZOMBIE, 23, 43, 6, NO_DROP, 12,    // depth 3, rage potion drops
            ZOMBIE, 24, 43, 6, NO_DROP, NO_DROP,    // depth 4
            GHOUL, 25, 43, 6, NO_DROP, NO_DROP,     // depth 5
        };
    }

    /** One kill for 10 gold, then the second enemy survives the hit and lands 28 on a 24-HP hero. */
    static int[] fallOnSecondEncounter() {
        return new int[] {
            SKELETONS, 21, 42, 6, NO_DROP, NO_DROP,  // depth 1: hero 30 -> 24, +10 gold
            SKELETONS, 22, 8, 28,                   // depth 2: hero 24 -> 0
        };
    }
}
