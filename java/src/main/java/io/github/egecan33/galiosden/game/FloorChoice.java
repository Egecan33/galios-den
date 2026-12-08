package io.github.egecan33.galiosden.game;

import java.util.Arrays;
import java.util.Optional;

/** The choice after the last encounter of a floor. */
public enum FloorChoice {
    DESCEND(1, "Descend to the next floor"),
    ESCAPE(2, "Escape and bank your gold");

    private final int number;
    private final String label;

    FloorChoice(int number, String label) {
        this.number = number;
        this.label = label;
    }

    public int number() {
        return number;
    }

    public String label() {
        return label;
    }

    public static Optional<FloorChoice> byNumber(int number) {
        return Arrays.stream(values()).filter(choice -> choice.number == number).findFirst();
    }
}
