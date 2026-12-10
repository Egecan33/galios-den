using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// The numbers of the living family (unity/DESIGN.md, "The Living
    /// Family"): the calendar, ages, marriages, births and might. Kept in one
    /// place so the Codex, the cards and the rules can never disagree.
    /// </summary>
    public static class FamilyTuning
    {
        // The calendar

        /// <summary>The year the house is founded in: "Year 1 of the House".</summary>
        public const int FoundingYear = 1;

        /// <summary>Lines of "Meanwhile at the manor" the family keeps, and saves: the latest forty.</summary>
        public const int ChronicleKept = 40;

        /// <summary>The founder's age when the house is founded.</summary>
        public const int FounderAge = 26;

        /// <summary>Ages of the founder's children when the house is founded.</summary>
        public static readonly IReadOnlyList<int> FoundingChildrenAges = new[] { 4, 1 };

        /// <summary>Fewest and most years a descent takes; the step is rolled between them.</summary>
        public const int YearsPerDescentMin = 3;

        public const int YearsPerDescentMax = 5;

        // Ages

        /// <summary>A person of the blood may go down from this age.</summary>
        public const int ComingOfAge = 16;

        /// <summary>A person may wed from this age (a match the player arranges).</summary>
        public const int MarriageAge = 18;

        /// <summary>From this age an unwed adult may marry on their own.</summary>
        public const int SelfMatchAge = 20;

        /// <summary>Unwed adults past this age stay unwed.</summary>
        public const int LastMarriageAge = 50;

        /// <summary>Lifespan rolled at birth, before genes.</summary>
        public const int LifespanMin = 60;

        public const int LifespanMax = 80;

        /// <summary>No gene pushes a lifespan outside these bounds.</summary>
        public const int LifespanFloor = 50;

        public const int LifespanCeiling = 90;

        /// <summary>Years a gene adds to (or takes from) a lifespan.</summary>
        public static int LifespanShift(GeneId gene)
        {
            switch (gene)
            {
                case GeneId.IronGut: return 6;
                case GeneId.OldSoul: return 8;
                case GeneId.Stonehide: return 4;
                case GeneId.CursedBlood: return -8;
                case GeneId.GlassCannon: return -6;
                case GeneId.Restless: return -4;
                default: return 0;
            }
        }

        // Marriages

        /// <summary>Chance an unwed adult of <see cref="SelfMatchAge"/> marries on their own during a step of years.</summary>
        public const int SelfMatchPercent = 35;

        /// <summary>The chance grows this much for every year past <see cref="SelfMatchAge"/>.</summary>
        public const int SelfMatchPercentPerYear = 5;

        public const int SelfMatchPercentMax = 80;

        /// <summary>Suitors on the match sheet.</summary>
        public const int Suitors = 3;

        /// <summary>A suitor's age is the person's own, give or take this many years.</summary>
        public const int SuitorAgeSpread = 4;

        /// <summary>Relative odds of a spouse carrying 0, 1 or 2 genes.</summary>
        public static readonly IReadOnlyList<int> SpouseGeneWeights = new[] { 40, 45, 15 };

        /// <summary>Dowry a suitor asks for each Gift they carry.</summary>
        public const int DowryPerGift = 120;

        /// <summary>Dowry for each point of the suitor's house renown.</summary>
        public const int DowryPerRenown = 60;

        /// <summary>Chance a suitor's house has one point of renown; a second point at the same chance again.</summary>
        public const int RenownPercent = 35;

        // Births

        /// <summary>A couple has children while both are at most this old.</summary>
        public const int FertileUntil = 45;

        /// <summary>Chance a childless couple has a child during a step of years.</summary>
        public const int BirthPercent = 75;

        /// <summary>The chance falls this much for every child the couple already has.</summary>
        public const int BirthPercentPerChild = 12;

        /// <summary>The chance falls this much when the older partner is past <see cref="LateParentAge"/>.</summary>
        public const int LateParentPenalty = 15;

        public const int LateParentAge = 40;

        /// <summary>Living people of the blood the manor can house; no child is born past it.</summary>
        public const int HouseRoom = 14;

        /// <summary>Chance a child carries a gene neither parent has.</summary>
        public const int NewGenePercent = 35;

        /// <summary>Chance a child takes a gene from each parent who has one.</summary>
        public const int GeneFromParentPercent = 50;

        /// <summary>Chance a gene both parents carry runs true in a child (it is inherited and true-bred).</summary>
        public const int TrueBredPercent = 70;

        // Might

        /// <summary>A season comes from a descent reaching this floor (and one more per boss felled).</summary>
        public const int SeasonFloor = 3;

        /// <summary>Veterans: might per season of experience, and the most seasons can give.</summary>
        public const int MightPerSeason = 1;

        public const int VeteranCap = 4;

        /// <summary>Great age takes one point of might every <see cref="AgeDeclineYears"/> past this age.</summary>
        public const int AgeDeclineFrom = 50;

        public const int AgeDeclineYears = 5;

        /// <summary>The veteran part never falls below this (a frail elder).</summary>
        public const int VeteranFloor = -4;

        /// <summary>Blood: a child starts this much stronger than its blood parent when that parent was proven.</summary>
        public const int BloodPerProvenParent = 1;

        /// <summary>Blood from each true-bred gene.</summary>
        public const int BloodPerTrueBred = 1;

        /// <summary>The blood part's hard cap.</summary>
        public const int BloodCap = 5;

        /// <summary>The whole might's hard cap: blood and veteran together.</summary>
        public const int MightCap = 8;

        /// <summary>The whole might's floor.</summary>
        public const int MightFloor = -4;

        // Summons

        /// <summary>Age of a cadet cousin who answers the summons.</summary>
        public const int CadetAge = 20;

        // Family choices (unity/DESIGN.md, "Family choices").

        /// <summary>Suitors of the house (a distant cousin of a cadet branch) offered beside the outsiders.</summary>
        public const int HouseSuitors = 1;

        /// <summary>Chance a house suitor carries each gene of the one they would marry.</summary>
        public const int HouseSuitorSharePercent = 60;

        /// <summary>Descents a teacher's lessons take.</summary>
        public const int TrainingSteps = 2;

        /// <summary>The youngest a pupil can be.</summary>
        public const int PupilAge = 10;

        /// <summary>The most might a finished lesson gives: half the teacher's seasons, rounded up.</summary>
        public const int TaughtMightCap = 2;

        /// <summary>
        /// Extra damage against the foe who took a parent or a teacher, in percent. 5, not 10: over 150 simulated
        /// families both moved a Legendary in the first 30 descents alike (Average 0.19 to 0.23, Strong 0.33), and
        /// 5 keeps the 20-family ledger band (0.45) with room (unity/DESIGN.md, "Family choices").
        /// </summary>
        public const int ScorePercent = 5;

        /// <summary>Might of someone raised by the house after both parents died.</summary>
        public const int RaisedMight = 1;

        /// <summary>Most years rolled forward waiting for a child to come of age before a cadet is summoned.</summary>
        public const int MostYearsToWait = 20;
    }
}
