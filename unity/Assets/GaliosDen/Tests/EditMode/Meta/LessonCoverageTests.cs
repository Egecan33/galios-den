using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The lesson half of the coverage rule (unity/DESIGN.md, "Lessons and the
    /// Codex"): every mechanic on the explicit list has a lesson with words of
    /// its own, and a lesson is short enough to read at a glance.
    /// </summary>
    public class LessonCoverageTests
    {
        [Test]
        public void Every_listed_mechanic_has_a_lesson()
        {
            var missing = LessonCoverage.Mechanics
                .Where(row => LessonCatalog.Get(row.Value) == null)
                .Select(row => row.Key + " (" + row.Value + ")")
                .ToList();
            Assert.That(missing, Is.Empty, "mechanics without a lesson");
        }

        [Test]
        public void The_list_names_each_lesson_once_and_covers_every_lesson_kind()
        {
            var ids = LessonCoverage.Mechanics.Select(row => row.Value).ToList();
            Assert.That(ids, Is.Unique);
            var kinds = new HashSet<LessonKind>(ids.Select(id => LessonCatalog.Get(id)).Where(l => l != null).Select(l => l.Kind));
            foreach (LessonKind kind in System.Enum.GetValues(typeof(LessonKind)))
                Assert.That(kinds, Does.Contain(kind), kind + " has no mechanic on the list");
        }

        [Test]
        public void Every_class_active_has_a_short_first_use_tip()
        {
            foreach (var info in HeroClassCatalog.All.Where(c => c.Ability != AbilityId.None))
            {
                var tip = LessonCatalog.For(info.Ability);
                Assert.That(tip, Is.Not.Null, info.AbilityName + " has no first-use tip");
                Assert.That(tip.Title, Is.EqualTo(info.AbilityName), tip.Id);
                Assert.That(LessonCatalog.All, Does.Contain(tip), tip.Id + " is not in the Codex's list");
                // A tip, never a card that stops a fight.
                Assert.That(LessonNeeds.Of(tip), Is.EqualTo(LessonNeed.GoodToKnow), tip.Id);
                Assert.That(tip.Lines.Count, Is.InRange(1, 2), tip.Id);
                foreach (var line in tip.Lines) Assert.That(line.Length, Is.LessThanOrEqualTo(90), tip.Id + ": " + line);
                Assert.That(string.Join(" ", tip.Lines), Does.Contain("Focus"), tip.Id + " does not say what it costs");
            }

            Assert.That(LessonCatalog.For(AbilityId.None), Is.Null);
        }

        [Test]
        public void Discovery_lessons_are_short_and_in_the_games_name()
        {
            foreach (DiscoveryLesson which in System.Enum.GetValues(typeof(DiscoveryLesson)))
            {
                var lesson = LessonCatalog.For(which);
                Assert.That(lesson.Kind, Is.EqualTo(LessonKind.Discovery));
                Assert.That(lesson.Lines.Count, Is.InRange(2, 3), lesson.Id);
                foreach (var line in lesson.Lines) Assert.That(line.Length, Is.LessThanOrEqualTo(120), lesson.Id + ": " + line);
            }
        }

        [Test]
        public void The_years_line_counts_what_the_chronicle_holds()
        {
            var chronicle = new[]
            {
                new ChronicleEvent(ChronicleKind.YearsPassed, 9, -1, -1, "4 years passed. It is Year 9 of the House."),
                new ChronicleEvent(ChronicleKind.Birth, 8, 3, 1, "A child was born."),
                new ChronicleEvent(ChronicleKind.Wedding, 7, 2, 4, "Someone wed."),
                new ChronicleEvent(ChronicleKind.Birth, 9, 5, 1, "Another child was born."),
            };
            Assert.That(ChronicleDigest.Line(4, 9, chronicle), Is.EqualTo("4 years pass at home: it is Year 9. 2 births, 1 wedding."));
            Assert.That(ChronicleDigest.Line(1, 2, new ChronicleEvent[0]), Is.EqualTo("1 year passes at home: it is Year 2."));
            Assert.That(ChronicleDigest.Line(0, 2, chronicle), Is.Null);
        }
    }
}
