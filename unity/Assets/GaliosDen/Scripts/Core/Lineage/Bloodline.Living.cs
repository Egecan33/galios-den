using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>Why a person can or cannot be sent down.</summary>
    public enum SendCheck
    {
        Ok,

        /// <summary>Not a member of this family.</summary>
        Unknown,

        /// <summary>Married in from another house: never playable.</summary>
        NotOfTheBlood,

        /// <summary>Fell in the den or died of old age.</summary>
        Dead,

        /// <summary>Not yet sixteen.</summary>
        TooYoung,
    }

    /// <summary>Why a match can or cannot be arranged.</summary>
    public enum MatchCheck
    {
        Ok,
        Unknown,
        NotOfTheBlood,
        Dead,
        TooYoung,
        AlreadyWed,

        /// <summary>The house cannot pay the suitor's dowry.</summary>
        NeedsGold,
    }

    /// <summary>
    /// The living family (unity/DESIGN.md, "The Living Family"). Time passes
    /// a few years with every descent; people age, wed, have children and die
    /// of old age; everyone alive and of the blood who has come of age may be
    /// sent down; people who married in are shown but never playable.
    /// </summary>
    public sealed partial class Bloodline
    {
        private readonly List<ChronicleEvent> _chronicle = new List<ChronicleEvent>();
        private readonly List<ChronicleEvent> _history = new List<ChronicleEvent>();

        /// <summary>The house's calendar: "Year 37 of the House".</summary>
        public int Year { get; private set; } = FamilyTuning.FoundingYear;

        /// <summary>Times new suitors were called since the years last passed.</summary>
        public int SuitorCallsUsed { get; private set; }

        /// <summary>
        /// The name the house had when this step of years began, once it has
        /// been renamed since; null otherwise. The suitors are drawn from it, so
        /// a new name (free, at any time) never calls new ones.
        /// </summary>
        public string SuitorHouse { get; private set; }

        /// <summary>What the last step of years brought, for "Meanwhile at the manor". Empty until years pass.</summary>
        public IReadOnlyList<ChronicleEvent> Chronicle => _chronicle;

        /// <summary>
        /// The latest <see cref="FamilyTuning.ChronicleKept"/> lines of every
        /// step of years, oldest first. Saved with the family; a save from
        /// before it was kept starts with an empty chronicle.
        /// </summary>
        public IReadOnlyList<ChronicleEvent> History => _history;

        /// <summary>The deepest generation of the blood in the tree.</summary>
        public int Generations
        {
            get
            {
                int deepest = LineageTuning.FirstGeneration;
                foreach (var heir in _heirs)
                {
                    if (heir.IsBlood && heir.Generation > deepest) deepest = heir.Generation;
                }

                return deepest;
            }
        }

        /// <summary>Age of <paramref name="person"/> this year (or at death).</summary>
        public int AgeOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return person.AgeIn(Year);
        }

        /// <summary>Everyone alive, blood and married-in, oldest first.</summary>
        public IReadOnlyList<Heir> Living
        {
            get
            {
                var living = new List<Heir>();
                foreach (var heir in _heirs)
                {
                    if (heir.IsAlive) living.Add(heir);
                }

                return living;
            }
        }

        /// <summary>Living people of the blood, children included.</summary>
        public int LivingBlood
        {
            get
            {
                int count = 0;
                foreach (var heir in _heirs)
                {
                    if (heir.IsAlive && heir.IsBlood) count++;
                }

                return count;
            }
        }

        /// <summary>
        /// Who may go down: every living person of the blood who has come of
        /// age, oldest generation first. Never a married-in spouse.
        /// </summary>
        public IReadOnlyList<Heir> Candidates()
        {
            var candidates = new List<Heir>();
            foreach (var heir in _heirs)
            {
                if (CheckSend(heir) == SendCheck.Ok) candidates.Add(heir);
            }

            return candidates;
        }

        /// <summary>Whether <paramref name="person"/> may be sent down, and why not.</summary>
        public SendCheck CheckSend(Heir person)
        {
            if (person == null || !_byId.TryGetValue(person.Id, out var known) || known != person) return SendCheck.Unknown;
            if (!person.IsBlood) return SendCheck.NotOfTheBlood;
            if (!person.IsAlive) return SendCheck.Dead;
            if (AgeOf(person) < FamilyTuning.ComingOfAge) return SendCheck.TooYoung;
            return SendCheck.Ok;
        }

        /// <summary>
        /// Chooses who goes down next: any living person of the blood who has
        /// come of age, the heir who came home included. They become current;
        /// whoever was current before stays home, alive. Anyone else throws.
        /// </summary>
        public Heir Send(Heir person)
        {
            var check = CheckSend(person);
            if (check != SendCheck.Ok) throw new InvalidOperationException($"{person?.Title ?? "Nobody"} cannot go down: {check}.");
            if (Current != person && Current.Fate == HeirFate.Alive && Current.IsAlive) Current.Retire();
            if (person.Training == TrainingState.Training) Keep(new[] { EndLessons(person, false) });
            person.GoDownAgain();
            Current = person;
            _offer = null;
            RerollsUsed = 0;
            return person;
        }

        /// <summary>The spouse, alive or dead; null while unwed.</summary>
        public Heir SpouseOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return person.IsWed && _byId.TryGetValue(person.SpouseId, out var spouse) ? spouse : null;
        }

        /// <summary>The parent who married in; null for the founder, a cadet, a spouse or an old child without one.</summary>
        public Heir OtherParentOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return person.OtherParentId != Heir.NoParent && _byId.TryGetValue(person.OtherParentId, out var other) ? other : null;
        }

        /// <summary>
        /// Children of a person: through the blood for a person of the house,
        /// through the marriage for a spouse. Oldest first.
        /// </summary>
        public IReadOnlyList<Heir> ChildrenOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            if (person.IsBlood) return _children.TryGetValue(person.Id, out var children) ? (IReadOnlyList<Heir>)children : Array.Empty<Heir>();
            var theirs = new List<Heir>();
            foreach (var heir in _heirs)
            {
                if (heir.OtherParentId == person.Id) theirs.Add(heir);
            }

            return theirs;
        }

        /// <summary>
        /// The ghost a Haunted heir carries: the nearest dead ancestor of the
        /// blood (the parent, else a grandparent, and so on), else the parent.
        /// </summary>
        public Heir GhostOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            var first = ParentOf(person);
            for (var ancestor = first; ancestor != null; ancestor = ParentOf(ancestor))
            {
                if (!ancestor.IsAlive) return ancestor;
            }

            return first;
        }

        // Might

        /// <summary>
        /// Veteran might: one point per season of experience, at most
        /// <see cref="FamilyTuning.VeteranCap"/>; great age takes a point back
        /// every five years past fifty, down to <see cref="FamilyTuning.VeteranFloor"/>.
        /// </summary>
        public int VeteranMightOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return VeteranMight(person.Seasons, AgeOf(person));
        }

        private static int VeteranMight(int seasonsDone, int age)
        {
            int seasons = Math.Min(FamilyTuning.VeteranCap, seasonsDone * FamilyTuning.MightPerSeason);
            int decline = age > FamilyTuning.AgeDeclineFrom ? (age - FamilyTuning.AgeDeclineFrom) / FamilyTuning.AgeDeclineYears : 0;
            return Math.Max(FamilyTuning.VeteranFloor, seasons - decline);
        }

        /// <summary>
        /// A person's might in percent: blood (fixed at birth, capped at
        /// <see cref="FamilyTuning.BloodCap"/>) and veteran together, within
        /// <see cref="FamilyTuning.MightFloor"/> and <see cref="FamilyTuning.MightCap"/>.
        /// It scales max HP and damage dealt in the den.
        /// </summary>
        public int MightOf(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return Might(person, VeteranMightOf(person) + ChoiceMightOf(person));
        }

        /// <summary>
        /// The might <paramref name="person"/> would have after <paramref name="seasons"/> more seasons and
        /// <paramref name="years"/> more years, with <paramref name="taught"/> more from lessons (<see cref="PersonScore"/>).
        /// </summary>
        internal int MightAhead(Heir person, int seasons, int years, int taught) =>
            Might(person, VeteranMight(person.Seasons + seasons, AgeOf(person) + years) + ChoiceMightOf(person) + taught);

        private static int Might(Heir person, int earned)
        {
            int blood = Math.Min(FamilyTuning.BloodCap, Math.Max(0, person.BloodMight));
            return Math.Max(FamilyTuning.MightFloor, Math.Min(FamilyTuning.MightCap, blood + earned));
        }

        // Time

        /// <summary>
        /// A step of years: everyone ages, the old die at home, children come of
        /// age, unwed adults may marry on their own, couples may have a child.
        /// <paramref name="below"/> is the person who was in the den. A
        /// descent is the step's first year: no one weds or has a child while
        /// below, so one who came home has half the chance in the years left
        /// (a fall is dated to the step's last year, when the house knows). When no one of the blood is
        /// of age afterwards, more years roll until a child comes of age, or a
        /// cadet cousin answers the summons, so the house never stalls.
        /// Returns the chronicle, also kept in <see cref="Chronicle"/>. When
        /// <paramref name="below"/> did not come home, <paramref name="missed"/>
        /// is what the house's chronicle says about it.
        /// </summary>
        public IReadOnlyList<ChronicleEvent> PassYears(IRandom random, NamePack names = null, Heir below = null, int? years = null, string missed = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            _chronicle.Clear();
            Step(random, names, below, years, missed);
            for (int wait = 0; Candidates().Count == 0 && wait < FamilyTuning.MostYearsToWait / FamilyTuning.YearsPerDescentMin && HasLivingChild(); wait++)
            {
                Step(random, names, null, null);
            }

            if (Candidates().Count == 0) SummonCadet(random, names);
            AdvanceLessons();
            Keep(_chronicle);
            return _chronicle;
        }

        private void Step(IRandom random, NamePack names, Heir below, int? years, string missed = null)
        {
            int step = years ?? random.Range(FamilyTuning.YearsPerDescentMin, FamilyTuning.YearsPerDescentMax);
            step = Math.Max(1, step);
            int from = Year;
            Year += step;
            SuitorCallsUsed = 0;
            SuitorHouse = null;
            if (below != null)
            {
                below.MarkFallen(Year);
                if (!below.IsAlive) DateOldLessons(below, from);
            }

            _chronicle.Add(new ChronicleEvent(ChronicleKind.YearsPassed, Year, -1, -1,
                step == 1 ? $"1 year passed. It is Year {Year} of the House." : $"{step} years passed. It is Year {Year} of the House."));
            if (missed != null && below != null && !below.IsAlive) _chronicle.Add(new ChronicleEvent(ChronicleKind.Missed, Year, below.Id, -1, missed));

            var people = new List<Heir>(_heirs);

            // The old die at home.
            foreach (var person in people)
            {
                if (!person.IsAlive || Year - person.BirthYear < person.Lifespan) continue;
                int died = Math.Max(from + 1, Math.Min(Year, person.BirthYear + person.Lifespan));
                person.DieOfAge(died);
                var spouse = SpouseOf(person);
                string widowed = spouse != null && spouse.IsAlive ? $" {spouse.Name} mourns." : string.Empty;
                _chronicle.Add(new ChronicleEvent(ChronicleKind.DeathOfAge, died, person.Id, spouse?.Id ?? -1,
                    $"{Called(person)} died at home of old age, {person.AgeIn(died)} years old.{widowed}"));

                // A teacher who lived to see the lessons through: nothing is lost, the chronicle remembers.
                var taught = FinishedPupilOf(person);
                if (taught != null && taught.IsAlive)
                {
                    _chronicle.Add(new ChronicleEvent(ChronicleKind.LessonsFinished, died, taught.Id, person.Id,
                        Locale.Loc.Format("{pupil} carries on the lessons of {teacher}.", ("pupil", taught.Name), ("teacher", person.Name))));
                }
            }

            // Children come of age.
            foreach (var person in people)
            {
                if (!person.IsAlive || !person.IsBlood) continue;
                int before = person.AgeIn(from);
                if (before < FamilyTuning.ComingOfAge && AgeOf(person) >= FamilyTuning.ComingOfAge)
                {
                    _chronicle.Add(new ChronicleEvent(ChronicleKind.ComingOfAge, person.BirthYear + FamilyTuning.ComingOfAge, person.Id, -1,
                        $"{person.Name} came of age and may go down into the den."));
                }
            }

            // Unwed adults marry on their own. Whoever was below spent the descent's first year there: home for the rest, half the chance.
            foreach (var person in people)
            {
                if (!CanWedNow(person) || AgeOf(person) < FamilyTuning.SelfMatchAge) continue;
                int chance = Math.Min(FamilyTuning.SelfMatchPercentMax,
                    FamilyTuning.SelfMatchPercent + FamilyTuning.SelfMatchPercentPerYear * (AgeOf(person) - FamilyTuning.SelfMatchAge));
                if (person == below) chance /= 2;
                if (!random.Percent(chance)) continue;
                var spouse = FamilyBreeding.Outsider(NextId, person, Year, FamilyName, random, names, TakenNames());
                _chronicle.Add(Wedding(person, spouse, MatchKind.OnTheirOwn));
            }

            // Couples have children.
            foreach (var person in people)
            {
                if (!person.IsAlive || !person.IsBlood) continue;
                var spouse = SpouseOf(person);
                if (spouse == null || !spouse.IsAlive) continue;
                if (LivingBlood >= FamilyTuning.HouseRoom) break;
                int older = Math.Max(AgeOf(person), AgeOf(spouse));
                if (older > FamilyTuning.FertileUntil) continue;
                int had = CoupleChildren(person, spouse);
                if (had >= _nursery.ChildrenPerGeneration) continue;
                int chance = FamilyTuning.BirthPercent - FamilyTuning.BirthPercentPerChild * had
                    - (older > FamilyTuning.LateParentAge ? FamilyTuning.LateParentPenalty : 0);
                if (person == below) chance /= 2;
                if (chance <= 0 || !random.Percent(chance)) continue;
                int born = Year - random.Range(0, step - 1);
                var child = FamilyBreeding.Child(person, spouse, NextId, born, _nursery.UnlockedClasses, random, names, TakenNames());
                Add(child);
                _chronicle.Add(new ChronicleEvent(ChronicleKind.Birth, born, child.Id, person.Id,
                    $"{child.Name} was born to {person.Name} and {spouse.Name}."));
            }
        }

        /// <summary>Adds a cousin of a cadet branch (no parents in the tree); internal for the playtest houses.</summary>
        internal Heir SummonCadet(IRandom random, NamePack names)
        {
            var cadet = FamilyBreeding.Cadet(NextId, Generations, Year, Founder.Look.crestColor, _nursery.UnlockedClasses, random, names, TakenNames());
            Add(cadet);
            _chronicle.Add(new ChronicleEvent(ChronicleKind.CadetSummoned, Year, cadet.Id, -1,
                $"No one of the blood was of age. {cadet.Name}, a cousin of a cadet branch, answered the summons."));
            return cadet;
        }

        /// <summary>
        /// A class newly opened in the Barracks comes home at once: when no one
        /// of the blood in the whole tree has ever carried it, a cousin of a
        /// cadet branch trained in it joins the house, of age and playable, so
        /// the very next heir choice offers it. Children are born to it after
        /// that as to any open class. Rolled from the house's own state, so the
        /// same save always brings the same cousin, and a second call brings no
        /// one. Returns the cousin, or null when the blood already has the class.
        /// </summary>
        public Heir WelcomeClass(HeroClassId heroClass, NamePack names = null)
        {
            foreach (var heir in _heirs)
            {
                if (heir.IsBlood && heir.Class == heroClass) return null;
            }

            var random = new SeededRandom(WelcomeSeed(heroClass));
            var cousin = FamilyBreeding.Cadet(NextId, Generations, Year, Founder.Look.crestColor, new[] { heroClass }, random, names, TakenNames());
            Add(cousin);
            string className = HeroClassCatalog.Get(heroClass).Name;
            Keep(new[]
            {
                new ChronicleEvent(ChronicleKind.CadetSummoned, Year, cousin.Id, -1,
                    $"{cousin.Name} of a cadet branch came home to the manor to serve as {className}."),
            });
            return cousin;
        }

        private ulong WelcomeSeed(HeroClassId heroClass)
        {
            unchecked
            {
                ulong seed = 1469598103934665603UL;
                foreach (char c in FamilyName) seed = (seed ^ c) * 1099511628211UL;
                foreach (int value in new[] { (int)heroClass, Year, NextId, 9091 })
                {
                    seed = (seed ^ (uint)value) * 1099511628211UL;
                }

                return seed;
            }
        }

        private bool HasLivingChild()
        {
            foreach (var heir in _heirs)
            {
                if (heir.IsAlive && heir.IsBlood && AgeOf(heir) < FamilyTuning.ComingOfAge) return true;
            }

            return false;
        }

        private int CoupleChildren(Heir blood, Heir spouse)
        {
            int count = 0;
            foreach (var child in ChildrenOf(blood))
            {
                if (child.OtherParentId == spouse.Id) count++;
            }

            return count;
        }

        private bool CanWedNow(Heir person) =>
            person.IsAlive && person.IsBlood && !person.IsWed
            && AgeOf(person) >= FamilyTuning.MarriageAge && AgeOf(person) <= FamilyTuning.LastMarriageAge;

        private void Wed(Heir person, Heir spouse, MatchKind kind = MatchKind.Unknown)
        {
            Add(spouse);
            person.SpouseId = spouse.Id;
            spouse.SpouseId = person.Id;
            if (kind == MatchKind.Unknown) return;
            person.Match = spouse.Match = kind;
            person.WedYear = spouse.WedYear = Year;
        }

        /// <summary>
        /// Weds the pair and returns the chronicle's wedding line, which says how
        /// they met: on their own over the years, a match with new blood, or a
        /// cousin of the house. Every wedding but the founders' goes through here.
        /// </summary>
        private ChronicleEvent Wedding(Heir person, Heir spouse, MatchKind kind)
        {
            Wed(person, spouse, kind);
            string text;
            switch (kind)
            {
                case MatchKind.House:
                    text = Loc.Format("{heir} wed {spouse}, a cousin of the house: the blood stays close.", ("heir", person.Name), ("spouse", spouse.Name));
                    break;
                case MatchKind.Outsider:
                    text = Loc.Format("{heir} wed {spouse} of House {house}, a match that brings new blood.",
                        ("heir", person.Name), ("spouse", spouse.Name), ("house", spouse.House));
                    break;
                default:
                    text = $"{person.Name} wed {spouse.Name} of House {spouse.House}.";
                    break;
            }

            return new ChronicleEvent(ChronicleKind.Wedding, Year, person.Id, spouse.Id, text);
        }

        private HashSet<string> TakenNames()
        {
            var taken = new HashSet<string>();
            foreach (var heir in _heirs)
            {
                if (heir.IsAlive) taken.Add(heir.Name);
            }

            return taken;
        }

        /// <summary>
        /// The names the suitors of this step of years are drawn against: the
        /// living as they stood when it began. Whoever came into the house since
        /// (a spouse wed this year, a cousin come home) is left out, or one
        /// wedding would give every other suitor in the house a new name.
        /// </summary>
        private HashSet<string> NamesWhenTheStepBegan()
        {
            var taken = new HashSet<string>();
            foreach (var heir in _heirs)
            {
                if (!heir.IsAlive) continue;
                if (heir.Kin == Kin.MarriedIn && heir.WedYear == Year) continue;
                if (heir.Kin == Kin.Cadet && heir.BirthYear == Year - FamilyTuning.CadetAge) continue;
                taken.Add(heir.Name);
            }

            return taken;
        }

        /// <summary>"Kaan" for the blood, "Elif of House Merrow" for a spouse.</summary>
        public string Called(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            return person.House != null ? person.Name + " of House " + person.House : person.Name;
        }

        /// <summary>"child of Kaan and Elif of House Merrow", or null for the founder, a cadet and a spouse.</summary>
        public string ParentsLine(Heir person)
        {
            var parent = ParentOf(person);
            if (parent == null) return person.Kin == Kin.Cadet ? "of a cadet branch of the house" : null;
            var other = OtherParentOf(person);
            return other != null ? $"child of {parent.Name} and {Called(other)}" : $"child of {parent.Name}";
        }

        // Matches

        /// <summary>
        /// Whether a match may be arranged for <paramref name="person"/>: of the
        /// blood, alive, at least <see cref="FamilyTuning.MarriageAge"/> and unwed.
        /// The person who is current and about to go down may still wed.
        /// </summary>
        public MatchCheck CheckMatch(Heir person)
        {
            if (person == null || !_byId.TryGetValue(person.Id, out var known) || known != person) return MatchCheck.Unknown;
            if (!person.IsBlood) return MatchCheck.NotOfTheBlood;
            if (!person.IsAlive) return MatchCheck.Dead;
            if (AgeOf(person) < FamilyTuning.MarriageAge) return MatchCheck.TooYoung;
            if (person.IsWed) return MatchCheck.AlreadyWed;
            return MatchCheck.Ok;
        }

        /// <summary>
        /// The suitors for <paramref name="person"/>: <see cref="FamilyTuning.Suitors"/>
        /// outsiders whose genes, renown and dowry are visible. Stable until the
        /// years pass or new suitors are called, so leaving the sheet, another
        /// wedding or a new name for the house cannot reroll them. Only a suitor
        /// whose name (or house) someone has taken since goes by another. Empty
        /// when no match can be arranged.
        /// </summary>
        public IReadOnlyList<Heir> SuitorsFor(Heir person, NamePack names = null)
        {
            if (CheckMatch(person) != MatchCheck.Ok) return Array.Empty<Heir>();
            ulong seed = SuitorSeed(person);
            var random = new SeededRandom(seed);
            var taken = NamesWhenTheStepBegan();
            var suitors = new List<Heir>(FamilyTuning.Suitors);
            for (int i = 0; i < FamilyTuning.Suitors; i++)
            {
                var suitor = FamilyBreeding.Outsider(NextId + i, person, Year, SuitorHouse ?? FamilyName, random, names, taken);
                if (suitor.House == FamilyName) suitor.TakeHouse((names ?? Names.Classic).PickFamily(new SeededRandom(seed + (ulong)i + 1), FamilyName));
                suitor.Dowry = FamilyBreeding.DowryOf(suitor);
                suitor.Match = MatchKind.Outsider;
                taken.Add(suitor.Name);
                suitors.Add(suitor);
            }

            // Then a suitor of the house, drawn after the outsiders so they stay as they were.
            var pool = HouseGenes(person);
            for (int i = 0; i < FamilyTuning.HouseSuitors; i++)
            {
                var cousin = FamilyBreeding.HouseCousin(NextId + suitors.Count, person, Year, FamilyName, pool, Founder.Look.crestColor, random, names, taken);
                cousin.Dowry = FamilyBreeding.DowryOf(cousin);
                taken.Add(cousin.Name);
                suitors.Add(cousin);
            }

            // Two living people never share a name: a suitor yields theirs to whoever came into the house since.
            var living = TakenNames();
            for (int i = 0; i < suitors.Count; i++)
            {
                if (!living.Contains(suitors[i].Name)) continue;
                var spoken = new HashSet<string>(living);
                foreach (var other in suitors) spoken.Add(other.Name);
                suitors[i].TakeName(FamilyBreeding.PickName(names ?? Names.Classic, new SeededRandom(seed + (ulong)i + 101), spoken));
            }

            return suitors;
        }

        /// <summary>New suitors may be called this many times between two steps of years (the Nursery's reroll).</summary>
        public bool CanCallNewSuitors => SuitorCallsUsed < _nursery.RerollsPerGeneration;

        /// <summary>Calls new suitors for everyone: the Nursery's reroll, once between two steps of years at Nursery 2.</summary>
        public void CallNewSuitors()
        {
            if (!CanCallNewSuitors) throw new InvalidOperationException("No new suitors can be called before the years pass.");
            SuitorCallsUsed++;
        }

        /// <summary>
        /// Weds <paramref name="person"/> to the suitor at <paramref name="index"/>
        /// of <see cref="SuitorsFor"/>. The spouse joins the tree as married in;
        /// the dowry they asked is on <see cref="Heir.Dowry"/> for the caller to
        /// take from the wallet (<see cref="Meta.Progression"/> does).
        /// </summary>
        public Heir Match(Heir person, int index, NamePack names = null)
        {
            var check = CheckMatch(person);
            if (check != MatchCheck.Ok) throw new InvalidOperationException($"No match for {person?.Title ?? "nobody"}: {check}.");
            var suitors = SuitorsFor(person, names);
            if (index < 0 || index >= suitors.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var chosen = suitors[index];
            var spouse = new Heir(NextId, Heir.NoParent, chosen.Generation, chosen.Name, chosen.Class, chosen.Genes, Array.Empty<GeneId>(), chosen.Look, Kin.MarriedIn, house: chosen.House)
            {
                BirthYear = chosen.BirthYear,
                Lifespan = chosen.Lifespan,
                Renown = chosen.Renown,
                Dowry = chosen.Dowry,
            };
            // Arranged between two steps of years: the line goes straight into the kept chronicle, as lessons begun do.
            Keep(new[] { Wedding(person, spouse, chosen.Match == MatchKind.House ? MatchKind.House : MatchKind.Outsider) });
            return spouse;
        }

        private ulong SuitorSeed(Heir person)
        {
            unchecked
            {
                ulong seed = 1469598103934665603UL;
                foreach (char c in SuitorHouse ?? FamilyName) seed = (seed ^ c) * 1099511628211UL;
                foreach (int value in new[] { person.Id, Year, SuitorCallsUsed, 7177 })
                {
                    seed = (seed ^ (uint)value) * 1099511628211UL;
                }

                return seed;
            }
        }

        /// <summary>
        /// The founding household: the founder (<see cref="FamilyTuning.FounderAge"/>),
        /// a spouse from another house and two small children, so the house has
        /// someone to grow up while the founder is below.
        /// </summary>
        private void FoundHousehold(Heir founder, IRandom random, NamePack names)
        {
            founder.BirthYear = FamilyTuning.FoundingYear - FamilyTuning.FounderAge;
            founder.Lifespan = FamilyBreeding.RollLifespan(founder.Genes, random);
            var spouse = FamilyBreeding.Outsider(NextId, founder, Year, FamilyName, random, names, TakenNames());
            Wed(founder, spouse, MatchKind.Outsider);
            founder.WedYear = spouse.WedYear = founder.BirthYear + FamilyTuning.MarriageAge + 2;
            foreach (int age in FamilyTuning.FoundingChildrenAges)
            {
                var child = FamilyBreeding.Child(founder, spouse, NextId, Year - age, _nursery.UnlockedClasses, random, names, TakenNames());
                Add(child);
            }
        }

        // Saves

        /// <summary>Puts back the chronicle read from a save (the latest lines are kept if there are too many).</summary>
        public void ResumeChronicle(IEnumerable<ChronicleEvent> lines)
        {
            _history.Clear();
            if (lines != null) Keep(lines);
        }

        private void Keep(IEnumerable<ChronicleEvent> lines)
        {
            foreach (var line in lines)
            {
                if (line != null) _history.Add(line);
            }

            int extra = _history.Count - FamilyTuning.ChronicleKept;
            if (extra > 0) _history.RemoveRange(0, extra);
        }

        /// <summary>Puts back the calendar and the suitor calls read from a save.</summary>
        public void ResumeTime(int year, int suitorCallsUsed, string suitorHouse = null)
        {
            Year = year;
            SuitorHouse = string.IsNullOrWhiteSpace(suitorHouse) ? null : suitorHouse;
            SuitorCallsUsed = Math.Max(0, suitorCallsUsed);
        }

        /// <summary>
        /// A child of the first edition's offer joins the living family: an
        /// adult just of age, with the parent's spouse as the other parent.
        /// </summary>
        private void JoinAsOffered(Heir child)
        {
            child.BirthYear = Year - FamilyTuning.MarriageAge;
            child.Lifespan = FamilyTuning.LifespanMax;
            var parent = ParentOf(child);
            if (parent != null && parent.IsWed && child.OtherParentId == Heir.NoParent) child.OtherParentId = parent.SpouseId;
        }

        /// <summary>Weds a person to a spouse made by an old save's migration.</summary>
        internal void WedMigrated(Heir person, Heir spouse) => Wed(person, spouse);

        /// <summary>An old save's children on offer join the family alive: no one is left unborn by the update.</summary>
        internal void AdoptOffer()
        {
            if (_offer == null) return;
            foreach (var child in _offer) Add(child);
            _offer = null;
            RerollsUsed = 0;
        }

        /// <summary>Sets the calendar during an old save's migration.</summary>
        internal void SetYear(int year) => Year = year;

        /// <summary>A cadet cousin when an old save leaves no one of the blood of age.</summary>
        internal void EnsureCandidate(IRandom random, NamePack names)
        {
            if (Candidates().Count == 0) SummonCadet(random, names);
        }

        /// <summary>Checks every couple and second parent is in the tree.</summary>
        private void CheckCouples()
        {
            foreach (var heir in _heirs)
            {
                if (heir.IsWed && !_byId.ContainsKey(heir.SpouseId)) throw new ArgumentException($"Heir {heir.Id}'s spouse {heir.SpouseId} is not in the tree.");
                if (heir.OtherParentId != Heir.NoParent && !_byId.ContainsKey(heir.OtherParentId))
                {
                    throw new ArgumentException($"Heir {heir.Id}'s parent {heir.OtherParentId} is not in the tree.");
                }
            }
        }
    }
}
