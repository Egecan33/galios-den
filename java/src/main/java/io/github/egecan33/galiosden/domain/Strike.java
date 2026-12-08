package io.github.egecan33.galiosden.domain;

/**
 * A landed hero attack.
 *
 * @param damage the damage dealt, already doubled when raging
 * @param raging whether a rage charge was spent on it
 */
public record Strike(int damage, boolean raging) {
}
