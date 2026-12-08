package io.github.egecan33.galiosden.game;

import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.random.Range;
import java.util.List;

/**
 * Everything a {@link Player} may look at before choosing a combat action.
 *
 * @param heroAttack the hero's attack roll at this depth, before rage
 * @param options    the actions on the menu for this enemy (Run or Beg, never both)
 */
public record CombatSnapshot(Progress progress, HeroStatus hero, EnemyStatus enemy, Range heroAttack, List<CombatAction> options) {

    public CombatSnapshot {
        options = List.copyOf(options);
    }
}
