using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Gear
{
    public enum PackId
    {
        CryptCache,
        ForgeCrate,
        PlateChest,
        RoyalCoffer,
    }

    /// <summary>Why a pack can or cannot be bought.</summary>
    public enum PackCheck
    {
        Ok,

        /// <summary>The boss it needs has not fallen to the family yet.</summary>
        Locked,

        NeedsGold,
    }

    /// <summary>
    /// A fixed-price bundle with a guarantee. Its free slots roll at the
    /// shrine's rates; if no item reaches <see cref="GuaranteeFloor"/>, one
    /// random slot is rolled again at that floor. Packs do not touch the
    /// shrine's pity. The odds are data: <see cref="SlotOdds"/> and
    /// <see cref="BestOdds"/> are what the pack card shows.
    /// </summary>
    public sealed class PackInfo
    {
        private readonly GearSlot?[] _slots;

        internal PackInfo(PackId id, string name, string summary, int price, BossId requires, GearRarity floor, params GearSlot?[] slots)
        {
            Id = id;
            Name = name;
            Summary = summary;
            Price = price;
            RequiredBoss = requires;
            GuaranteeFloor = floor;
            _slots = slots;
        }

        public PackId Id { get; }

        public string Name { get; }

        /// <summary>One line for the card, such as "3 items, one Uncommon or better".</summary>
        public string Summary { get; }

        /// <summary>Gold.</summary>
        public int Price { get; }

        /// <summary>The boss the family must have beaten once.</summary>
        public BossId RequiredBoss { get; }

        /// <summary>The pack holds at least one item of this rarity or better.</summary>
        public GearRarity GuaranteeFloor { get; }

        /// <summary>The slot each item is drawn from; null means any slot.</summary>
        public IReadOnlyList<GearSlot?> Slots => _slots;

        public int ItemCount => _slots.Length;

        /// <summary>Percent chance of each rarity (Common to Legendary) for one free slot: the shrine's rates.</summary>
        public IReadOnlyList<double> SlotOdds => ShrineRates();

        /// <summary>
        /// Percent chance that the best item of the pack is each rarity. The
        /// guarantee moves the chance of "nothing good enough" onto its floor
        /// and above in the rates' proportions.
        /// </summary>
        public IReadOnlyList<double> BestOdds
        {
            get
            {
                var p = ShrineRates();
                int f = (int)GuaranteeFloor;
                int n = ItemCount;
                double below = 0;
                for (int i = 0; i < f; i++) below += p[i] / 100.0;
                double none = Math.Pow(below, n);
                double upper = 0;
                for (int i = f; i < GearRarities.Count; i++) upper += p[i] / 100.0;
                var best = new double[GearRarities.Count];
                double cumulative = 0;
                for (int r = 0; r < GearRarities.Count; r++)
                {
                    double before = Math.Pow(cumulative, n);
                    cumulative += p[r] / 100.0;
                    if (r < f) continue;
                    best[r] = 100.0 * (Math.Pow(cumulative, n) - before + none * (p[r] / 100.0) / upper);
                }

                return best;
            }
        }

        /// <summary>Chance, in percent, that the pack holds an item of <paramref name="rarity"/> or better.</summary>
        public double ChanceOfAtLeast(GearRarity rarity)
        {
            var best = BestOdds;
            double total = 0;
            for (int r = (int)rarity; r < GearRarities.Count; r++) total += best[r];
            return total;
        }

        private static double[] ShrineRates()
        {
            var rates = new double[GearRarities.Count];
            for (int i = 0; i < rates.Length; i++) rates[i] = ShrineTuning.RatePercent[i];
            return rates;
        }
    }

    /// <summary>What a bought pack held.</summary>
    public sealed class PackResult
    {
        internal PackResult(PackInfo pack, IReadOnlyList<GearGrant> grants)
        {
            Pack = pack;
            Grants = grants;
        }

        public PackInfo Pack { get; }

        public int GoldSpent => Pack.Price;

        public IReadOnlyList<GearGrant> Grants { get; }

        public int ShardsGained
        {
            get
            {
                int total = 0;
                foreach (var grant in Grants) total += grant.ShardsGained;
                return total;
            }
        }
    }

    public static class PackCatalog
    {
        private static readonly PackInfo[] Packs =
        {
            new PackInfo(PackId.CryptCache, "Crypt Cache", "3 items, one Uncommon or better", 250,
                BossId.Galio, GearRarity.Uncommon, null, null, null),
            new PackInfo(PackId.ForgeCrate, "Forge Crate", "2 weapons, one Rare or better", 500,
                BossId.Hexmother, GearRarity.Rare, GearSlot.Weapon, GearSlot.Weapon),
            new PackInfo(PackId.PlateChest, "Plate Chest", "3 armors, one Rare or better", 700,
                BossId.Colossus, GearRarity.Rare, GearSlot.Armor, GearSlot.Armor, GearSlot.Armor),
            new PackInfo(PackId.RoyalCoffer, "Royal Coffer", "5 items, one Epic or better", 1500,
                BossId.ShadeKnight, GearRarity.Epic, null, null, null, null, null),
        };

        public static IReadOnlyList<PackInfo> All => Packs;

        public static PackInfo Get(PackId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Packs.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Packs[index];
        }

        /// <summary>Rolls a pack's items; the locker is the caller's to fill.</summary>
        internal static List<GearItem> Roll(PackInfo pack, IRandom random)
        {
            if (pack == null) throw new ArgumentNullException(nameof(pack));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var items = new List<GearItem>(pack.ItemCount);
            bool good = false;
            foreach (var slot in pack.Slots)
            {
                var item = GearRoller.Roll(ShrineTuning.RateWeights, GearRarity.Common, slot, random);
                if (item.Rarity >= pack.GuaranteeFloor) good = true;
                items.Add(item);
            }

            if (!good)
            {
                int index = random.Range(0, items.Count - 1);
                items[index] = GearRoller.Roll(ShrineTuning.RateWeights, pack.GuaranteeFloor, pack.Slots[index], random);
            }

            return items;
        }
    }
}
