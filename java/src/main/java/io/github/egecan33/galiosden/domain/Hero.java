package io.github.egecan33.galiosden.domain;

/** The player's character: HP, a bag of potions and rage charges. */
public final class Hero {

    private final int maxHp;
    private int hp;
    private int healthPotions;
    private int ragePotions;
    private int rageCharges;

    /** A fresh hero with the starting stats from the rules. */
    public Hero() {
        this(Balance.HERO_MAX_HP, Balance.STARTING_HEALTH_POTIONS, Balance.STARTING_RAGE_POTIONS);
    }

    public Hero(int maxHp, int healthPotions, int ragePotions) {
        if (maxHp < 1 || healthPotions < 0 || ragePotions < 0) {
            throw new IllegalArgumentException("invalid hero stats");
        }
        this.maxHp = maxHp;
        this.hp = maxHp;
        this.healthPotions = healthPotions;
        this.ragePotions = ragePotions;
    }

    /** Turns an attack roll into landed damage, spending a rage charge if the hero has one. */
    public Strike strike(int roll) {
        if (rageCharges > 0) {
            rageCharges--;
            return new Strike(roll * Balance.RAGE_DAMAGE_MULTIPLIER, true);
        }
        return new Strike(roll, false);
    }

    public DrinkResult drink(Potion potion, int depth) {
        return switch (potion) {
            case HEALTH -> drinkHealth(Balance.healAmount(depth));
            case RAGE -> drinkRage();
        };
    }

    private DrinkResult drinkHealth(int healAmount) {
        if (healthPotions == 0) {
            return new DrinkResult.Refused(Refusal.NO_HEALTH_POTION);
        }
        if (hp >= maxHp) {
            return new DrinkResult.Refused(Refusal.ALREADY_FULL_HEALTH);
        }
        int restored = Math.min(healAmount, maxHp - hp);
        hp += restored;
        healthPotions--;
        return new DrinkResult.Healed(restored, hp, healthPotions);
    }

    private DrinkResult drinkRage() {
        if (ragePotions == 0) {
            return new DrinkResult.Refused(Refusal.NO_RAGE_POTION);
        }
        ragePotions--;
        rageCharges += Balance.RAGE_CHARGES_PER_POTION;
        return new DrinkResult.Enraged(rageCharges, ragePotions);
    }

    public void takeDamage(int damage) {
        if (damage < 0) {
            throw new IllegalArgumentException("damage cannot be negative: " + damage);
        }
        hp = Math.max(0, hp - damage);
    }

    /** Ends the hero outright (Galio refuses mercy). */
    public void fall() {
        hp = 0;
    }

    public void collect(Loot loot) {
        healthPotions += loot.healthPotions();
        ragePotions += loot.ragePotions();
    }

    public boolean isAlive() {
        return hp > 0;
    }

    public int hp() {
        return hp;
    }

    public int maxHp() {
        return maxHp;
    }

    public int healthPotions() {
        return healthPotions;
    }

    public int ragePotions() {
        return ragePotions;
    }

    public int rageCharges() {
        return rageCharges;
    }

    public HeroStatus status() {
        return new HeroStatus(hp, maxHp, healthPotions, ragePotions, rageCharges);
    }
}
