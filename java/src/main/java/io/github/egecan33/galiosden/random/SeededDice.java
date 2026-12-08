package io.github.egecan33.galiosden.random;

import java.util.Random;

/**
 * {@link Dice} backed by {@link java.util.Random}, whose algorithm is fixed by the Java
 * specification, so a seed replays the same run on every JDK.
 */
public final class SeededDice implements Dice {

    private final long seed;
    private final Random random;

    public SeededDice(long seed) {
        this.seed = seed;
        this.random = new Random(seed);
    }

    public long seed() {
        return seed;
    }

    @Override
    public int roll(int min, int max) {
        if (min > max) {
            throw new IllegalArgumentException("min " + min + " is greater than max " + max);
        }
        return min + random.nextInt(max - min + 1);
    }
}
