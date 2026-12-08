package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.HeroStatus;

/** Everything a {@link Player} may look at when choosing to descend or escape. */
public record FloorSnapshot(int floorCleared, int depth, HeroStatus hero, int runGold, boolean nextFloorHasBoss) {
}
