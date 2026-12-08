package io.github.egecan33.galiosden.domain;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.api.Test;

class HeroTest {

    @Test
    void startsFullWithThreeHealthPotionsAndNoRage() {
        Hero hero = new Hero();
        assertEquals(new HeroStatus(100, 100, 3, 0, 0), hero.status());
        assertTrue(hero.isAlive());
    }

    @Test
    void healthPotionAtFullHpIsRefusedAndKept() {
        Hero hero = new Hero();
        DrinkResult result = hero.drink(Potion.HEALTH, 1);
        assertEquals(new DrinkResult.Refused(Refusal.ALREADY_FULL_HEALTH), result);
        assertEquals(3, hero.healthPotions());
        assertEquals(100, hero.hp());
    }

    @Test
    void healthPotionHealIsCappedAtMaxHp() {
        Hero hero = new Hero();
        hero.takeDamage(20);
        DrinkResult result = hero.drink(Potion.HEALTH, 1);
        assertEquals(new DrinkResult.Healed(20, 100, 2), result);
        assertEquals(100, hero.hp());
    }

    @Test
    void healthPotionHealsTheDepthScaledAmount() {
        Hero hero = new Hero();
        hero.takeDamage(90);
        assertEquals(new DrinkResult.Healed(59, 69, 2), hero.drink(Potion.HEALTH, 3));
    }

    @Test
    void healthPotionWithEmptyBagIsRefused() {
        Hero hero = new Hero(100, 0, 0);
        hero.takeDamage(50);
        assertEquals(new DrinkResult.Refused(Refusal.NO_HEALTH_POTION), hero.drink(Potion.HEALTH, 1));
        assertEquals(50, hero.hp());
    }

    @Test
    void ragePotionAddsThreeChargesAndStacks() {
        Hero hero = new Hero(100, 0, 2);
        assertEquals(new DrinkResult.Enraged(3, 1), hero.drink(Potion.RAGE, 1));
        assertEquals(new DrinkResult.Enraged(6, 0), hero.drink(Potion.RAGE, 1));
        assertEquals(new DrinkResult.Refused(Refusal.NO_RAGE_POTION), hero.drink(Potion.RAGE, 1));
        assertEquals(6, hero.rageCharges());
    }

    @Test
    void rageChargesDoubleStrikesAndRunOut() {
        Hero hero = new Hero(100, 0, 1);
        hero.drink(Potion.RAGE, 1);
        assertEquals(new Strike(40, true), hero.strike(20));
        assertEquals(2, hero.rageCharges());
        assertEquals(new Strike(20, true), hero.strike(10));
        assertEquals(new Strike(16, true), hero.strike(8));
        assertEquals(0, hero.rageCharges());
        assertEquals(new Strike(30, false), hero.strike(30));
    }

    @Test
    void damageClampsAtZeroAndKills() {
        Hero hero = new Hero();
        hero.takeDamage(150);
        assertEquals(0, hero.hp());
        assertFalse(hero.isAlive());
    }

    @Test
    void fallingSetsHpToZero() {
        Hero hero = new Hero();
        hero.fall();
        assertFalse(hero.isAlive());
    }

    @Test
    void collectingLootFillsTheBag() {
        Hero hero = new Hero();
        hero.collect(new Loot(1, 1));
        assertEquals(4, hero.healthPotions());
        assertEquals(1, hero.ragePotions());
        assertInstanceOf(DrinkResult.Enraged.class, hero.drink(Potion.RAGE, 1));
    }
}
