package io.github.egecan33.galiosden.random;

import java.util.List;

/**
 * The single source of randomness for a run. Everything random in the rules (rolls, encounter
 * picks, loot, Galio's mercy) goes through one {@code Dice}, so a seed plus an input sequence
 * always replays the same run.
 */
@FunctionalInterface
public interface Dice {

    /** A uniform integer in {@code [min, max]}, both ends inclusive. */
    int roll(int min, int max);

    default int roll(Range range) {
        return roll(range.min(), range.max());
    }

    /** True with the given probability in percent (0 never, 100 always). */
    default boolean chance(int percent) {
        return roll(1, 100) <= percent;
    }

    /** A uniformly chosen element of a non-empty list. */
    default <T> T pick(List<T> options) {
        if (options.isEmpty()) {
            throw new IllegalArgumentException("cannot pick from an empty list");
        }
        return options.get(roll(0, options.size() - 1));
    }
}
