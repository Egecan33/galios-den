using GaliosDen.Core.Lineage;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// An old, crowded house for tests and the <c>?house=12</c> playtest
    /// switch: descents are recorded until the tree holds the asked number of
    /// generations. Every third heir falls, the rest come home, and the
    /// youngest who may go down is sent next, so the heir walks down the tree;
    /// unwed adults of the blood are matched now and then, so many spouses
    /// married in. Optionally a cousin of a cadet branch (no parents in the
    /// tree) comes home at the end, and the last heir falls, so the house
    /// waits on the "Who goes down?" choice. Seeded: the same arguments grow
    /// the same house.
    /// </summary>
    public static class BigHouse
    {
        /// <summary>Generations in the tree: rows from the founder's to the deepest of the blood.</summary>
        public static int Rows(Bloodline bloodline) => bloodline.Generations - LineageTuning.FirstGeneration + 1;

        public static void Grow(Progression family, int generations, int seed, bool cousin = true, bool endFallen = false)
        {
            var random = new SeededRandom((ulong)(seed * 7919 + 13));
            family.TutorialDone = true;
            foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            for (int i = 0; i < 400 && Rows(family.Bloodline) < generations; i++)
            {
                Descend(family, i % 3 == 2);
                MatchAll(family, random);
                // The eldest who may go is sent, so the young stay home to wed and have children: a crowded house.
                var candidates = family.Candidates;
                if (candidates.Count > 0) family.SendDown(candidates[0]);
            }

            if (cousin) family.Bloodline.SummonCadet(random, family.Names);
            if (endFallen) Descend(family, true);
        }

        private static void Descend(Progression family, bool fell)
        {
            var report = new RunReport
            {
                Mode = GameModeId.Bloodline,
                Outcome = fell ? RunOutcome.Fallen : RunOutcome.Escaped,
                Floor = 3,
                GoldCarried = 40,
                KillerName = fell ? "The Hexmother" : null,
            };
            family.Record(report);
        }

        /// <summary>Weds every unwed adult of the blood who may wed to one of their suitors (the dowry is not asked: a playtest house).</summary>
        private static void MatchAll(Progression family, IRandom random)
        {
            var bloodline = family.Bloodline;
            foreach (var person in new System.Collections.Generic.List<Heir>(bloodline.Living))
            {
                if (bloodline.CheckMatch(person) != MatchCheck.Ok) continue;
                var suitors = bloodline.SuitorsFor(person, family.Names);
                if (suitors.Count == 0) continue;
                bloodline.Match(person, random.Range(0, suitors.Count - 1), family.Names);
            }
        }
    }
}
