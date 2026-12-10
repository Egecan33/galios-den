using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Core.Meta
{
    /// <summary>Why a person is suggested in the "Who goes down?" picker: one plain word each.</summary>
    public enum SuggestReason
    {
        /// <summary>The highest might (the bot's pick).</summary>
        Strongest,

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
        Might,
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
    /// reason, then everyone in a list sorted by might, age or class.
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
                case CandidateSort.Might: return "MIGHT";
                case CandidateSort.Age: return "AGE";
                default: return "CLASS";
            }
        }

        /// <summary>
        /// Up to three different people who may go down: the strongest; the
        /// best of a class not yet suggested (a class the house has never sent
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
                if (other == null || (isFresh && !fresh) || (isFresh == fresh && Stronger(family, person, other)))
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
        /// The picker's first choice: the most might; at equal might the one with fewer burdens and quirks
        /// (a Glutton carries three potions of a kind), then more gifts, then the younger. Unlike <see cref="FamilyBot.Strongest"/>,
        /// which weighs a burden's run gold, this is the heir most likely to go deep. Null when nobody may go.
        /// </summary>
        public static Heir Strongest(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            Heir best = null;
            foreach (var person in family.Candidates)
            {
                if (best == null) { best = person; continue; }
                int ma = family.Might(person), mb = family.Might(best);
                if (ma != mb) { if (ma > mb) best = person; continue; }
                int fa = Flaws(person), fb = Flaws(best);
                if (fa != fb) { if (fa < fb) best = person; continue; }
                int ga = person.Genes.Count - fa, gb = best.Genes.Count - fb;
                if (ga != gb) { if (ga > gb) best = person; continue; }
                if (person.BirthYear > best.BirthYear) best = person;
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

        private static bool Stronger(Progression family, Heir a, Heir b)
        {
            int ma = family.Might(a), mb = family.Might(b);
            return ma != mb ? ma > mb : a.BirthYear > b.BirthYear;
        }

        /// <summary>
        /// <paramref name="people"/> in the order <paramref name="sort"/> asks:
        /// those who may go down first, then by might (highest first), age
        /// (eldest first) or class (then might). With <paramref name="canGoOnly"/>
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
                    case CandidateSort.Might:
                        c = family.Might(y.person).CompareTo(family.Might(x.person));
                        break;
                    case CandidateSort.Age:
                        c = bloodline.AgeOf(y.person).CompareTo(bloodline.AgeOf(x.person));
                        break;
                    default:
                        c = ((int)x.person.Class).CompareTo((int)y.person.Class);
                        if (c == 0) c = family.Might(y.person).CompareTo(family.Might(x.person));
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
