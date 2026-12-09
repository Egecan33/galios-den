using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Gear
{
    /// <summary>Who dropped a piece of gear.</summary>
    public enum DropSource
    {
        /// <summary>Any enemy that is not an elite or a boss.</summary>
        Common,

        /// <summary>An elite: drops more often, never Common.</summary>
        Elite,

        /// <summary>A boss: always drops, never below Rare.</summary>
        Boss,
    }

    /// <summary>Picks rarities and bases from weights; the one dice-roll of gear, shared by drops, the shrine and packs.</summary>
    public static class GearRoller
    {
        /// <summary>
        /// A rarity from weights (any positive integers, five of them), never
        /// below <paramref name="floor"/>: the weights under the floor are
        /// dropped and the rest keep their proportions.
        /// </summary>
        public static GearRarity RollRarity(IReadOnlyList<int> weights, GearRarity floor, IRandom random)
        {
            if (weights == null) throw new ArgumentNullException(nameof(weights));
            if (random == null) throw new ArgumentNullException(nameof(random));
            int total = 0;
            for (int i = (int)floor; i < GearRarities.Count; i++) total += Math.Max(0, weights[i]);
            if (total <= 0) return floor;
            int roll = random.Range(1, total);
            for (int i = (int)floor; i < GearRarities.Count; i++)
            {
                roll -= Math.Max(0, weights[i]);
                if (roll <= 0) return (GearRarity)i;
            }

            return GearRarity.Legendary;
        }

        /// <summary>A base uniformly from the slot, or from all 24 when <paramref name="slot"/> is null.</summary>
        public static GearBaseInfo PickBase(GearSlot? slot, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var pool = slot.HasValue ? GearCatalog.For(slot.Value) : GearCatalog.All;
            return pool[random.Range(0, pool.Count - 1)];
        }

        /// <summary>A new item: the rarity first, then the base, then whether it is shiny (at the base odds).</summary>
        public static GearItem Roll(IReadOnlyList<int> weights, GearRarity floor, GearSlot? slot, IRandom random) =>
            Roll(weights, floor, slot, random, GearShiny.Chance(0));

        /// <summary>As above, with the shiny odds given (a pact's Blight leans them, see <see cref="GearShiny.Chance"/>).</summary>
        public static GearItem Roll(IReadOnlyList<int> weights, GearRarity floor, GearSlot? slot, IRandom random, double shinyChance)
        {
            var rarity = RollRarity(weights, floor, random);
            var info = PickBase(slot, random);
            return new GearItem(info, rarity, 0, GearShiny.Roll(random, shinyChance));
        }
    }

    /// <summary>
    /// The shiny roll: every item from every source (drops, the first find,
    /// the shrine, packs) has the same small chance to be shiny, leaned a
    /// little by the pact's Blight and capped. The numbers live in
    /// <see cref="GearTuning"/>; docs/BALANCE.md ("Shiny items") shows when a
    /// family meets its first.
    /// </summary>
    public static class GearShiny
    {
        /// <summary>The chance an item is shiny at this Blight: 1 in 40, up 2% of itself per point, at most 1.5 times.</summary>
        public static double Chance(int blight) =>
            GearTuning.ShinyChance * Math.Min(GearTuning.ShinyLeanCap, 1 + GearTuning.ShinyLeanPerBlight * Math.Max(0, blight));

        /// <summary>One draw: true when the item is shiny.</summary>
        public static bool Roll(IRandom random, double chance) => chance > 0 && random.NextDouble() >= 1 - chance;
    }

    /// <summary>
    /// What an enemy leaves besides gold: how often gear drops, and how rare
    /// it is. Commons rarely drop gear; elites more often with an Uncommon
    /// floor; bosses always, with a Rare floor. Deeper floors move the odds
    /// up. A run keeps the finds like gold: they reach the stash on an escape
    /// and are lost on a fall.
    /// </summary>
    public static class GearDrops
    {
        public const int CommonPercent = 3;

        /// <summary>
        /// The first kill of every descent drops an item, and a fall still
        /// sends that first find home (it is the run's keepsake): a new player
        /// who dies on floor 1 still walks back into the Hall with something
        /// to wear. Only the drop chance is skipped; the rarity rolls as usual.
        /// </summary>
        public const bool FirstKillDrops = true;

        public const int ElitePercent = 30;

        public const int BossPercent = 100;

        /// <summary>Chance, in whole percent, that a kill of this source drops gear.</summary>
        public static int Percent(DropSource source)
        {
            switch (source)
            {
                case DropSource.Common: return CommonPercent;
                case DropSource.Elite: return ElitePercent;
                case DropSource.Boss: return BossPercent;
                default: throw new ArgumentOutOfRangeException(nameof(source), source, null);
            }
        }

        /// <summary>The lowest rarity a drop of this source can be.</summary>
        public static GearRarity Floor(DropSource source)
        {
            switch (source)
            {
                case DropSource.Common: return GearRarity.Common;
                case DropSource.Elite: return GearRarity.Uncommon;
                case DropSource.Boss: return GearRarity.Rare;
                default: throw new ArgumentOutOfRangeException(nameof(source), source, null);
            }
        }

        // Weights per mille (Common, Uncommon, Rare, Epic, Legendary) by biome band.
        private static readonly int[][] Bands =
        {
            new[] { 760, 205, 32, 3, 0 },     // floors 1 to 3
            new[] { 600, 290, 95, 14, 1 },    // floors 4 to 6
            new[] { 440, 330, 170, 53, 7 },   // floors 7 to 9
            new[] { 320, 340, 230, 95, 15 },  // floors 10 to 12
            new[] { 220, 320, 280, 150, 30 }, // floors 13 and deeper
        };

        /// <summary>The rarity weights (per mille, before any floor) on a floor: deeper floors shift the odds up.</summary>
        public static IReadOnlyList<int> Weights(int floor) => Bands[Band(floor)];

        public static int Band(int floor) => Math.Max(0, Math.Min(Bands.Length - 1, (Math.Max(1, floor) - 1) / 3));

        /// <summary>The odds of each rarity for a source on a floor, in percent, floor applied.</summary>
        public static double[] Odds(DropSource source, int floor)
        {
            var weights = Weights(floor);
            int start = (int)Floor(source);
            double total = 0;
            for (int i = start; i < GearRarities.Count; i++) total += weights[i];
            var odds = new double[GearRarities.Count];
            for (int i = start; i < GearRarities.Count; i++) odds[i] = 100.0 * weights[i] / total;
            return odds;
        }

        /// <summary>One kill's roll: null when nothing drops. Draws one number first, more only when something drops.</summary>
        public static GearItem Roll(DropSource source, int floor, IRandom random) => Roll(source, floor, random, 0);

        /// <summary>
        /// As <see cref="Roll(DropSource, int, IRandom)"/>, with the rarity odds
        /// leaned rarer by a pact's loot shift (see <see cref="Meta.PactRules.ShiftWeights"/>);
        /// the chance to drop at all is unchanged.
        /// </summary>
        public static GearItem Roll(DropSource source, int floor, IRandom random, double rarityShift) => Roll(source, floor, random, rarityShift, false);

        /// <summary>
        /// As above; with <paramref name="firstFind"/> the kill always drops
        /// (the first kill of a descent: see <see cref="FirstKillDrops"/>).
        /// </summary>
        public static GearItem Roll(DropSource source, int floor, IRandom random, double rarityShift, bool firstFind) =>
            Roll(source, floor, random, rarityShift, firstFind, 0);

        /// <summary>As above; <paramref name="blight"/> leans the shiny odds (see <see cref="GearShiny.Chance"/>).</summary>
        public static GearItem Roll(DropSource source, int floor, IRandom random, double rarityShift, bool firstFind, int blight)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (!firstFind && !random.Percent(Percent(source))) return null;
            return GearRoller.Roll(Meta.PactRules.ShiftWeights(Weights(floor), rarityShift), Floor(source), null, random, GearShiny.Chance(blight));
        }
    }
}
