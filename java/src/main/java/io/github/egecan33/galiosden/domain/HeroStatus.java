package io.github.egecan33.galiosden.domain;

/** Immutable snapshot of the hero, safe to hand to views and players. */
public record HeroStatus(int hp, int maxHp, int healthPotions, int ragePotions, int rageCharges) {

    public boolean isFullHealth() {
        return hp >= maxHp;
    }

    public boolean isRaging() {
        return rageCharges > 0;
    }
}
