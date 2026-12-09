using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// How the bots read a den event's card. Every choice is weighed in
    /// floor-gold (what <c>1 * floor</c> coins are worth; a prize pays that
    /// times <see cref="Rules.DenBalance.RoomGoldScale"/>): HP counts for more the
    /// less of it is left, a trial is worth its prize times the pilot's
    /// chance, danger scares a clumsy pilot more than a sharp one, and odds
    /// are taken at face value. A choice whose cost cannot be paid is never
    /// taken; walking on is worth nothing, so a bot only acts when it pays.
    /// </summary>
    public static class DenEventBot
    {
        /// <summary>The bot never lets a choice take it under this share of max HP, or under the share at which it would drink or leave.</summary>
        public const double FloorHpShare = 0.3;

        /// <summary>What a card's <c>n * floor</c> prize pays in coins per floor, per n.</summary>
        private const double Prize = Rules.DenBalance.RoomGoldScale;

        private static double HpFloor(BotPolicy policy) =>
            Math.Max(FloorHpShare, Math.Max(policy.TopUpBelowHp, policy.EscapeBelowHp) + 0.05);

        /// <summary>The choice of the card in play that is worth the most; the first one on a tie.</summary>
        public static int Choose(Run run, PilotSkill skill, BotPolicy policy)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (run.Phase != RunPhase.Crossroads) throw new InvalidOperationException("No den event is in play.");
            var card = run.CurrentEvent;
            int best = -1;
            double bestWorth = double.NegativeInfinity;
            for (int i = 0; i < card.Options.Count; i++)
            {
                var option = card.Options[i];
                if (!option.Available) continue;
                double worth = Worth(option.Info, run, card, skill, policy);
                if (worth > bestWorth + 1e-9)
                {
                    best = i;
                    bestWorth = worth;
                }
            }

            if (best < 0) throw new InvalidOperationException($"{card.Title} has no choice this hero can take.");
            return best;
        }

        /// <summary>A choice in floor-gold: its cost, then its outcomes weighted by the odds.</summary>
        public static double Worth(DenChoiceInfo choice, Run run, DenEvent card, PilotSkill skill, BotPolicy policy)
        {
            double worth = 0;
            foreach (var cost in choice.Cost)
            {
                worth += cost.Kind == DenEffectKind.GoldShare
                    ? -run.ShareCost(cost.Amount) / (double)Math.Max(1, run.Floor)
                    : Worth(cost, run, card, skill, policy);
            }

            double win = 0, lose = 0;
            foreach (var effect in choice.Win) win += Worth(effect, run, card, skill, policy);
            foreach (var effect in choice.Lose) lose += Worth(effect, run, card, skill, policy);
            double odds = choice.Odds / 100.0;
            return worth + odds * win + (1 - odds) * lose;
        }

        /// <summary>0 for a pilot that never misses, 1 for the Novice.</summary>
        public static double Clumsiness(PilotSkill skill) => Math.Max(0, Math.Min(1, skill.TimingNoise / PilotSkill.Novice.TimingNoise));

        private static double Worth(DenEffect effect, Run run, DenEvent card, PilotSkill skill, BotPolicy policy)
        {
            var hero = run.Hero;
            int floor = Math.Max(1, run.Floor);
            double share = hero.HpShare;
            double hpPoint = share < 0.4 ? 5 : share < 0.7 ? 2.5 : 1.2;
            double clumsy = Clumsiness(skill);
            double fear = 0.2 + 1.8 * clumsy;
            int n = effect.Amount;
            switch (effect.Kind)
            {
                case DenEffectKind.Gold: return n * Prize;
                case DenEffectKind.Pay: return -n;
                case DenEffectKind.GoldShare: return -(run.Gold * n / 100.0) / floor;
                case DenEffectKind.Heal: return Math.Min(n, (1 - share) * 100) * hpPoint;
                case DenEffectKind.Hurt:
                    if (share - n / 100.0 < HpFloor(policy)) return -1000;
                    return -n * hpPoint * 1.5;
                case DenEffectKind.HealthPotion:
                    // A flask is worth what it heals: more to an Alchemist, less to the Fanged, most to an empty bag.
                    return run.Profile.NoEventPotions ? 0 : n * (hero.HealthPotions < 2 ? 50 : 34) * run.Profile.PotionHealScale;
                case DenEffectKind.RagePotion:
                    return run.Profile.NoEventPotions ? 0 : n * 14;
                case DenEffectKind.Attack: return n * 8;
                case DenEffectKind.Focus: return n * 3;
                case DenEffectKind.FloorGold: return n * 0.35;
                case DenEffectKind.FloorDanger: return -n * fear;
                case DenEffectKind.FloorDamage: return -n * fear;
                case DenEffectKind.SealGate:
                    // No way out at this floor's gate: nothing to a bot that would go on anyway, everything to one that meant to leave here.
                    if (floor >= policy.TargetFloor) return -1000;
                    return share < policy.EscapeBelowHp + 0.2 ? -80 : -10 * clumsy;
                case DenEffectKind.RunDamage: return -n * fear * 3;
                case DenEffectKind.RunKillGold: return n * 1.2;
                case DenEffectKind.BindShade: return n * 10;
                case DenEffectKind.Vow:
                {
                    bool stagger = false;
                    foreach (var deed in card.Vow.Deeds) stagger |= deed == DenDeed.Stagger;
                    double chance = (0.99 - 0.65 * clumsy) * (stagger ? 1 - 0.6 * clumsy : 1);
                    double prize = DenEventTuning.VowGoldPerFloor * Prize + 28 * DenEventTuning.VowHealthPotions;
                    return chance * prize - (1 - chance) * DenEventTuning.VowBrokenHurtPercent * hpPoint * 1.5;
                }

                case DenEffectKind.Trial:
                    return (DenTrialKind)n == DenTrialKind.Untouched
                        ? Math.Max(0.03, 0.9 - 1.5 * clumsy) * (DenEventTuning.UntouchedGoldPerFloor * Prize + 14)
                        : (1 - 0.7 * clumsy) * DenEventTuning.PerfectsGoldPerFloor * Prize;
                default: return 0;
            }
        }
    }
}
