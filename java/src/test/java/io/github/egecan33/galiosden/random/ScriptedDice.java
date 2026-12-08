package io.github.egecan33.galiosden.random;

import java.util.ArrayDeque;
import java.util.Arrays;
import java.util.Deque;

/**
 * Test double: returns pre-scripted values in order. Every value must fall inside the
 * range that the rules ask for, so a wrong formula fails loudly instead of passing silently.
 */
public final class ScriptedDice implements Dice {

    private final Deque<Integer> values = new ArrayDeque<>();

    public ScriptedDice(int... values) {
        Arrays.stream(values).forEach(this.values::addLast);
    }

    public ScriptedDice then(int... more) {
        Arrays.stream(more).forEach(values::addLast);
        return this;
    }

    @Override
    public int roll(int min, int max) {
        if (values.isEmpty()) {
            throw new IllegalStateException("ScriptedDice ran out of values; asked for [" + min + ", " + max + "]");
        }
        int value = values.removeFirst();
        if (value < min || value > max) {
            throw new IllegalStateException("Scripted value " + value + " is outside [" + min + ", " + max + "]");
        }
        return value;
    }

    public int remaining() {
        return values.size();
    }
}
