using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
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

        /// <summary>
        /// Alive at home. Once "the next heir was chosen while this one still
        /// lived"; in the living family it is anyone who came back or stepped
        /// aside and may be sent down again.
        /// </summary>
        Retired,
    }

    /// <summary>How a person belongs to the house.</summary>
    public enum Kin
    {
        /// <summary>Born of the house: playable while alive and of age.</summary>
        Blood,

        /// <summary>Married in from another house: shown in the tree, never playable.</summary>
        MarriedIn,

        /// <summary>A distant cousin of a cadet branch who answered the summons: of the blood, but with no parents in the tree.</summary>
        Cadet,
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
        private readonly GeneId[] _fromOther;
        private readonly GeneId[] _trueBred;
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
            : this(id, parentId, generation, name, heroClass, genes, inheritedGenes, look, Kin.Blood)
        {
        }

        /// <summary>
        /// A person of the living family. <paramref name="kin"/> says how they
        /// belong; a married-in spouse or a cadet cousin has no parent in the
        /// tree at any generation. <paramref name="otherParentId"/> is the
        /// parent who married in, <paramref name="fromOtherParent"/> the genes
        /// taken from that side, <paramref name="trueBred"/> genes both parents
        /// carried, and <paramref name="house"/> the house a spouse came from.
        /// </summary>
        public Heir(
            int id,
            int parentId,
            int generation,
            string name,
            HeroClassId heroClass,
            IEnumerable<GeneId> genes,
            IEnumerable<GeneId> inheritedGenes,
            Look look,
            Kin kin,
            int otherParentId = NoParent,
            IEnumerable<GeneId> fromOtherParent = null,
            IEnumerable<GeneId> trueBred = null,
            string house = null)
        {
            if (id < 0) throw new ArgumentOutOfRangeException(nameof(id));
            if (generation < LineageTuning.FirstGeneration) throw new ArgumentOutOfRangeException(nameof(generation));
            if (parentId < NoParent) throw new ArgumentOutOfRangeException(nameof(parentId));
            if (otherParentId < NoParent) throw new ArgumentOutOfRangeException(nameof(otherParentId));
            if (kin == Kin.Blood && (parentId == NoParent) != (generation == LineageTuning.FirstGeneration))
            {
                throw new ArgumentException("Only a first-generation heir has no parent.", nameof(parentId));
            }

            if (kin != Kin.Blood && parentId != NoParent) throw new ArgumentException($"A {kin} person has no parent in the tree.", nameof(parentId));
            if (otherParentId != NoParent && parentId == NoParent) throw new ArgumentException("Only a child of the house has a second parent.", nameof(otherParentId));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("An heir needs a name.", nameof(name));

            _genes = new List<GeneId>(genes ?? Array.Empty<GeneId>()).ToArray();
            _inherited = new List<GeneId>(inheritedGenes ?? Array.Empty<GeneId>()).ToArray();
            ValidateGenes(_genes, _inherited, parentId != NoParent);
            _fromOther = new List<GeneId>(fromOtherParent ?? Array.Empty<GeneId>()).ToArray();
            _trueBred = new List<GeneId>(trueBred ?? Array.Empty<GeneId>()).ToArray();
            foreach (var gene in _fromOther)
            {
                if (Array.IndexOf(_genes, gene) < 0) throw new ArgumentException($"Gene {gene} from the other parent is not carried.", nameof(fromOtherParent));
            }

            foreach (var gene in _trueBred)
            {
                if (Array.IndexOf(_genes, gene) < 0) throw new ArgumentException($"True-bred gene {gene} is not carried.", nameof(trueBred));
            }

            Id = id;
            ParentId = parentId;
            OtherParentId = otherParentId;
            Generation = generation;
            Name = name;
            Class = heroClass;
            Look = look;
            Kin = kin;
            House = kin == Kin.MarriedIn && !string.IsNullOrWhiteSpace(house) ? house : null;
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
        public string Title => Loc.Format("{heir} " + Epithet, ("heir", Name));

        public bool IsInherited(GeneId gene) => Array.IndexOf(_inherited, gene) >= 0;

        // The living family

        /// <summary>Blood, married in, or a cadet cousin.</summary>
        public Kin Kin { get; }

        /// <summary>Of the family's blood: only these may ever go down. Married-in spouses never can.</summary>
        public bool IsBlood => Kin != Kin.MarriedIn;

        /// <summary>The parent who married into the house, or <see cref="NoParent"/>.</summary>
        public int OtherParentId { get; internal set; }

        /// <summary>The house a married-in spouse came from ("Merrow"); null for the blood.</summary>
        public string House { get; private set; }

        /// <summary>Genes taken from the parent who married in, shown as "from Elif of House Merrow".</summary>
        public IReadOnlyList<GeneId> FromOtherParent => _fromOther;

        /// <summary>Genes both parents carried: they run true in this child and add to its blood.</summary>
        public IReadOnlyList<GeneId> TrueBred => _trueBred;

        public bool IsFromOtherParent(GeneId gene) => Array.IndexOf(_fromOther, gene) >= 0;

        public bool IsTrueBred(GeneId gene) => Array.IndexOf(_trueBred, gene) >= 0;

        /// <summary>Year of the house this person was born in (negative before the founding).</summary>
        public int BirthYear { get; internal set; }

        /// <summary>The age this person dies of old age at, rolled at birth.</summary>
        public int Lifespan { get; internal set; } = FamilyTuning.LifespanMin;

        /// <summary>The year this person died, below or of old age; null while they live.</summary>
        public int? DeathYear { get; private set; }

        /// <summary>The spouse's id, or <see cref="NoParent"/> while unwed.</summary>
        public int SpouseId { get; internal set; } = NoParent;

        public bool IsWed => SpouseId != NoParent;

        /// <summary>Alive: not fallen in the den and not dead of old age.</summary>
        public bool IsAlive => Fate != HeirFate.Fell && !DeathYear.HasValue;

        /// <summary>Died at home of old age.</summary>
        public bool DiedOfAge => DeathYear.HasValue && Fate != HeirFate.Fell;

        /// <summary>Times this person went down into the den.</summary>
        public int Descents { get; private set; }

        /// <summary>Seasons of experience: a descent that reached floor 3 counts one, and every boss felled one more.</summary>
        public int Seasons { get; private set; }

        /// <summary>Deepest floor this person ever reached.</summary>
        public int DeepestFloor { get; private set; }

        /// <summary>Might from the blood, in percent, fixed at birth: the deeds of both parents' lines (capped).</summary>
        public int BloodMight { get; internal set; }

        /// <summary>A married-in spouse's renown (0 to 2): the deeds of their own house, passed to their children's blood.</summary>
        public int Renown { get; internal set; }

        /// <summary>Gold paid as dowry when this spouse was matched; 0 when they married on their own.</summary>
        public int Dowry { get; internal set; }

        // Family choices (unity/DESIGN.md, "Family choices"); safe defaults in older saves.

        /// <summary>How this person's marriage came about, on both partners; <see cref="MatchKind.Unknown"/> while unwed or for an old marriage.</summary>
        public MatchKind Match { get; internal set; }

        /// <summary>The year of the wedding; null while unwed or for an old marriage.</summary>
        public int? WedYear { get; internal set; }

        /// <summary>The teacher, or <see cref="NoParent"/>.</summary>
        public int TeacherId { get; internal set; } = NoParent;

        /// <summary>Where this person's lessons stand.</summary>
        public TrainingState Training { get; internal set; }

        /// <summary>Descents of lessons done so far.</summary>
        public int TrainingDone { get; internal set; }

        /// <summary>The head start from the teacher, in might points, kept for life once the lessons end.</summary>
        public int TaughtMight { get; internal set; }

        /// <summary>The teacher's class: the technique learned is themed on it.</summary>
        public HeroClassId TaughtClass { get; internal set; }

        /// <summary>The year the lessons ended, finished or not; null while they run, without any, and in a save from before it was kept.</summary>
        public int? LessonsEnded { get; internal set; }

        /// <summary>How much of the technique was learned, 0 to 100.</summary>
        public int TechniquePercent { get; internal set; }

        /// <summary>Age in <paramref name="year"/>, or at death.</summary>
        public int AgeIn(int year) => (DeathYear.HasValue && DeathYear.Value < year ? DeathYear.Value : year) - BirthYear;

        /// <summary>Proven: has at least one season of experience, so their children's blood runs stronger.</summary>
        public bool IsProven => Seasons > 0 || _bosses.Count > 0;

        /// <summary>Writes the death of old age, once.</summary>
        internal void DieOfAge(int year)
        {
            if (!IsAlive) throw new InvalidOperationException($"{Title} is already dead.");
            DeathYear = year;
        }

        /// <summary>Restores the life fields from a save.</summary>
        internal void RestoreLife(int birthYear, int lifespan, int? deathYear, int spouseId, int descents, int seasons, int deepest, int blood, int renown, int dowry)
        {
            BirthYear = birthYear;
            Lifespan = Math.Max(1, lifespan);
            DeathYear = deathYear;
            SpouseId = spouseId;
            Descents = Math.Max(0, descents);
            Seasons = Math.Max(0, seasons);
            DeepestFloor = Math.Max(0, deepest);
            BloodMight = blood;
            Renown = Math.Max(0, renown);
            Dowry = Math.Max(0, dowry);
        }

        /// <summary>The year a fall was written into the tree (the descent's last year).</summary>
        internal void MarkFallen(int year)
        {
            if (Fate == HeirFate.Fell && !DeathYear.HasValue) DeathYear = year;
        }

        /// <summary>
        /// The heir's story card in one plain paragraph, e.g. "Defne the
        /// Eagle-Eyed, Duelist, generation 4. Beat Gatekeeper Galio. Fell to the
        /// Hexmother on floor 6 with 410 gold."
        /// </summary>
        public string Story()
        {
            // One sentence per part, so each is translated on its own.
            var text = new List<string>
            {
                _genes.Length > 0
                    ? Loc.Format("{title}, {class}, generation {0}.", ("title", Title), ("class", ClassInfo.Name), ("0", Generation))
                    : Loc.Format("{title}, generation {0}.", ("title", Title), ("0", Generation)),
            };

            if (_bosses.Count > 0)
            {
                var names = new List<string>();
                foreach (var boss in Distinct(_bosses)) names.Add(Prose.MidSentence(BossCatalog.Get(boss).Name));
                text.Add(Loc.Format("Beat {bosses}.", ("bosses", Loc.List(names))));
            }

            if (_heirlooms.Count > 0)
            {
                var names = new List<string>();
                foreach (var heirloom in _heirlooms) names.Add("the " + HeirloomCatalog.Get(heirloom).Name);
                text.Add(Loc.Format("Brought home {heirlooms}.", ("heirlooms", Loc.List(names))));
            }

            text.Add(FateSentence());
            if (DiedOfAge) text.Add($"Died of old age at {AgeIn(DeathYear.Value)}.");
            if (IsLaidToRest) text.Add(Loc.Format("Laid to rest by {heir}.", ("heir", LaidToRestBy)));
            return Loc.Join(" ", text);
        }

        public override string ToString() => Title;

        internal void End(HeirEnding ending)
        {
            if (!IsAlive) throw new InvalidOperationException($"{Title}'s story already ended: {Fate}.");
            if (!IsBlood) throw new InvalidOperationException($"{Title} married into the house and never goes down.");
            Fate = ending.Fate;
            FateFloor = ending.Floor;
            Killer = ending.Killer;
            GoldCarried = ending.GoldCarried;
            GoldBanked = ending.GoldBanked;
            _bosses.AddRange(ending.BossesDefeated);
            _heirlooms.AddRange(ending.HeirloomsFound);
            Descents++;
            DeepestFloor = Math.Max(DeepestFloor, ending.Floor);
            Seasons += SeasonsOf(ending);
        }

        /// <summary>A descent to floor 3 or deeper is a season of experience; every boss felled is one more.</summary>
        public static int SeasonsOf(HeirEnding ending)
        {
            if (ending == null) throw new ArgumentNullException(nameof(ending));
            int seasons = ending.Floor >= FamilyTuning.SeasonFloor ? 1 : 0;
            var seen = new HashSet<BossId>();
            foreach (var boss in ending.BossesDefeated)
            {
                if (seen.Add(boss)) seasons++;
            }

            return seasons;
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

        /// <summary>A married-in spouse's house in another language, while the founding household is renamed.</summary>
        internal void TakeHouse(string house)
        {
            if (Kin == Kin.MarriedIn && !string.IsNullOrWhiteSpace(house)) House = house;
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

        /// <summary>
        /// Deeds read from an old save, where every heir went down at most
        /// once: one descent if the heir fell or escaped, seasons counted the
        /// same way a live run counts them.
        /// </summary>
        internal void InferDeeds()
        {
            if (Fate != HeirFate.Fell && Fate != HeirFate.Escaped && !(Fate == HeirFate.Retired && FateFloor > 0)) return;
            Descents = Math.Max(Descents, 1);
            DeepestFloor = Math.Max(DeepestFloor, FateFloor);
            if (Seasons == 0 && FateFloor >= 1)
            {
                Seasons = SeasonsOf(new HeirEnding(HeirFate.Escaped, FateFloor, null, 0, 0, _bosses));
            }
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
                    return Descents > 0 ? "Came home from the den." : "Stayed home.";
                default:
                    if (!IsBlood) return House != null ? $"Married in from House {House}." : "Married into the house.";
                    return Descents > 0 ? "Came home from the den." : IsAlive ? "Has not yet descended." : "Never went down to the den.";
            }
        }

        private void RequireAlive()
        {
            if (Fate != HeirFate.Alive) throw new InvalidOperationException($"{Title}'s story already ended: {Fate}.");
        }

        /// <summary>Lets a person who came home be sent down again: their fate reads "Alive" until the run ends.</summary>
        internal void GoDownAgain()
        {
            if (!IsAlive) throw new InvalidOperationException($"{Title} is dead.");
            Fate = HeirFate.Alive;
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
    }
}
