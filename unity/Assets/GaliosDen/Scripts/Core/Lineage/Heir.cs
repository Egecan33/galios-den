using System;
using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Lineage
{
    /// <summary>How an heir's story ended, or that it has not yet.</summary>
    public enum HeirFate
    {
        /// <summary>Still the family's hope, or a child on offer.</summary>
        Alive,

        Fell,
        Escaped,

        /// <summary>A sibling who was not chosen.</summary>
        StayedHome,

        /// <summary>The next heir was chosen while this one still lived.</summary>
        Retired,
    }

    /// <summary>What the end of a run writes into the heir who ran it.</summary>
    public sealed class HeirEnding
    {
        public HeirEnding(
            HeirFate fate,
            int floor,
            string killer,
            int goldCarried,
            int goldBanked,
            IEnumerable<BossId> bossesDefeated = null,
            IEnumerable<HeirloomId> heirloomsFound = null)
        {
            if (fate != HeirFate.Fell && fate != HeirFate.Escaped)
            {
                throw new ArgumentOutOfRangeException(nameof(fate), fate, "A run ends in a fall or an escape.");
            }

            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            if (goldCarried < 0) throw new ArgumentOutOfRangeException(nameof(goldCarried));
            if (goldBanked < 0) throw new ArgumentOutOfRangeException(nameof(goldBanked));
            Fate = fate;
            Floor = floor;
            Killer = fate == HeirFate.Fell ? killer : null;
            GoldCarried = goldCarried;
            GoldBanked = goldBanked;
            BossesDefeated = new List<BossId>(bossesDefeated ?? Array.Empty<BossId>());
            HeirloomsFound = new List<HeirloomId>(heirloomsFound ?? Array.Empty<HeirloomId>());
        }

        public HeirFate Fate { get; }

        public int Floor { get; }

        /// <summary>Display name of whoever ended a fall, e.g. "The Hexmother". Null on an escape.</summary>
        public string Killer { get; }

        /// <summary>Gold on the heir when the run ended.</summary>
        public int GoldCarried { get; }

        /// <summary>Gold that reached the wallet: all of it on an escape, the Family Vault's share on a fall.</summary>
        public int GoldBanked { get; }

        public IReadOnlyList<BossId> BossesDefeated { get; }

        public IReadOnlyList<HeirloomId> HeirloomsFound { get; }
    }

    /// <summary>
    /// One person in the family tree. Who they are never changes; their fate
    /// is written once, by the <see cref="Bloodline"/>, when their story ends.
    /// </summary>
    public sealed class Heir
    {
        /// <summary>Parent id of the founder and of the Daily Den's guest.</summary>
        public const int NoParent = -1;

        private readonly GeneId[] _genes;
        private readonly GeneId[] _inherited;
        private List<BossId> _bosses = new List<BossId>();
        private List<HeirloomId> _heirlooms = new List<HeirloomId>();

        public Heir(
            int id,
            int parentId,
            int generation,
            string name,
            HeroClassId heroClass,
            IEnumerable<GeneId> genes,
            IEnumerable<GeneId> inheritedGenes,
            Look look)
        {
            if (id < 0) throw new ArgumentOutOfRangeException(nameof(id));
            if (generation < LineageTuning.FirstGeneration) throw new ArgumentOutOfRangeException(nameof(generation));
            if (parentId < NoParent) throw new ArgumentOutOfRangeException(nameof(parentId));
            if ((parentId == NoParent) != (generation == LineageTuning.FirstGeneration))
            {
                throw new ArgumentException("Only a first-generation heir has no parent.", nameof(parentId));
            }

            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("An heir needs a name.", nameof(name));

            _genes = new List<GeneId>(genes ?? Array.Empty<GeneId>()).ToArray();
            _inherited = new List<GeneId>(inheritedGenes ?? Array.Empty<GeneId>()).ToArray();
            ValidateGenes(_genes, _inherited, parentId != NoParent);

            Id = id;
            ParentId = parentId;
            Generation = generation;
            Name = name;
            Class = heroClass;
            Look = look;
        }

        public int Id { get; }

        public int ParentId { get; }

        public int Generation { get; }

        public string Name { get; private set; }

        public HeroClassId Class { get; }

        /// <summary>Zero to three genes. The first one gives the heir an epithet.</summary>
        public IReadOnlyList<GeneId> Genes => _genes;

        /// <summary>Genes the heir shares with the parent, shown as "from Kaan" in the picker.</summary>
        public IReadOnlyList<GeneId> InheritedGenes => _inherited;

        public Look Look { get; }

        public bool HasParent => ParentId != NoParent;

        public HeirFate Fate { get; private set; }

        /// <summary>Floor where a run ended; 0 when there was no run.</summary>
        public int FateFloor { get; private set; }

        /// <summary>Who ended a fall; null otherwise.</summary>
        public string Killer { get; private set; }

        public int GoldCarried { get; private set; }

        public int GoldBanked { get; private set; }

        public IReadOnlyList<BossId> BossesDefeated => _bosses;

        public IReadOnlyList<HeirloomId> HeirloomsFound => _heirlooms;

        /// <summary>
        /// A fallen heir's shade that a descendant beat in the den, which puts
        /// it to rest for good; written as "laid to rest by Ece the Bard".
        /// </summary>
        public bool IsLaidToRest => LaidToRestBy != null;

        /// <summary>Title of the heir who laid this shade to rest; null while it still walks the den.</summary>
        public string LaidToRestBy { get; private set; }

        /// <summary>Gold the heir carried and did not bank: what a fall cost the family.</summary>
        public int GoldLost => Math.Max(0, GoldCarried - GoldBanked);

        /// <summary>The heir's named gene combos, in catalog order.</summary>
        public IReadOnlyList<GeneComboId> Combos => GeneComboCatalog.CombosFor(_genes);

        public HeroClassInfo ClassInfo => HeroClassCatalog.Get(Class);

        /// <summary>From the first gene ("the Giant"), or from the class ("the Bard") without one.</summary>
        public string Epithet => _genes.Length > 0 ? GeneCatalog.Get(_genes[0]).Epithet : "the " + ClassInfo.Name;

        /// <summary>"Kaan the Giant".</summary>
        public string Title => Name + " " + Epithet;

        public bool IsInherited(GeneId gene) => Array.IndexOf(_inherited, gene) >= 0;

        /// <summary>
        /// The heir's story card in one plain paragraph, e.g. "Defne the
        /// Eagle-Eyed, Duelist, generation 4. Beat Gatekeeper Galio. Fell to the
        /// Hexmother on floor 6 with 410 gold."
        /// </summary>
        public string Story()
        {
            var text = new StringBuilder(Title);
            if (_genes.Length > 0) text.Append(", ").Append(ClassInfo.Name);
            text.Append(", generation ").Append(Generation).Append('.');

            if (_bosses.Count > 0)
            {
                var names = new List<string>();
                foreach (var boss in Distinct(_bosses)) names.Add(Prose.MidSentence(BossCatalog.Get(boss).Name));
                text.Append(" Beat ").Append(Prose.JoinAnd(names)).Append('.');
            }

            if (_heirlooms.Count > 0)
            {
                var names = new List<string>();
                foreach (var heirloom in _heirlooms) names.Add("the " + HeirloomCatalog.Get(heirloom).Name);
                text.Append(" Brought home ").Append(Prose.JoinAnd(names)).Append('.');
            }

            text.Append(' ').Append(FateSentence());
            if (IsLaidToRest) text.Append(" Laid to rest by ").Append(LaidToRestBy).Append('.');
            return text.ToString();
        }

        public override string ToString() => Title;

        internal void End(HeirEnding ending)
        {
            RequireAlive();
            Fate = ending.Fate;
            FateFloor = ending.Floor;
            Killer = ending.Killer;
            GoldCarried = ending.GoldCarried;
            GoldBanked = ending.GoldBanked;
            _bosses = new List<BossId>(ending.BossesDefeated);
            _heirlooms = new List<HeirloomId>(ending.HeirloomsFound);
        }

        internal void StayHome()
        {
            RequireAlive();
            Fate = HeirFate.StayedHome;
        }

        internal void Retire()
        {
            RequireAlive();
            Fate = HeirFate.Retired;
        }

        /// <summary>
        /// A new given name. Only the family tree calls it, for a founder
        /// whose house has not been named yet (see <see cref="Bloodline.RenameFounder"/>).
        /// </summary>
        internal void TakeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("An heir needs a name.", nameof(name));
            Name = name;
        }

        internal void LayToRest(string byTitle)
        {
            if (Fate != HeirFate.Fell) throw new InvalidOperationException($"Only a fallen heir walks the den as a shade; {Title} {Fate}.");
            if (IsLaidToRest) throw new InvalidOperationException($"{Title} was already laid to rest by {LaidToRestBy}.");
            if (string.IsNullOrWhiteSpace(byTitle)) throw new ArgumentException("Someone lays a shade to rest.", nameof(byTitle));
            LaidToRestBy = byTitle;
        }

        /// <summary>Puts back a fate read from a save, without the checks a live ending gets.</summary>
        internal void Restore(HeirFate fate, int floor, string killer, int goldCarried, int goldBanked,
            IEnumerable<BossId> bosses, IEnumerable<HeirloomId> heirlooms, string laidToRestBy = null)
        {
            LaidToRestBy = fate == HeirFate.Fell && !string.IsNullOrEmpty(laidToRestBy) ? laidToRestBy : null;
            Fate = fate;
            FateFloor = Math.Max(0, floor);
            Killer = string.IsNullOrEmpty(killer) ? null : killer;
            GoldCarried = Math.Max(0, goldCarried);
            GoldBanked = Math.Max(0, goldBanked);
            _bosses = new List<BossId>(bosses ?? Array.Empty<BossId>());
            _heirlooms = new List<HeirloomId>(heirlooms ?? Array.Empty<HeirloomId>());
        }

        private string FateSentence()
        {
            switch (Fate)
            {
                case HeirFate.Fell:
                    return Killer != null
                        ? $"Fell to {Prose.MidSentence(Killer)} on floor {FateFloor} with {GoldCarried} gold."
                        : $"Fell on floor {FateFloor} with {GoldCarried} gold.";
                case HeirFate.Escaped:
                    return $"Escaped from floor {FateFloor} with {GoldBanked} gold.";
                case HeirFate.StayedHome:
                    return "Stayed home.";
                case HeirFate.Retired:
                    return "Retired from the den.";
                default:
                    return "Has not yet descended.";
            }
        }

        private void RequireAlive()
        {
            if (Fate != HeirFate.Alive) throw new InvalidOperationException($"{Title}'s story already ended: {Fate}.");
        }

        private static IEnumerable<BossId> Distinct(IEnumerable<BossId> kinds)
        {
            var seen = new HashSet<BossId>();
            foreach (var kind in kinds)
            {
                if (seen.Add(kind)) yield return kind;
            }
        }

        private static void ValidateGenes(GeneId[] genes, GeneId[] inherited, bool hasParent)
        {
            if (genes.Length > LineageTuning.MaxGenes) throw new ArgumentException($"An heir carries at most {LineageTuning.MaxGenes} genes.", nameof(genes));
            var accepted = new List<GeneId>();
            foreach (var gene in genes)
            {
                if (!GeneCatalog.CanJoin(gene, accepted, hasParent))
                {
                    throw new ArgumentException($"Gene {gene} cannot join {string.Join(", ", accepted)}.", nameof(genes));
                }

                accepted.Add(gene);
            }

            foreach (var gene in inherited)
            {
                if (!hasParent) throw new ArgumentException("An heir without a parent inherits nothing.", nameof(inherited));
                if (Array.IndexOf(genes, gene) < 0) throw new ArgumentException($"Inherited gene {gene} is not carried.", nameof(inherited));
            }
        }
    }

    /// <summary>Small helpers that keep generated sentences readable.</summary>
    internal static class Prose
    {
        /// <summary>"The Hexmother" reads "the Hexmother" inside a sentence.</summary>
        public static string MidSentence(string name) =>
            name != null && name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name.Substring(4) : name;

        /// <summary>"a", "a and b", "a, b and c".</summary>
        public static string JoinAnd(IReadOnlyList<string> items)
        {
            if (items.Count == 0) return string.Empty;
            if (items.Count == 1) return items[0];
            var text = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) text.Append(i == items.Count - 1 ? " and " : ", ");
                text.Append(items[i]);
            }

            return text.ToString();
        }
    }
}
