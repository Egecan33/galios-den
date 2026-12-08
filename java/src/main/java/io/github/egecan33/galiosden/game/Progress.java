package io.github.egecan33.galiosden.game;

/**
 * Where an encounter sits in the run.
 *
 * @param floor     floor number, from 1
 * @param encounter encounter on the floor, 1 to 5
 * @param depth     encounters started in the run so far, this one included
 */
public record Progress(int floor, int encounter, int depth) {

    public Progress {
        if (floor < 1 || encounter < 1 || depth < 1) {
            throw new IllegalArgumentException("floor, encounter and depth start at 1");
        }
    }
}
