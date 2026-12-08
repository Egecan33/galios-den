package io.github.egecan33.galiosden.domain;

import static io.github.egecan33.galiosden.domain.Archetype.BIRD;
import static io.github.egecan33.galiosden.domain.Archetype.BRUTE;
import static io.github.egecan33.galiosden.domain.Archetype.CASTER;
import static io.github.egecan33.galiosden.domain.Archetype.HUMANOID;
import static io.github.egecan33.galiosden.domain.Archetype.RAT;
import static io.github.egecan33.galiosden.domain.Archetype.SPIDER;
import static io.github.egecan33.galiosden.domain.Archetype.SPIRIT;
import static io.github.egecan33.galiosden.domain.Archetype.UNDEAD;
import static io.github.egecan33.galiosden.domain.RosterEntry.common;

import io.github.egecan33.galiosden.random.Dice;
import java.util.List;
import java.util.Objects;

/** Spawns enemies: the curated roster plus the encounter odds from the rules. */
public final class EnemyCatalog {

    /** The original v1 roster, curated: third-party characters and one slur removed. */
    public static final List<RosterEntry> COMMON_ROSTER = List.of(
            common("Skeletons", UNDEAD),
            common("Baby Zombie", UNDEAD),
            common("Zombie", UNDEAD),
            common("Ghoul", UNDEAD),
            common("Vampire", UNDEAD),
            common("Raging Warrior", HUMANOID),
            common("Faceless Assassin", HUMANOID),
            common("Slasher", HUMANOID),
            common("Warden", HUMANOID),
            common("Con-man", HUMANOID),
            common("Wanderer", HUMANOID),
            common("Yourself but Better", HUMANOID),
            common("Wisp", SPIRIT),
            common("Phantom", SPIRIT),
            common("Dancing Demons", SPIRIT),
            common("Shock Wizard", CASTER),
            common("Earth Wizard", CASTER),
            common("Fire Wizard", CASTER),
            common("Windcaster Wizard", CASTER),
            common("Craving Giant Rat", RAT),
            common("Silver Rat", RAT),
            new RosterEntry(GoldRat.NAME, RAT, EnemyKind.GOLD_RAT),
            common("Oversized Spider", SPIDER),
            common("Ninja Flamingo", BIRD),
            common("Giant Penguin", BIRD),
            common("Hungry Cyclops", BRUTE),
            common("Grump", BRUTE),
            common("Mutant", BRUTE));

    private final Dice dice;

    public EnemyCatalog(Dice dice) {
        this.dice = Objects.requireNonNull(dice);
    }

    /**
     * The enemy for a slot that is not the boss. Floor 1 only uses the Common roster; from floor 2
     * on a d100 decides: 1-8 One-Hit Monk, 9-18 Servant of Galio, otherwise the roster.
     */
    public Enemy regular(int floor, int depth) {
        if (floor == 1) {
            return fromRoster(depth);
        }
        int roll = dice.roll(1, 100);
        if (roll <= Balance.MONK_PERCENT) {
            return new OneHitMonk(floor);
        }
        if (roll <= Balance.MONK_PERCENT + Balance.SERVANT_PERCENT) {
            return new ServantOfGalio(dice.roll(Balance.commonHp(depth)), Balance.commonAttack(depth));
        }
        return fromRoster(depth);
    }

    /** Gatekeeper Galio; his stats are fixed by depth and the servants met since the last Galio. */
    public GatekeeperGalio boss(int depth, int servantsMet) {
        return new GatekeeperGalio(Balance.galioHp(depth, servantsMet), Balance.galioAttack(depth));
    }

    private Enemy fromRoster(int depth) {
        RosterEntry entry = dice.pick(COMMON_ROSTER);
        int hp = dice.roll(Balance.commonHp(depth));
        return switch (entry.kind()) {
            case GOLD_RAT -> new GoldRat(hp, Balance.commonAttack(depth));
            case COMMON -> new CommonEnemy(entry.name(), entry.archetype(), hp, Balance.commonAttack(depth));
            default -> throw new IllegalStateException("not a roster kind: " + entry.kind());
        };
    }
}
