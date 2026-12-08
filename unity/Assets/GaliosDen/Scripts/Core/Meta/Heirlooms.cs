using System;
using System.Collections.Generic;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The five boss relics; see unity/DESIGN.md. Saved by name, so new ones go at the end.</summary>
    public enum HeirloomId
    {
        Gatekey,
        HexThread,
        ColossusMarrow,
        ShadeCloak,
        KeepersLantern,
    }

    public sealed class HeirloomInfo
    {
        internal HeirloomInfo(HeirloomId id, string name, BossId source, string effectText)
        {
            Id = id;
            Name = name;
            Source = source;
            EffectText = effectText;
        }

        public HeirloomId Id { get; }

        public string Name { get; }

        /// <summary>The boss whose first defeat gives the family this heirloom.</summary>
        public BossId Source { get; }

        public string EffectText { get; }
    }

    public static class HeirloomCatalog
    {
        /// <summary>Colossus Marrow: flat max HP for every heir, added before gene percentages.</summary>
        public const int ColossusMarrowHp = 12;

        /// <summary>Hex Thread: extra time on Sigils, Chants and the rune door.</summary>
        public const double HexThreadTimeScale = 1.25;

        /// <summary>Keeper's Lantern: Focus pips already filled as every run starts.</summary>
        public const int LanternStartingFocus = 1;

        /// <summary>Keeper's Lantern: run gold, in percent, added to the other gold bonuses.</summary>
        public const int LanternRunGoldPercent = 10;

        private static readonly HeirloomInfo[] Heirlooms =
        {
            new HeirloomInfo(HeirloomId.Gatekey, "Gatekey", BossId.Galio,
                "Once per run, walk past a non-boss enemy"),
            new HeirloomInfo(HeirloomId.HexThread, "Hex Thread", BossId.Hexmother,
                "Feints flash purple as they start; Sigils and Chants get 25% more time"),
            new HeirloomInfo(HeirloomId.ColossusMarrow, "Colossus Marrow", BossId.Colossus,
                "+12 max HP for every heir"),
            new HeirloomInfo(HeirloomId.ShadeCloak, "Shade Cloak", BossId.ShadeKnight,
                "Once per run, a lethal hit leaves you at 1 HP"),
            new HeirloomInfo(HeirloomId.KeepersLantern, "Keeper's Lantern", BossId.FirstKeeper,
                "Every heir starts with one extra Focus pip filled, and run gold +10%"),
        };

        public static IReadOnlyList<HeirloomInfo> All => Heirlooms;

        public static HeirloomInfo Get(HeirloomId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Heirlooms.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Heirlooms[index];
        }

        /// <summary>The heirloom a boss guards, or null for an enemy that is not a boss.</summary>
        public static HeirloomId? ForBoss(BossId boss)
        {
            foreach (var heirloom in Heirlooms)
            {
                if (heirloom.Source == boss) return heirloom.Id;
            }

            return null;
        }
    }

    /// <summary>An heirloom the family owns and the heir who brought it home.</summary>
    public readonly struct HeirloomFind
    {
        public HeirloomFind(HeirloomId heirloom, int heirId)
        {
            Heirloom = heirloom;
            HeirId = heirId;
        }

        public HeirloomId Heirloom { get; }

        /// <summary>Id of the heir in the family tree.</summary>
        public int HeirId { get; }
    }

    /// <summary>The family's relics. Each is found once and kept forever.</summary>
    public sealed class Heirlooms
    {
        private readonly List<HeirloomFind> _found = new List<HeirloomFind>();

        /// <summary>In the order they were found.</summary>
        public IReadOnlyList<HeirloomFind> Found => _found;

        public bool Has(HeirloomId heirloom) => FoundBy(heirloom).HasValue;

        /// <summary>Id of the heir who found it, or null while the family lacks it.</summary>
        public int? FoundBy(HeirloomId heirloom)
        {
            foreach (var find in _found)
            {
                if (find.Heirloom == heirloom) return find.HeirId;
            }

            return null;
        }

        public IEnumerable<HeirloomId> Owned()
        {
            foreach (var find in _found) yield return find.Heirloom;
        }

        /// <summary>Gives the family an heirloom. Returns false when it already had it.</summary>
        public bool Grant(HeirloomId heirloom, int heirId)
        {
            if (Has(heirloom)) return false;
            _found.Add(new HeirloomFind(heirloom, heirId));
            return true;
        }
    }
}
