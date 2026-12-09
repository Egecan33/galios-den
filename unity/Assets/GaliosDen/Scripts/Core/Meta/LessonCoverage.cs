using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The coverage rule for lessons (unity/DESIGN.md, "Lessons and the
    /// Codex"): every mechanic the player has to act on or understand has a
    /// lesson, shown the first time it matters and kept in the Codex. This is
    /// the explicit list; <c>LessonCoverageTests</c> fails when one of them has
    /// no lesson. Catalog items (each gene, sword, curse) are covered by their
    /// category's lesson plus a Codex page of their own, so they are not listed one by one.
    /// </summary>
    public static class LessonCoverage
    {
        private static readonly List<KeyValuePair<string, string>> Rows = Build();

        /// <summary>(mechanic, lesson id) pairs, in the order the game meets them.</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> Mechanics => Rows;

        private static List<KeyValuePair<string, string>> Build()
        {
            var rows = new List<KeyValuePair<string, string>>();
            void Add(string mechanic, string id) => rows.Add(new KeyValuePair<string, string>(mechanic, id));

            foreach (BasicLesson basic in Enum.GetValues(typeof(BasicLesson))) Add("the duel: " + basic, LessonCatalog.BasicId(basic));
            foreach (PatternId pattern in Enum.GetValues(typeof(PatternId))) Add("attack " + pattern, LessonCatalog.AttackId(pattern));
            foreach (EliteTrait trait in Enum.GetValues(typeof(EliteTrait))) Add("trait " + trait, LessonCatalog.TraitId(trait));
            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId))) Add("room controls: " + room, LessonCatalog.RoomId(room));
            foreach (GameModeId mode in Enum.GetValues(typeof(GameModeId))) Add("mode rules: " + mode, LessonCatalog.ModeId(mode));
            foreach (GearLesson gear in Enum.GetValues(typeof(GearLesson))) Add("gear: " + gear, LessonCatalog.GearId(gear));
            foreach (LiveLesson live in Enum.GetValues(typeof(LiveLesson))) Add("today: " + live, LessonCatalog.LiveId(live));
            foreach (PactLesson pact in Enum.GetValues(typeof(PactLesson))) Add("the pact: " + pact, LessonCatalog.PactId(pact));
            foreach (FamilyLesson family in Enum.GetValues(typeof(FamilyLesson))) Add("the family: " + family, LessonCatalog.FamilyId(family));
            foreach (DiscoveryLesson discovery in Enum.GetValues(typeof(DiscoveryLesson))) Add("between fights: " + discovery, LessonCatalog.DiscoveryId(discovery));
            Add("den events", DenLessons.EventsId);
            foreach (var sense in DenLessons.Senses) Add("sense " + sense, DenLessons.GeneLessonId(sense));
            Add("the secret boss", LessonCatalog.BossLessonId(BossId.UltimateGalio));
            return rows;
        }
    }
}
