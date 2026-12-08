using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Gear
{
    /// <summary>What happened when an item reached the family: kept, or turned into shards.</summary>
    public sealed class GearGrant
    {
        internal GearGrant(GearItem item, bool isDuplicate, int shards)
        {
            Item = item;
            IsDuplicate = isDuplicate;
            ShardsGained = shards;
        }

        /// <summary>The item. For a new find this is the very object now in the stash; for a duplicate, the one the family already owns.</summary>
        public GearItem Item { get; }

        /// <summary>The family already owned this base in this rarity, so the copy became shards.</summary>
        public bool IsDuplicate { get; }

        public bool IsNew => !IsDuplicate;

        public int ShardsGained { get; }
    }

    /// <summary>Pity counters of the shrine, kept in the save.</summary>
    public readonly struct ShrinePity
    {
        public ShrinePity(int sinceEpic, int sinceLegendary, int totalPulls)
        {
            SinceEpic = sinceEpic;
            SinceLegendary = sinceLegendary;
            TotalPulls = totalPulls;
        }

        /// <summary>Pulls since the last Epic or Legendary.</summary>
        public int SinceEpic { get; }

        /// <summary>Pulls since the last Legendary.</summary>
        public int SinceLegendary { get; }

        public int TotalPulls { get; }

        /// <summary>Pulls left until an Epic or better is certain (1 means the next pull).</summary>
        public int PullsToEpic => Math.Max(1, ShrineTuning.EpicPity - SinceEpic);

        public int PullsToLegendary => Math.Max(1, ShrineTuning.LegendaryPity - SinceLegendary);
    }

    /// <summary>
    /// The family's gear: a stash with one copy of each item it has found,
    /// the equipped loadout (one per slot, for every heir), the shards and
    /// the shrine's pity. Read it from <see cref="Meta.Progression.Gear"/>;
    /// the verbs are on Progression, which also takes the gold.
    /// </summary>
    public sealed class GearLocker
    {
        private readonly List<GearItem> _stash = new List<GearItem>();
        private readonly GearItem[] _worn = new GearItem[3];
        private int _sinceEpic;
        private int _sinceLegendary;
        private int _totalPulls;

        /// <summary>Every item owned, in the order found.</summary>
        public IReadOnlyList<GearItem> Stash => _stash;

        public int Shards { get; private set; }

        public ShrinePity Pity => new ShrinePity(_sinceEpic, _sinceLegendary, _totalPulls);

        /// <summary>The item worn in the slot, or null.</summary>
        public GearItem Equipped(GearSlot slot) => _worn[(int)slot];

        public GearItem Weapon => _worn[(int)GearSlot.Weapon];

        public GearItem Armor => _worn[(int)GearSlot.Armor];

        public GearItem Charm => _worn[(int)GearSlot.Charm];

        /// <summary>The equipped items, weapon first; empty slots are skipped.</summary>
        public IReadOnlyList<GearItem> Loadout
        {
            get
            {
                var list = new List<GearItem>(3);
                foreach (var item in _worn)
                {
                    if (item != null) list.Add(item);
                }

                return list;
            }
        }

        public bool IsEquipped(GearItem item) => item != null && ReferenceEquals(_worn[(int)item.Slot], item);

        /// <summary>The owned item with this key, or null.</summary>
        public GearItem Find(string key)
        {
            foreach (var item in _stash)
            {
                if (item.Key == key) return item;
            }

            return null;
        }

        public GearItem Find(GearBaseInfo info, GearRarity rarity) => Find(GearItem.KeyOf(info.Id, rarity));

        /// <summary>The owned copy of an item (matched by base and rarity), or null.</summary>
        public GearItem Owned(GearItem item) => item == null ? null : Find(item.Key);

        public bool Owns(GearItem item) => Owned(item) != null;

        /// <summary>The owned item of the slot with the most power, or null. What "equip best" picks.</summary>
        public GearItem BestFor(GearSlot slot)
        {
            GearItem best = null;
            foreach (var item in _stash)
            {
                if (item.Slot != slot) continue;
                if (best == null || item.Power > best.Power || (item.Power == best.Power && item.Rarity > best.Rarity)) best = item;
            }

            return best;
        }

        // Mutators: Progression calls them so every change is saved.

        /// <summary>Puts an item in the stash; a second copy of the same base and rarity turns into shards.</summary>
        internal GearGrant Add(GearItem item)
        {
            var owned = Owned(item);
            if (owned != null)
            {
                int shards = GearTuning.DuplicateShards(item.Rarity);
                Shards += shards;
                return new GearGrant(owned, true, shards);
            }

            _stash.Add(item);
            return new GearGrant(item, false, 0);
        }

        internal bool Equip(GearItem item)
        {
            var owned = Owned(item);
            if (owned == null) return false;
            _worn[(int)owned.Slot] = owned;
            return true;
        }

        internal bool Unequip(GearSlot slot)
        {
            if (_worn[(int)slot] == null) return false;
            _worn[(int)slot] = null;
            return true;
        }

        /// <summary>Removes the item and returns the shards it gave; -1 when it is not owned.</summary>
        internal int Salvage(GearItem item)
        {
            var owned = Owned(item);
            if (owned == null) return -1;
            if (IsEquipped(owned)) _worn[(int)owned.Slot] = null;
            _stash.Remove(owned);
            int shards = GearTuning.SalvageShards(owned.Rarity)
                + (int)Math.Floor(GearTuning.ShardsSpent(owned.Rarity, owned.Level) * GearTuning.SalvageRefund);
            Shards += shards;
            return shards;
        }

        internal GearCheck CheckLevelUp(GearItem item)
        {
            var owned = Owned(item);
            if (owned == null) return GearCheck.NotOwned;
            if (owned.IsMaxLevel) return GearCheck.Maxed;
            return Shards >= owned.NextLevelCost.Value ? GearCheck.Ok : GearCheck.NeedsShards;
        }

        internal bool LevelUp(GearItem item)
        {
            if (CheckLevelUp(item) != GearCheck.Ok) return false;
            var owned = Owned(item);
            Shards -= owned.NextLevelCost.Value;
            owned.Level++;
            return true;
        }

        /// <summary>Counts a pull's rarity into the pity counters.</summary>
        internal void CountPull(GearRarity rarity)
        {
            _totalPulls++;
            if (rarity == GearRarity.Legendary)
            {
                _sinceEpic = 0;
                _sinceLegendary = 0;
            }
            else if (rarity == GearRarity.Epic)
            {
                _sinceEpic = 0;
                _sinceLegendary++;
            }
            else
            {
                _sinceEpic++;
                _sinceLegendary++;
            }
        }

        /// <summary>Restores saved state; used by the save mapper.</summary>
        internal void Restore(IEnumerable<GearItem> stash, IEnumerable<string> equippedKeys, int shards, int sinceEpic, int sinceLegendary, int totalPulls)
        {
            _stash.Clear();
            Array.Clear(_worn, 0, _worn.Length);
            foreach (var item in stash)
            {
                if (item != null && Owned(item) == null) _stash.Add(item);
            }

            foreach (var key in equippedKeys)
            {
                var item = Find(key);
                if (item != null) _worn[(int)item.Slot] = item;
            }

            Shards = Math.Max(0, shards);
            _sinceEpic = Math.Max(0, Math.Min(ShrineTuning.EpicPity - 1, sinceEpic));
            _sinceLegendary = Math.Max(0, Math.Min(ShrineTuning.LegendaryPity - 1, sinceLegendary));
            _totalPulls = Math.Max(0, totalPulls);
        }

        internal void AddShards(int shards) => Shards += Math.Max(0, shards);
    }

    /// <summary>Why a gear action can or cannot happen, for the button and its hint.</summary>
    public enum GearCheck
    {
        Ok,
        NotOwned,
        Maxed,
        NeedsShards,
    }
}
