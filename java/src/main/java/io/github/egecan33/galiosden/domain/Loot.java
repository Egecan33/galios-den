package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Dice;

/** Potions dropped by a kill. */
public record Loot(int healthPotions, int ragePotions) {

    public static final Loot NONE = new Loot(0, 0);

    public Loot {
        if (healthPotions < 0 || ragePotions < 0) {
            throw new IllegalArgumentException("loot cannot be negative");
        }
    }

    /** Rolls both drops independently: health first, then rage. */
    public static Loot roll(Dice dice, int depth) {
        int health = dice.chance(Balance.healthPotionDropPercent(depth)) ? 1 : 0;
        int rage = dice.chance(Balance.RAGE_POTION_DROP_PERCENT) ? 1 : 0;
        return new Loot(health, rage);
    }

    public boolean isEmpty() {
        return healthPotions == 0 && ragePotions == 0;
    }
}
