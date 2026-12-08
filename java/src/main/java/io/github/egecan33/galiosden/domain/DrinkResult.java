package io.github.egecan33.galiosden.domain;

/** What happened when the hero reached for a potion. */
public sealed interface DrinkResult {

    /** @param restored HP actually gained after the max-HP cap */
    record Healed(int restored, int hpNow, int potionsLeft) implements DrinkResult {
    }

    record Enraged(int chargesNow, int potionsLeft) implements DrinkResult {
    }

    /** The potion was not drunk and stays in the bag. */
    record Refused(Refusal reason) implements DrinkResult {
    }
}
