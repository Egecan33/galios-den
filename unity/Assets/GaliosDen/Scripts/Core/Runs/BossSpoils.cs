using System;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Runs
{
    /// <summary>
    /// What a felled boss leaves the heir for the rest of the descent: a little
    /// attack and a draught of health. The deep floors grow faster than a
    /// built heir, and this is the in-run growth that keeps pace
    /// (unity/DESIGN.md, "The family's legacy", and docs/BALANCE.md, "Depth and the wall").
    /// Not in the Boss Rush, whose run is nothing but bosses, nor in the first edition; a sworn pact takes them away.
    /// </summary>
    public readonly struct BossSpoils
    {
        /// <summary>Attack added to both ends of the roll for every boss felled in the descent.</summary>
        public const int Attack = 8;

        /// <summary>Share of max HP healed when a boss falls.</summary>
        public const double HealShare = 0.5;

        /// <summary>Blight at which a sworn pact leaves no spoils at all.</summary>
        public const int BlightThatTakesAll = 10;

        /// <summary>Share of the spoils left under a pact of <paramref name="blight"/>.</summary>
        public static double ShareAt(int blight) => Math.Max(0, 1 - Math.Max(0, blight) / (double)BlightThatTakesAll);

        public BossSpoils(BossId? boss, int attack, int healed)
        {
            Boss = boss;
            AttackGained = attack;
            Healed = healed;
        }

        public BossId? Boss { get; }

        public int AttackGained { get; }

        /// <summary>HP actually healed (less when the heir was nearly whole).</summary>
        public int Healed { get; }
    }

    public sealed partial class Run
    {
        /// <summary>A boss fell and left its spoils (see <see cref="BossSpoils"/>).</summary>
        public event Action<BossSpoils> SpoilsTaken;

        /// <summary>Bosses that left spoils in this run (since it was opened; a continued descent counts from there).</summary>
        public int SpoilsCount { get; private set; }

        /// <summary>
        /// Share of the spoils bosses leave in this run: none in the Boss Rush or the first edition,
        /// and a sworn pact takes a tenth of them per Blight, all of them from Blight
        /// <see cref="BossSpoils.BlightThatTakesAll"/> (the Pact stays the maxed house's challenge).
        /// </summary>
        public double SpoilsShare => _legacy || IsBossRush ? 0 : BossSpoils.ShareAt(Profile.Pact?.Blight ?? 0);

        private void TakeSpoils(BossId? boss)
        {
            double share = SpoilsShare;
            if (share <= 0) return;
            int attack = (int)Math.Round(BossSpoils.Attack * share, MidpointRounding.AwayFromZero);
            if (attack > 0) Hero.AddAttack(attack);
            int before = Hero.Hp;
            Hero.Heal((int)Math.Round(Hero.MaxHp * BossSpoils.HealShare * share, MidpointRounding.AwayFromZero));
            SpoilsCount++;
            SpoilsTaken?.Invoke(new BossSpoils(boss, attack, Hero.Hp - before));
        }
    }
}
