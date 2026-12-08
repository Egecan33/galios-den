package io.github.egecan33.galiosden.game;

import java.util.Arrays;
import java.util.Optional;

/** The numbered combat menu of the console edition. */
public enum CombatAction {
    ATTACK(1, "Attack"),
    DRINK_HEALTH(2, "Drink health potion"),
    DRINK_RAGE(3, "Drink rage potion"),
    RUN(4, "Run"),
    BEG(5, "Beg forgiveness");

    private final int number;
    private final String label;

    CombatAction(int number, String label) {
        this.number = number;
        this.label = label;
    }

    public int number() {
        return number;
    }

    public String label() {
        return label;
    }

    public static Optional<CombatAction> byNumber(int number) {
        return Arrays.stream(values()).filter(action -> action.number == number).findFirst();
    }
}
