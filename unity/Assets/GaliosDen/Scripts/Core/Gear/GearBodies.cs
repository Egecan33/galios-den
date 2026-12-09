using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// What a fall does to gear. The loot the heir carried and each worn item
    /// that is lost stay on the heir's body, on the floor where the heir fell.
    /// Laying that heir's shade to rest finds the body: the best item comes
    /// back for sure, every other item at a chance, and the rest is gone for
    /// good. Recovered items are carried loot again, so they must be banked by
    /// an escape.
    /// </summary>
    public static class GearBodyRules
    {
        /// <summary>Chance, in whole percent, that each worn item stays on the body of a fallen heir.</summary>
        public const int EquippedLossPercent = 30;

        /// <summary>Chance, in whole percent, that each item but the best comes back with the shade.</summary>
        public const int RecoverOtherPercent = 40;

        /// <summary>
        /// True when a worn item cannot be lost: it is the only item the
        /// family owns for its slot, so a fall never leaves a slot with nothing
        /// to wear.
        /// </summary>
        public static bool IsProtected(GearLocker locker, GearItem item)
        {
            if (locker == null) throw new ArgumentNullException(nameof(locker));
            if (item == null) throw new ArgumentNullException(nameof(item));
            int owned = 0;
            foreach (var other in locker.Stash)
            {
                if (other.Slot == item.Slot) owned++;
            }

            return owned <= 1;
        }

        /// <summary>The worn items a fall leaves on the body, one roll each. Does not change the locker.</summary>
        public static List<GearItem> RollLosses(GearLocker locker, IRandom random)
        {
            if (locker == null) throw new ArgumentNullException(nameof(locker));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var lost = new List<GearItem>();
            foreach (var worn in locker.Loadout)
            {
                if (IsProtected(locker, worn)) continue;
                if (random.Percent(EquippedLossPercent)) lost.Add(worn);
            }

            return lost;
        }

        /// <summary>The best item of a body: the most power, then the rarest. Null for an empty body.</summary>
        public static GearItem Best(IReadOnlyList<GearItem> held)
        {
            GearItem best = null;
            if (held == null) return null;
            foreach (var item in held)
            {
                if (best == null || item.Power > best.Power || (item.Power == best.Power && item.Rarity > best.Rarity)) best = item;
            }

            return best;
        }

        /// <summary>What a shade returns from a body: the best item for sure and each other item at <see cref="RecoverOtherPercent"/>.</summary>
        public static List<GearItem> Recover(IReadOnlyList<GearItem> held, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var back = new List<GearItem>();
            var best = Best(held);
            if (best == null) return back;
            foreach (var item in held)
            {
                if (ReferenceEquals(item, best) || random.Percent(RecoverOtherPercent)) back.Add(item);
            }

            return back;
        }
    }

    /// <summary>The gear a fallen heir left where they fell.</summary>
    public sealed class GearBody
    {
        internal GearBody(int heirId, int floor, IEnumerable<GearItem> items)
        {
            HeirId = heirId;
            Floor = floor;
            Items = new List<GearItem>(items);
        }

        /// <summary>The fallen heir's id (<see cref="Heir.Id"/>).</summary>
        public int HeirId { get; }

        /// <summary>The floor the heir fell on.</summary>
        public int Floor { get; }

        /// <summary>Everything the body holds, in the order it was left.</summary>
        public IReadOnlyList<GearItem> Items { get; }

        public int Count => Items.Count;

        /// <summary>The item the shade is sure to give back, or null.</summary>
        public GearItem Best => GearBodyRules.Best(Items);
    }

    /// <summary>Gear a run took from a body by laying its shade to rest.</summary>
    public sealed class GearRecovery
    {
        internal GearRecovery(Heir fallen, IEnumerable<GearItem> items, int heldCount)
        {
            Fallen = fallen;
            Items = new List<GearItem>(items);
            Held = heldCount;
        }

        /// <summary>Whose body it was.</summary>
        public Heir Fallen { get; }

        /// <summary>What came back.</summary>
        public IReadOnlyList<GearItem> Items { get; }

        /// <summary>How many items the body held, so "3 of 5" can be shown.</summary>
        public int Held { get; }

        /// <summary>How many were lost for good.</summary>
        public int LeftBehind => Held - Items.Count;
    }
}
