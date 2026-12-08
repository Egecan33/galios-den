package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.Balance;

/** A floor of the den: five encounters, the last one being Gatekeeper Galio on every third floor. */
public record Floor(int number) {

    public Floor {
        if (number < 1) {
            throw new IllegalArgumentException("floors start at 1, got " + number);
        }
    }

    public static Floor first() {
        return new Floor(1);
    }

    public Floor next() {
        return new Floor(number + 1);
    }

    public int encounters() {
        return Balance.ENCOUNTERS_PER_FLOOR;
    }

    public boolean hasBoss() {
        return Balance.isBossFloor(number);
    }

    public boolean isBossEncounter(int encounter) {
        if (encounter < 1 || encounter > encounters()) {
            throw new IllegalArgumentException("encounter " + encounter + " is not on a floor of " + encounters());
        }
        return hasBoss() && encounter == encounters();
    }
}
