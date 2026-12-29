using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Core.Meta
{
    /// <summary>Why a person is suggested in the "Who goes down?" picker: one plain word each.</summary>
    public enum SuggestReason
    {
        /// <summary>The highest Power (<see cref="PersonScore"/>).</summary>
        Strongest,

        /// <summary>The highest Potential, when the strongest is not that one.</summary>
        MostPotential,

        /// <summary>A class no one of the house has taken down yet.</summary>
        NewClass,

        /// <summary>A class other than the ones already suggested.</summary>
        OtherClass,

        /// <summary>The youngest of age: the longest life ahead.</summary>
        Youngest,

        /// <summary>The most seasons in the den.</summary>
        Veteran,

        /// <summary>The eldest of age: the one with the least time left to go down.</summary>
        Eldest,
    }

    /// <summary>How the picker's full list is sorted.</summary>
    public enum CandidateSort
    {
        Power,
        Potential,
        Age,
        Class,
    }

    /// <summary>One suggestion of the picker.</summary>
    public sealed class Suggestion
    {
        public Suggestion(Heir person, SuggestReason reason)
        {
            Person = person;
            Reason = reason;
        }

        public Heir Person { get; }

        public SuggestReason Reason { get; }
    }

    /// <summary>
    /// The display side of choosing who goes down (unity/DESIGN.md, "The
    /// family at scale"). The rule of who may go is <see cref="Bloodline.CheckSend"/>
    /// and is not touched here: with more than <see cref="FewCandidates"/> of
    /// age, the picker first shows up to three suggestions, each with a
    /// reason, then everyone in a list sorted by Power, Potential, age or class.
    /// Every "strongest" here is <see cref="PersonScore"/>.
    /// </summary>
    public static class HeirChoice
    {
        /// <summary>Up to this many of age, the picker keeps its plain row of faces.</summary>
        public const int FewCandidates = 4;

        /// <summary>The most suggestions shown.</summary>
        public const int MostSuggestions = 3;

        /// <summary>Whether the picker shows suggestions and a list rather than every face in one row.</summary>
        public static bool Crowded(Progression family) => family.Candidates.Count > FewCandidates;

        public static string Word(SuggestReason reason)
        {
            switch (reason)
            {
                case SuggestReason.Strongest: return "strongest";
                case SuggestReason.MostPotential: return "potential";
                case SuggestReason.NewClass: return "new class";
                case SuggestReason.OtherClass: return "other class";
                case SuggestReason.Youngest: return "youngest";
                case SuggestReason.Eldest: return "eldest";
                default: return "veteran";
            }
        }

        /// <summary>
        /// What the family's choices left on someone, for the picker beside the reason (unity/DESIGN.md,
        /// "Family choices"): "has a score to settle", "taught by Kaan", "in lessons with Kaan", or null.
        /// </summary>
        public static string Note(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            if (person == null || !person.IsBlood) return null;
            if (bloodline.ScoreOf(person) != null) return "has a score to settle";
            var teacher = bloodline.TeacherOf(person);
            if (teacher == null) return null;
            if (person.Training == TrainingState.Training) return Locale.Loc.Format("in lessons with {teacher}", ("teacher", teacher.Name));
            return Locale.Loc.Format("taught by {teacher}", ("teacher", teacher.Name));
        }

        public static string SortWord(CandidateSort sort)
        {
            switch (sort)
            {
                case CandidateSort.Power: return "POWER";
                case CandidateSort.Potential: return "POTENTIAL";
                case CandidateSort.Age: return "AGE";
                default: return "CLASS";
            }
        }

        /// <summary>
        /// Up to three different people who may go down: the strongest; the one
        /// with the most Potential, when that is someone else; the best of a class not yet suggested (a class the house has never sent
        /// down first); the youngest of age, or else the one with the most
        /// seasons. Only people <see cref="Progression.Candidates"/> lists.
        /// </summary>
        public static IReadOnlyList<Suggestion> Suggest(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var candidates = family.Candidates;
            var picks = new List<Suggestion>(MostSuggestions);
            bool Taken(Heir person) => picks.Exists(s => s.Person == person);

            var strongest = Strongest(family);
            if (strongest != null) picks.Add(new Suggestion(strongest, SuggestReason.Strongest));

            // Someone the strongest may look pale beside one day; not when the strongest already is that one.
            var ahead = MostPotential(family);
            if (ahead != null && !Taken(ahead) && PersonScore.RawPotential(family.Bloodline, ahead) > PersonScore.RawPotential(family.Bloodline, strongest))
            {
                picks.Add(new Suggestion(ahead, SuggestReason.MostPotential));
            }

            var sentBefore = new HashSet<HeroClassId>();
            foreach (var person in family.Bloodline.All)
            {
                if (person.IsBlood && (person.Descents > 0 || person.Fate == HeirFate.Fell)) sentBefore.Add(person.Class);
            }

            Heir other = null;
            bool fresh = false;
            foreach (var person in candidates)
            {
                if (Taken(person) || picks.Exists(s => s.Person.Class == person.Class)) continue;
                bool isFresh = !sentBefore.Contains(person.Class);
                if (other == null || (isFresh && !fresh) || (isFresh == fresh && Stronger(family.Bloodline, person, other)))
                {
                    other = person;
                    fresh = isFresh;
                }
            }

            if (other != null) picks.Add(new Suggestion(other, fresh ? SuggestReason.NewClass : SuggestReason.OtherClass));

            // The rest, while there is room: the youngest of age, the one with the most seasons, the eldest.
            Heir youngest = null, veteran = null, eldest = null;
            foreach (var person in candidates)
            {
                if (youngest == null || person.BirthYear > youngest.BirthYear) youngest = person;
                if (person.Seasons > 0 && (veteran == null || person.Seasons > veteran.Seasons)) veteran = person;
                if (eldest == null || person.BirthYear < eldest.BirthYear) eldest = person;
            }

            void Offer(Heir person, SuggestReason reason)
            {
                if (person != null && picks.Count < MostSuggestions && !Taken(person)) picks.Add(new Suggestion(person, reason));
            }

            Offer(youngest, SuggestReason.Youngest);
            Offer(veteran, SuggestReason.Veteran);
            Offer(eldest, SuggestReason.Eldest);
            if (picks.Count > MostSuggestions) picks.RemoveRange(MostSuggestions, picks.Count - MostSuggestions);
            return picks;
        }

        /// <summary>
        /// The picker's first choice: the highest Power; at equal Power the higher Potential, then the younger.
        /// Unlike <see cref="FamilyBot.Strongest"/>, which weighs a burden's run gold, this is the heir most
        /// likely to go deep. Null when nobody may go.
        /// </summary>
        public static Heir Strongest(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            Heir best = null;
            foreach (var person in family.Candidates)
            {
                if (best == null || Stronger(family.Bloodline, person, best)) best = person;
            }

            return best;
        }

        /// <summary>The highest Potential of those who may go; at equal Potential the higher Power, then the younger.</summary>
        private static Heir MostPotential(Progression family)
        {
            var tree = family.Bloodline;
            Heir best = null;
            foreach (var person in family.Candidates)
            {
                if (best == null) { best = person; continue; }
                int c = PersonScore.RawPotential(tree, person).CompareTo(PersonScore.RawPotential(tree, best));
                if (c > 0 || (c == 0 && Stronger(tree, person, best))) best = person;
            }

            return best;
        }

        /// <summary>How many of <paramref name="person"/>'s genes are burdens or quirks: the genes that can cost a descent.</summary>
        public static int Flaws(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            int flaws = 0;
            foreach (var gene in person.Genes)
            {
                if (GeneCatalog.Get(gene).Kind != GeneKind.Gift) flaws++;
            }

            return flaws;
        }

        /// <summary>The living family as "Who goes down?" lines it up: who may go first, the most Power first; then the children; then those who married in.</summary>
        public static List<Heir> LineUp(Progression family) =>
            Sorted(family ?? throw new ArgumentNullException(nameof(family)), FamilyWords.Roster(family.Bloodline), CandidateSort.Power, false);

        /// <summary>Negative when <paramref name="a"/> stands before <paramref name="b"/>: married-in people, who never go down, have no Power and stand last.</summary>
        private static int Compare(Bloodline tree, Heir a, Heir b)
        {
            if (a.IsBlood != b.IsBlood) return a.IsBlood ? -1 : 1;
            return a == b || !a.IsBlood ? 0 : Stronger(tree, a, b) ? -1 : Stronger(tree, b, a) ? 1 : 0;
        }

        private static bool Stronger(Bloodline tree, Heir a, Heir b)
        {
            int c = PersonScore.RawPower(tree, a).CompareTo(PersonScore.RawPower(tree, b));
            if (c == 0) c = PersonScore.RawPotential(tree, a).CompareTo(PersonScore.RawPotential(tree, b));
            return c != 0 ? c > 0 : a.BirthYear > b.BirthYear;
        }

        /// <summary>
        /// <paramref name="people"/> in the order <paramref name="sort"/> asks:
        /// those who may go down first, then by Power or Potential (highest first), age
        /// (eldest first) or class (then Power). With <paramref name="canGoOnly"/>
        /// only those who may go down. A new list; ties keep the given order.
        /// </summary>
        public static List<Heir> Sorted(Progression family, IReadOnlyList<Heir> people, CandidateSort sort, bool canGoOnly)
        {
            var list = new List<(Heir person, int index)>();
            for (int i = 0; i < people.Count; i++)
            {
                bool canGo = family.CheckSend(people[i]) == SendCheck.Ok;
                if (canGoOnly && !canGo) continue;
                list.Add((people[i], i));
            }

            var bloodline = family.Bloodline;
            list.Sort((x, y) =>
            {
                int c = (family.CheckSend(y.person) == SendCheck.Ok).CompareTo(family.CheckSend(x.person) == SendCheck.Ok);
                if (c != 0) return c;
                switch (sort)
                {
                    case CandidateSort.Power:
                        c = Compare(bloodline, x.person, y.person);
                        break;
                    case CandidateSort.Potential:
                        if (x.person.IsBlood && y.person.IsBlood) c = PersonScore.RawPotential(bloodline, y.person).CompareTo(PersonScore.RawPotential(bloodline, x.person));
                        if (c == 0) c = Compare(bloodline, x.person, y.person);
                        break;
                    case CandidateSort.Age:
                        c = bloodline.AgeOf(y.person).CompareTo(bloodline.AgeOf(x.person));
                        break;
                    default:
                        c = ((int)x.person.Class).CompareTo((int)y.person.Class);
                        if (c == 0) c = Compare(bloodline, x.person, y.person);
                        break;
                }

                return c != 0 ? c : x.index.CompareTo(y.index);
            });

            var result = new List<Heir>(list.Count);
            foreach (var item in list) result.Add(item.person);
            return result;
        }
    }
}
