using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// How a marriage came about (unity/DESIGN.md, "Family choices"). Saved by
    /// name on both partners; a marriage from before it was kept reads
    /// <see cref="Unknown"/>. New kinds go at the end.
    /// </summary>
    public enum MatchKind
    {
        /// <summary>Wed before marriages were recorded.</summary>
        Unknown,

        /// <summary>A match the house arranged with a suitor of another house: new blood.</summary>
        Outsider,

        /// <summary>A match within the house: a distant cousin of a cadet branch, never close kin.</summary>
        House,

        /// <summary>Married on their own when no match was arranged in time: always an outsider.</summary>
        OnTheirOwn,
    }

    /// <summary>A pupil's lessons with a teacher. New states go at the end.</summary>
    public enum TrainingState
    {
        /// <summary>Never had a teacher.</summary>
        None,

        /// <summary>Learning now; <see cref="Heir.TrainingDone"/> of <see cref="FamilyTuning.TrainingSteps"/> descents done.</summary>
        Training,

        /// <summary>The lessons are complete.</summary>
        Finished,

        /// <summary>The teacher died, or the pupil went down, before the end: a part was kept.</summary>
        CutShort,
    }

    /// <summary>What a death or a training leaves on someone. New marks go at the end.</summary>
    public enum FamilyMarkKind
    {
        /// <summary>A parent or teacher fell to a foe while this one was a child or a pupil.</summary>
        ScoreToSettle,

        /// <summary>Both parents died before this one came of age.</summary>
        RaisedByTheHouse,

        /// <summary>The lessons stopped before the end.</summary>
        UnfinishedLessons,
    }

    /// <summary>One mark on a person: what it is, who it is about and, for a score, the foe.</summary>
    public sealed class FamilyMark
    {
        public FamilyMark(FamilyMarkKind kind, Heir about, string foe = null)
        {
            Kind = kind;
            About = about;
            Foe = foe;
        }

        public FamilyMarkKind Kind { get; }

        /// <summary>The parent or teacher the mark remembers; null for <see cref="FamilyMarkKind.RaisedByTheHouse"/>.</summary>
        public Heir About { get; }

        /// <summary>The foe of a score to settle ("The Hexmother").</summary>
        public string Foe { get; }

        /// <summary>The mark's name, one or two words.</summary>
        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case FamilyMarkKind.ScoreToSettle: return "A score to settle";
                    case FamilyMarkKind.RaisedByTheHouse: return "Raised by the house";
                    default: return "Unfinished lessons";
                }
            }
        }

        /// <summary>The mark's one line of effect.</summary>
        public string Effect
        {
            get
            {
                switch (Kind)
                {
                    case FamilyMarkKind.ScoreToSettle:
                        return Loc.Format("+{0}% damage against {foe}", ("0", FamilyTuning.ScorePercent), ("foe", Prose.MidSentence(Foe)));
                    case FamilyMarkKind.RaisedByTheHouse:
                        return $"+{FamilyTuning.RaisedMight} might: the whole house brought them up";
                    default:
                        return "Kept part of the lessons";
                }
            }
        }
    }

    /// <summary>
    /// The family's choices and what they leave (unity/DESIGN.md, "Family
    /// choices"): taught techniques by the teacher's class, and the marks deaths
    /// leave on those left behind, read from the death records.
    /// </summary>
    public static class FamilyChoices
    {
        /// <summary>The technique a teacher of <paramref name="teacherClass"/> passes on: its name.</summary>
        public static string TechniqueName(HeroClassId teacherClass)
        {
            switch (teacherClass)
            {
                case HeroClassId.Knight: return "Shield Drill";
                case HeroClassId.Duelist: return "Fencing Lesson";
                case HeroClassId.Brute: return "Heavy Swing";
                case HeroClassId.Alchemist: return "Field Remedy";
                default: return "Old Songs";
            }
        }

        /// <summary>The technique's effect in one line, at full strength.</summary>
        public static string TechniqueText(HeroClassId teacherClass)
        {
            switch (teacherClass)
            {
                case HeroClassId.Knight: return "Dodge window +8%";
                case HeroClassId.Duelist: return "Perfect window +6%";
                case HeroClassId.Brute: return "Damage +4%";
                case HeroClassId.Alchemist: return "Potions heal 15% more";
                default: return "+5% gold from every descent";
            }
        }

        /// <summary>
        /// The technique as a hero modifier at <paramref name="percent"/>% of its
        /// strength (100 when the lessons finished, less when cut short).
        /// </summary>
        public static HeroModifier Technique(HeroClassId teacherClass, int percent)
        {
            double share = Math.Max(0, Math.Min(100, percent)) / 100.0;
            if (share <= 0) return HeroModifier.None;
            switch (teacherClass)
            {
                case HeroClassId.Knight: return new HeroModifier { DodgeWindowScale = 1 + 0.08 * share };
                case HeroClassId.Duelist: return new HeroModifier { PerfectScale = 1 + 0.06 * share };
                case HeroClassId.Brute: return new HeroModifier { OutgoingScale = 1 + 0.04 * share };
                case HeroClassId.Alchemist: return new HeroModifier { PotionHealScale = 1 + 0.15 * share };
                default: return new HeroModifier { RunGoldPercent = (int)Math.Round(5 * share) };
            }
        }

        /// <summary>The technique a person learned, or <see cref="HeroModifier.None"/>.</summary>
        public static HeroModifier TechniqueOf(Heir person)
        {
            if (person == null || person.Training == TrainingState.None || person.Training == TrainingState.Training) return HeroModifier.None;
            return Technique(person.TaughtClass, person.TechniquePercent);
        }
    }
}
