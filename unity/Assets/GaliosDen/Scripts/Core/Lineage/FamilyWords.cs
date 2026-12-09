using System;
using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Plain words for the living family on screen: why someone cannot go
    /// down, who they are to the house, their age and might. Kept in Core so
    /// the picker, the cards and the tree say the same thing, and tests can
    /// read it.
    /// </summary>
    public static class FamilyWords
    {
        /// <summary>The short lock line on the picker's button, or null when the person may go down.</summary>
        public static string SendLock(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            switch (bloodline.CheckSend(person))
            {
                case SendCheck.Ok: return null;
                case SendCheck.NotOfTheBlood: return "Married in: cannot go down";
                case SendCheck.Dead: return "Gone from the house";
                case SendCheck.TooYoung:
                {
                    int years = FamilyTuning.ComingOfAge - bloodline.AgeOf(person);
                    return years == 1 ? "Comes of age next year" : $"Comes of age in {years} years";
                }

                default: return "Not of this family";
            }
        }

        /// <summary>The whole reason, one sentence, for the card under the button. Null when the person may go down.</summary>
        public static string SendReason(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            switch (bloodline.CheckSend(person))
            {
                case SendCheck.Ok: return null;
                case SendCheck.NotOfTheBlood:
                    return $"{bloodline.Called(person)} married into the house. Only those born of the blood may go down into Gabalio's Den.";
                case SendCheck.Dead:
                    return person.Fate == HeirFate.Fell ? $"{person.Name} fell in the den." : $"{person.Name} died of old age.";
                case SendCheck.TooYoung:
                    return $"{person.Name} is {bloodline.AgeOf(person)}. Children may go down once they are {FamilyTuning.ComingOfAge}.";
                default:
                    return "Not of this family.";
            }
        }

        /// <summary>"Of the blood", "Married in from House Merrow" or "Cadet branch".</summary>
        public static string KinLine(Heir person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            switch (person.Kin)
            {
                case Kin.MarriedIn: return person.House != null ? "Married in from House " + person.House : "Married in";
                case Kin.Cadet: return "Cadet branch";
                default: return "Of the blood";
            }
        }

        /// <summary>"23 years old", "Died at 71", "Fell at 24".</summary>
        public static string AgeLine(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            int age = bloodline.AgeOf(person);
            if (person.Fate == HeirFate.Fell) return "Fell at " + age;
            if (!person.IsAlive) return "Died at " + age;
            return age == 1 ? "1 year old" : age + " years old";
        }

        /// <summary>"Might +6%" (blood and veteran together), or null at zero.</summary>
        public static string Might(int might) => might == 0 ? null : (might > 0 ? "Might +" : "Might ") + might + "%";

        /// <summary>"Blood 3 · Veteran 2 · +5% max HP and damage", the might's parts for the card.</summary>
        public static string MightParts(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            int might = bloodline.MightOf(person);
            int blood = Math.Min(FamilyTuning.BloodCap, Math.Max(0, person.BloodMight));
            int veteran = bloodline.VeteranMightOf(person);
            string effect = might == 0 ? "no change to max HP or damage" : $"{(might > 0 ? "+" : "")}{might}% max HP and damage dealt";
            return $"Blood {blood}  ·  Veteran {Signed(veteran)}  ·  {effect}";
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        /// <summary>"TRUE-BRED", "FROM ELIF", "INHERITED" or null: where a gene came from.</summary>
        public static string Provenance(Bloodline bloodline, Heir person, GeneId gene)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            if (person.IsTrueBred(gene)) return "TRUE-BRED";
            if (person.IsFromOtherParent(gene))
            {
                var other = bloodline?.OtherParentOf(person);
                return other != null ? "FROM " + other.Name.ToUpperInvariant() : "FROM THE OTHER PARENT";
            }

            if (person.IsInherited(gene))
            {
                var parent = bloodline?.ParentOf(person);
                return parent != null ? "FROM " + parent.Name.ToUpperInvariant() : "INHERITED";
            }

            return null;
        }

        /// <summary>
        /// The living family in the picker's order: everyone who may go down
        /// (oldest generation first, then by age), then the living who married
        /// in, then the children not yet of age.
        /// </summary>
        public static IReadOnlyList<Heir> Roster(Bloodline bloodline)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var ready = new List<Heir>();
            var married = new List<Heir>();
            var young = new List<Heir>();
            foreach (var person in bloodline.Living)
            {
                if (bloodline.CheckSend(person) == SendCheck.Ok) ready.Add(person);
                else if (!person.IsBlood) married.Add(person);
                else young.Add(person);
            }

            ready.Sort((a, b) => a.Generation != b.Generation ? a.Generation.CompareTo(b.Generation) : a.BirthYear.CompareTo(b.BirthYear));
            young.Sort((a, b) => a.BirthYear.CompareTo(b.BirthYear));
            ready.AddRange(married);
            ready.AddRange(young);
            return ready;
        }

        /// <summary>"23 years old · Of the blood · Might +4% · 2 descents".</summary>
        public static string Who(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var text = new StringBuilder(AgeLine(bloodline, person));
            text.Append("  \u00B7  ").Append(KinLine(person));
            string might = person.IsBlood ? Might(bloodline.MightOf(person)) : null;
            if (might != null) text.Append("  \u00B7  ").Append(might);
            if (person.Descents > 0) text.Append("  \u00B7  ").Append(person.Descents == 1 ? "1 descent" : person.Descents + " descents");
            return text.ToString();
        }

        /// <summary>"Child of Kaan and Elif of House Merrow. Wed to Mira of House Vey. 2 children." or null.</summary>
        public static string Relations(Bloodline bloodline, Heir person)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var text = new List<string>();
            string parents = bloodline.ParentsLine(person);
            if (parents != null) text.Add(char.ToUpperInvariant(parents[0]) + parents.Substring(1) + ".");
            var spouse = bloodline.SpouseOf(person);
            if (spouse != null) text.Add((spouse.IsAlive || !person.IsAlive ? "Wed to " : "Widowed of ") + bloodline.Called(spouse) + ".");
            int children = bloodline.ChildrenOf(person).Count;
            if (children > 0) text.Add(children == 1 ? "1 child." : children + " children.");

            // Each sentence is translated on its own.
            return text.Count > 0 ? Loc.Join(" ", text) : null;
        }

        /// <summary>Why no match can be arranged, or null when one can. <paramref name="dowry"/> is the suitor's, for <see cref="MatchCheck.NeedsGold"/>.</summary>
        public static string MatchLock(MatchCheck check, int dowry = 0)
        {
            switch (check)
            {
                case MatchCheck.Ok: return null;
                case MatchCheck.NotOfTheBlood: return "Married in: matches are for the blood";
                case MatchCheck.Dead: return "Gone from the house";
                case MatchCheck.TooYoung: return $"Too young to wed before {FamilyTuning.MarriageAge}";
                case MatchCheck.AlreadyWed: return "Already wed";
                case MatchCheck.NeedsGold: return $"The dowry is {dowry} gold";
                default: return "Not of this family";
            }
        }

        /// <summary>"Renown 2: the children are born with +2 blood might", or a plain line at 0.</summary>
        public static string RenownLine(Heir suitor)
        {
            if (suitor == null) throw new ArgumentNullException(nameof(suitor));
            if (suitor.Renown <= 0) return "No renown";
            return $"Renown {suitor.Renown}: the children are born with +{suitor.Renown} blood might";
        }

        /// <summary>"Bard  ·  24 years old  ·  House Vey".</summary>
        public static string SuitorLine(Bloodline bloodline, Heir suitor)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            if (suitor == null) throw new ArgumentNullException(nameof(suitor));
            int age = bloodline.Year - suitor.BirthYear;
            return $"{suitor.ClassInfo.Name}  \u00B7  {age} years old" + (suitor.House != null ? "  \u00B7  House " + suitor.House : string.Empty);
        }

        /// <summary>The chronicle's heading for one step of years.</summary>
        public const string ChronicleTitle = "Meanwhile at the manor";

        /// <summary>A plain word for a chronicle line, for its icon's caption and tests.</summary>
        public static string KindWord(ChronicleKind kind)
        {
            switch (kind)
            {
                case ChronicleKind.Wedding: return "A wedding";
                case ChronicleKind.Birth: return "A birth";
                case ChronicleKind.ComingOfAge: return "Of age";
                case ChronicleKind.DeathOfAge: return "A death";
                case ChronicleKind.CadetSummoned: return "A cousin";
                default: return "Years";
            }
        }
    }
}
