using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Model
{
    /// <summary>
    /// An enemy in one encounter. Its <see cref="EnemyTraits"/> decide how it
    /// swings, how it takes a hit and how it heals; subclasses only set the
    /// stat line. The run never switches on kind.
    /// </summary>
    public abstract class Enemy
    {
        private bool _quickNext;

        protected Enemy(EnemyDefinition definition, int floor, int depth, int maxHp)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            Floor = floor;
            Depth = depth;
            MaxHp = maxHp;
            Hp = maxHp;
        }

        public EnemyDefinition Definition { get; }

        public EnemyTraits Traits => Definition.Traits;

        public string Name => Definition.Name;

        public Archetype Archetype => Definition.Archetype;

        public EnemyKind Kind => Definition.Kind;

        public int Floor { get; }

        public int Depth { get; }

        public int MaxHp { get; }

        public int Hp { get; private set; }

        public bool IsDead => Hp <= 0;

        /// <summary>HP left as a share of max HP, 0 to 1: boss phases and the Bargain read it.</summary>
        public double HpShare => (double)Hp / MaxHp;

        public virtual bool IsBoss => false;

        public virtual int GoldReward => Balance.GoldReward(Kind, Floor);

        /// <summary>Plans the next windup: rhythm, combo follow-ups, feints, hidden rings and heavy slams.</summary>
        public SwingPlan PlanSwing(IRandom random)
        {
            var t = Traits;
            double windup = Balance.WindupSeconds(Depth) * t.WindupScale;
            if (t.WindupJitter > 0) windup *= 1 + (random.NextDouble() * 2 - 1) * t.WindupJitter;

            bool quick = _quickNext;
            _quickNext = false;
            if (quick) windup *= Balance.QuickFollowUpScale;
            windup = Math.Max(Balance.MinSwingSeconds, windup);

            bool feint = !quick && Chance(random, t.FeintPercent);
            // A feint is followed by the real swing, fast; a combo swing by its twin.
            if (feint || (t.Combo && !quick)) _quickNext = true;
            bool hidden = Chance(random, t.HiddenPercent);
            bool heavy = !feint && Chance(random, t.HeavyPercent);
            return new SwingPlan(windup, heavy, feint, hidden);
        }

        public int RollAttack(IRandom random) => Math.Max(1, (int)Math.Round(BaseAttack(random) * Traits.AttackScale));

        /// <summary>
        /// The den's roll: the first edition's range squeezed toward its middle
        /// by <paramref name="spread"/> (1 keeps it, 0 always rolls the middle),
        /// so one unlucky roll does not decide a fight.
        /// </summary>
        public int RollAttack(IRandom random, double spread)
        {
            double middle = (AttackLow + AttackHigh) / 2.0;
            double half = (AttackHigh - AttackLow) / 2.0 * Math.Max(0, Math.Min(1, spread));
            int low = (int)Math.Round(middle - half);
            int high = Math.Max(low, (int)Math.Round(middle + half));
            return Math.Max(1, (int)Math.Round(random.Range(low, high) * Traits.AttackScale));
        }

        /// <summary>The lowest attack roll, before traits.</summary>
        public abstract int AttackLow { get; }

        /// <summary>The highest attack roll, before traits.</summary>
        public abstract int AttackHigh { get; }

        protected abstract int BaseAttack(IRandom random);

        /// <summary>The enemy's say in the judgement: dodgers can turn a Good into a miss.</summary>
        public StrikeJudgement Filter(StrikeJudgement judgement, IRandom random) =>
            judgement == StrikeJudgement.Good && Chance(random, Traits.DodgePercent) ? StrikeJudgement.Whiff : judgement;

        /// <summary>Armor: only part of a Good hit gets through.</summary>
        public int AdjustIncoming(int damage, StrikeJudgement judgement)
        {
            if (judgement != StrikeJudgement.Good || Traits.GoodDamagePercent >= 100) return damage;
            return Math.Max(1, damage * Traits.GoodDamagePercent / 100);
        }

        /// <summary>Damage a thorny enemy deals back when struck with a Good.</summary>
        public int ThornsDamage(StrikeJudgement judgement) =>
            Traits.Thorns && judgement == StrikeJudgement.Good ? Balance.ThornsDamage(Depth) : 0;

        /// <summary>Called as a windup starts. Returns HP healed.</summary>
        public int Regenerate() => Traits.RegenPercent > 0 && !IsDead ? Heal(Math.Max(1, MaxHp * Traits.RegenPercent / 100)) : 0;

        /// <summary>Called after the enemy hits the hero. Returns HP healed.</summary>
        public int Drain(int damageDealt) => Traits.Vampiric && !IsDead ? Heal(damageDealt) : 0;

        public int TakeDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int dealt = Math.Min(amount, Hp);
            Hp -= dealt;
            return dealt;
        }

        /// <summary>Wardens' Wrath: a boss rising into the pact's last phase heals; returns HP restored.</summary>
        internal int Rally(int amount) => IsDead ? 0 : Heal(amount);
        /// <summary>A Deathless elite gets up with a share of its max HP. Returns its HP now.</summary>
        internal int Rise(int percent)
        {
            Hp = Math.Max(1, MaxHp * percent / 100);
            return Hp;
        }

        private int Heal(int amount)
        {
            int healed = Math.Min(amount, MaxHp - Hp);
            Hp += healed;
            return healed;
        }

        protected static int Scaled(int hp, EnemyTraits traits) => Math.Max(1, (int)Math.Round(hp * traits.HpScale));

        private static bool Chance(IRandom random, int percent) =>
            percent > 0 && (percent >= 100 || random.Percent(percent));

        public override string ToString() => $"{Name} ({Hp}/{MaxHp})";
    }

    /// <summary>Common enemies, the Gold Rat and the Servant of Galio share one stat line, scaled by their traits.</summary>
    public sealed class StandardEnemy : Enemy
    {
        public StandardEnemy(EnemyDefinition definition, int floor, int depth, IRandom random)
            : base(definition, floor, depth, Scaled(random.Range(Balance.CommonHpMin(depth), Balance.CommonHpMax(depth)), definition.Traits))
        {
        }

        public override int AttackLow => Balance.CommonAttackMin;

        public override int AttackHigh => Balance.CommonAttackMax(Depth);

        protected override int BaseAttack(IRandom random) =>
            random.Range(Balance.CommonAttackMin, Balance.CommonAttackMax(Depth));
    }

    /// <summary>One HP, a crushing counter, and only a Perfect strike lands.</summary>
    public sealed class OneHitMonk : Enemy
    {
        public OneHitMonk(int floor, int depth)
            : base(EnemyCatalog.Monk, floor, depth, 1)
        {
        }

        public override int AttackLow => Balance.MonkAttack(Floor);

        public override int AttackHigh => Balance.MonkAttack(Floor);

        protected override int BaseAttack(IRandom random) => Balance.MonkAttack(Floor);
    }

    /// <summary>A boss of a third floor. Every servant met since the last boss fed it 75 HP.</summary>
    public class Boss : Enemy
    {
        public Boss(EnemyDefinition definition, int floor, int depth, int servantsMet)
            : base(definition, floor, depth, Balance.BossHp(depth, servantsMet, definition.Traits.HpScale))
        {
            ServantsMet = servantsMet;
        }

        /// <summary>How many servants fed this boss's HP.</summary>
        public int ServantsMet { get; }

        public override bool IsBoss => true;

        public override int AttackLow => Balance.GalioAttackMin;

        public override int AttackHigh => Balance.GalioAttackMax(Depth);

        protected override int BaseAttack(IRandom random) =>
            random.Range(Balance.GalioAttackMin, Balance.GalioAttackMax(Depth));

        public static Boss Create(EnemyKind kind, int floor, int depth, int servantsMet) =>
            kind == EnemyKind.Galio
                ? new GatekeeperGalio(floor, depth, servantsMet)
                : new Boss(EnemyCatalog.BossDefinition(kind), floor, depth, servantsMet);
    }

    /// <summary>The first and best-known boss: slower windups, a third of them heavy slams.</summary>
    public sealed class GatekeeperGalio : Boss
    {
        public GatekeeperGalio(int floor, int depth, int servantsMet)
            : base(EnemyCatalog.Galio, floor, depth, servantsMet)
        {
        }
    }
}
