using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Gear
{
    /// <summary>The shrine's prices and odds. Gold only, no timers.</summary>
    public static class ShrineTuning
    {
        /// <summary>Gold for one pull.</summary>
        public const int SinglePullCost = 80;

        /// <summary>Gold for ten pulls at once: 15% off, with one Rare or better guaranteed.</summary>
        public const int TenPullCost = 680;

        public const int TenPulls = 10;

        /// <summary>A ten-pull holds at least one item of this rarity or better.</summary>
        public const GearRarity TenPullFloor = GearRarity.Rare;

        /// <summary>Rates in percent: Common 50, Uncommon 30, Rare 14, Epic 5, Legendary 1.</summary>
        public static readonly IReadOnlyList<int> RatePercent = new[] { 50, 30, 14, 5, 1 };

        /// <summary>The same rates as weights per mille (what <see cref="GearRoller"/> takes).</summary>
        internal static readonly IReadOnlyList<int> RateWeights = new[] { 500, 300, 140, 50, 10 };

        /// <summary>An Epic or better is certain within this many pulls without one.</summary>
        public const int EpicPity = 20;

        /// <summary>A Legendary is certain within this many pulls without one.</summary>
        public const int LegendaryPity = 60;

        /// <summary>Gold for a batch of 1 or 10 pulls.</summary>
        public static int CostFor(int pulls)
        {
            if (pulls == 1) return SinglePullCost;
            if (pulls == TenPulls) return TenPullCost;
            throw new ArgumentOutOfRangeException(nameof(pulls), pulls, "The shrine sells 1 or 10 pulls.");
        }
    }

    /// <summary>Why a pull came out as it did, besides the plain rates.</summary>
    public enum PullGuarantee
    {
        None,

        /// <summary>The ten-pull's Rare or better.</summary>
        TenPull,

        /// <summary>The 20th pull without an Epic.</summary>
        EpicPity,

        /// <summary>The 60th pull without a Legendary.</summary>
        LegendaryPity,
    }

    /// <summary>Why a shrine pull can or cannot happen.</summary>
    public enum ShrineCheck
    {
        Ok,
        NeedsGold,
    }

    /// <summary>One pull: the item, whether it became shards, and which guarantee (if any) made it.</summary>
    public sealed class ShrinePull
    {
        internal ShrinePull(GearGrant grant, GearRarity rarity, PullGuarantee guarantee)
        {
            Grant = grant;
            Rarity = rarity;
            Guarantee = guarantee;
        }

        public GearGrant Grant { get; }

        /// <summary>The item pulled (the owned copy when it was a duplicate).</summary>
        public GearItem Item => Grant.Item;

        public GearRarity Rarity { get; }

        public bool IsDuplicate => Grant.IsDuplicate;

        public int ShardsGained => Grant.ShardsGained;

        public PullGuarantee Guarantee { get; }
    }

    /// <summary>A batch of pulls, in the order they were made.</summary>
    public sealed class ShrineResult
    {
        internal ShrineResult(IReadOnlyList<ShrinePull> pulls, int goldSpent, ShrinePity pityAfter)
        {
            Pulls = pulls;
            GoldSpent = goldSpent;
            PityAfter = pityAfter;
        }

        public IReadOnlyList<ShrinePull> Pulls { get; }

        public int GoldSpent { get; }

        /// <summary>Shards from duplicates in this batch.</summary>
        public int ShardsGained
        {
            get
            {
                int total = 0;
                foreach (var pull in Pulls) total += pull.ShardsGained;
                return total;
            }
        }

        public GearRarity Best
        {
            get
            {
                var best = GearRarity.Common;
                foreach (var pull in Pulls)
                {
                    if (pull.Rarity > best) best = pull.Rarity;
                }

                return best;
            }
        }

        public ShrinePity PityAfter { get; }
    }

    /// <summary>The gacha. Pulls draw from the shrine's rates; pity makes the long dry spells end.</summary>
    public static class Shrine
    {
        /// <summary>
        /// Makes <paramref name="pulls"/> (1 or 10) pulls into the locker:
        /// each rolls its rarity, then a base; the 20th pull without an Epic
        /// is Epic or better and the 60th without a Legendary is Legendary;
        /// a ten-pull ends in a Rare or better if it had none. A guaranteed
        /// pull keeps the rates' proportions above its floor. Gold is the
        /// caller's: see <see cref="Meta.Progression.PullShrine"/>.
        /// </summary>
        internal static ShrineResult Pull(GearLocker locker, int pulls, IRandom random)
        {
            if (locker == null) throw new ArgumentNullException(nameof(locker));
            if (random == null) throw new ArgumentNullException(nameof(random));
            int cost = ShrineTuning.CostFor(pulls);
            var made = new List<ShrinePull>(pulls);
            bool rarePlus = false;
            for (int i = 0; i < pulls; i++)
            {
                var pity = locker.Pity;
                var floor = GearRarity.Common;
                var guarantee = PullGuarantee.None;
                if (pity.SinceLegendary + 1 >= ShrineTuning.LegendaryPity)
                {
                    floor = GearRarity.Legendary;
                    guarantee = PullGuarantee.LegendaryPity;
                }
                else if (pity.SinceEpic + 1 >= ShrineTuning.EpicPity)
                {
                    floor = GearRarity.Epic;
                    guarantee = PullGuarantee.EpicPity;
                }
                else if (pulls == ShrineTuning.TenPulls && i == pulls - 1 && !rarePlus)
                {
                    floor = ShrineTuning.TenPullFloor;
                    guarantee = PullGuarantee.TenPull;
                }

                var item = GearRoller.Roll(ShrineTuning.RateWeights, floor, null, random);
                locker.CountPull(item.Rarity);
                if (item.Rarity >= ShrineTuning.TenPullFloor) rarePlus = true;
                var grant = locker.Add(item);
                made.Add(new ShrinePull(grant, item.Rarity, guarantee));
            }

            return new ShrineResult(made, cost, locker.Pity);
        }
    }
}
