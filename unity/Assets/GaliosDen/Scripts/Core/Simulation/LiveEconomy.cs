using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>A month of a daily player, from the founder: what the runs earned and what the live side added.</summary>
    public sealed class LiveMonth
    {
        public int Runs { get; internal set; }

        public int Days { get; internal set; }

        /// <summary>Gold from runs and feats, plus what selling spare gear brought.</summary>
        public int RunGold { get; internal set; }

        /// <summary>Shards from duplicates the runs banked and from salvaging spares.</summary>
        public int RunShards { get; internal set; }

        /// <summary>Gold the live side paid (deeds, the Hearth).</summary>
        public int LiveGold { get; internal set; }

        /// <summary>What every reward item would sell for: the most reward gear can turn into gold.</summary>
        public int LiveItemGold { get; internal set; }

        /// <summary>Shards the live side paid, and from duplicate reward items.</summary>
        public int LiveShards { get; internal set; }

        public int Sigils { get; internal set; }

        public int Rank { get; internal set; }

        public int DeedsClaimed { get; internal set; }

        public int GiftsClaimed { get; internal set; }

        public double GoldUplift => RunGold <= 0 ? 0 : (LiveGold + LiveItemGold) / (double)RunGold;

        public double ShardUplift => RunShards <= 0 ? 0 : LiveShards / (double)RunShards;
    }

    /// <summary>
    /// The economy guard: plays a daily player's month through the family
    /// simulator. The player comes every day, plays a set number of
    /// Bloodline runs, claims the Hearth's gift and every finished deed, and
    /// rerolls a deed it cannot finish; the reward ledger then says how much
    /// the live side added on top of the runs.
    /// </summary>
    public static class LiveEconomy
    {
        /// <summary>The daily player's session: about twenty minutes.</summary>
        public const int RunsPerDay = 4;

        public static LiveMonth Month(ulong seed, int days = 28, int runsPerDay = RunsPerDay, bool claim = true)
        {
            var month = new LiveMonth { Days = days };
            var clock = FixedClock.On(2026, 12, 7);
            int itemGold = 0;
            int itemShards = 0;
            int deeds = 0;
            int gifts = 0;

            void CountItems(IEnumerable<RewardResult> results)
            {
                foreach (var r in results)
                {
                    foreach (var grant in r.Items)
                    {
                        itemShards += grant.ShardsGained;
                        if (grant.ShardsGained == 0) itemGold += grant.Item.SellValue;
                    }
                }
            }

            var sim = FamilySimulator.Play(seed, PilotSkill.Human, BotPolicy.Sensible(), days * runsPerDay, false, 0,
                (family, index, summary) =>
                {
                    CountItems(summary.Live.RankRewards);
                    if (claim) ClaimAll(family, index);
                    clock.UtcNow = FixedClock.On(2026, 12, 7).UtcNow.AddDays((index + 1) / runsPerDay);
                },
                family => family.Clock = clock);

            void ClaimAll(Progression family, int index)
            {
                family.Live.Refresh();
                if (family.Live.CanClaimHearth)
                {
                    family.Live.ClaimHearth(out var gift);
                    CountItems(gift);
                    gifts++;
                }

                foreach (var deed in new List<DeedState>(family.Live.Deeds.Daily))
                {
                    var paid = family.Live.Claim(deed);
                    if (paid == null) continue;
                    CountItems(paid);
                    deeds++;
                }

                foreach (var deed in new List<DeedState>(family.Live.Deeds.Weekly))
                {
                    var paid = family.Live.Claim(deed);
                    if (paid == null) continue;
                    CountItems(paid);
                    deeds++;
                }

                if (index % runsPerDay == 0 && family.Live.Deeds.CanReroll)
                {
                    for (int slot = 0; slot < family.Live.Deeds.Daily.Count; slot++)
                    {
                        if (family.Live.Deeds.Daily[slot].Done) continue;
                        family.Live.Reroll(slot);
                        break;
                    }
                }

                CountItems(family.Live.TakeTrackRewards());
            }

            foreach (var log in sim.Runs)
            {
                month.RunGold += log.GoldGained + log.SellGold;
                month.RunShards += log.GearShards + log.SalvagedShards;
            }

            var live = sim.Progression.Live;
            month.Runs = sim.Runs.Count;
            month.LiveGold = live.Ledger.Total(RewardKind.Gold);
            month.LiveShards = live.Ledger.Total(RewardKind.Shards) + itemShards;
            month.LiveItemGold = itemGold;
            month.Sigils = live.Ledger.Total(RewardKind.Sigils);
            month.Rank = live.Rank;
            month.DeedsClaimed = deeds;
            month.GiftsClaimed = gifts;
            return month;
        }

        /// <summary>A profile of a family stage with or without the top rank's perks, for the boss bands.</summary>
        public static HeroProfile Profile(Manor manor, IReadOnlyList<GearItem> gear, IEnumerable<HeirloomId> heirlooms, int rank)
        {
            var heir = HeirGenerator.Founder(1, new SeededRandom(1));
            return HeroProfileBuilder.For(heir, "Founder")
                .WithClass(HeroClassId.Knight)
                .WithManor(manor)
                .WithGear(gear)
                .WithHeirlooms(heirlooms ?? Array.Empty<HeirloomId>())
                .WithRankPerks(rank)
                .Build();
        }

        /// <summary>Boss win rates of the half-manor family (the Hexmother) and the late family (the Shade Knight), with the perks of a rank.</summary>
        public static (double hexmother, double shadeKnight) BossBands(int rank, int runs)
        {
            var half = BalanceReport.Batch(Profile(SimFamilies.HalfManor(), SimFamilies.MidGear(), null, rank), PilotSkill.Human, BotPolicy.Pushing(6), runs);
            var late = BalanceReport.Batch(Profile(SimFamilies.FullManor(), SimFamilies.LateGear(), SimFamilies.ThreeHeirlooms, rank), PilotSkill.Human, BotPolicy.Pushing(15), runs, BalanceReport.LateStartFloor);
            return (half.Beats(BossId.Hexmother), late.Beats(BossId.ShadeKnight));
        }
    }
}
