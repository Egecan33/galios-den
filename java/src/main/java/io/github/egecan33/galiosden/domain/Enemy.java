package io.github.egecan33.galiosden.domain;

import io.github.egecan33.galiosden.random.Dice;
import io.github.egecan33.galiosden.random.Range;
import java.util.Objects;

/**
 * Something the hero fights. Stats are rolled once, when the {@link EnemyCatalog} spawns it;
 * the subclasses only differ where the rules make them differ.
 */
public abstract sealed class Enemy permits CommonEnemy, GoldRat, ServantOfGalio, OneHitMonk, GatekeeperGalio {

    private final String name;
    private final int maxHp;
    private final Range attack;
    private int hp;

    protected Enemy(String name, int maxHp, Range attack) {
        if (maxHp < 1) {
            throw new IllegalArgumentException("an enemy needs at least 1 HP, got " + maxHp);
        }
        this.name = Objects.requireNonNull(name);
        this.maxHp = maxHp;
        this.attack = Objects.requireNonNull(attack);
        this.hp = maxHp;
    }

    public abstract EnemyKind kind();

    /** The enemy's retaliation for one exchange. */
    public int rollAttack(Dice dice) {
        return dice.roll(attack);
    }

    /** Only Gatekeeper Galio is a boss: he cannot be fled from and he can be begged. */
    public boolean isBoss() {
        return false;
    }

    public final int goldOnKill(int floor) {
        return Balance.goldOnKill(kind(), floor);
    }

    public final void takeDamage(int damage) {
        if (damage < 0) {
            throw new IllegalArgumentException("damage cannot be negative: " + damage);
        }
        hp = Math.max(0, hp - damage);
    }

    public final boolean isDefeated() {
        return hp == 0;
    }

    public final String name() {
        return name;
    }

    public final int hp() {
        return hp;
    }

    public final int maxHp() {
        return maxHp;
    }

    public final Range attackRange() {
        return attack;
    }

    public final EnemyStatus status() {
        return new EnemyStatus(name, kind(), hp, maxHp, attack);
    }

    @Override
    public String toString() {
        return name + " (" + hp + "/" + maxHp + " HP, hits " + attack + ")";
    }
}
