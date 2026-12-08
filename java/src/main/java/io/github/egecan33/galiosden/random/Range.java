package io.github.egecan33.galiosden.random;

/**
 * An inclusive integer range {@code [min, max]}, the shape of every roll in the rules.
 *
 * @param min lowest value, inclusive
 * @param max highest value, inclusive
 */
public record Range(int min, int max) {

    public Range {
        if (min > max) {
            throw new IllegalArgumentException("min " + min + " is greater than max " + max);
        }
    }

    public boolean contains(int value) {
        return value >= min && value <= max;
    }

    @Override
    public String toString() {
        return min + "-" + max;
    }
}
