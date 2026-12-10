using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The living family's lessons, their pictures, and the match sheet's words.</summary>
    public sealed class FamilyLessonTests
    {
        [Test]
        public void Every_family_rule_has_a_listed_lesson_with_a_picture()
        {
            var pictures = new[]
            {
                LessonCatalog.FamilyTreePicture, LessonCatalog.MarriedInPicture, LessonCatalog.MightPicture,
                LessonCatalog.MatchPicture, LessonCatalog.ChroniclePicture, LessonCatalog.TreeViewsPicture,
                LessonCatalog.HouseMatchPicture, LessonCatalog.TrainingPicture, LessonCatalog.MarksPicture,
            };
            foreach (FamilyLesson rule in Enum.GetValues(typeof(FamilyLesson)))
            {
                var lesson = LessonCatalog.For(rule);
                Assert.That(lesson.Kind, Is.EqualTo(LessonKind.Family), rule.ToString());
                Assert.That(LessonCatalog.All.Contains(lesson), Is.True, "the Codex lists it");
                Assert.That(pictures, Does.Contain(lesson.Picture), rule + " has a picture, never text alone");
                Assert.That(lesson.Lines.Count, Is.GreaterThanOrEqualTo(2));
            }

            Assert.That(LessonCatalog.All.Where(l => l.Kind == LessonKind.Family && l.Picture != null).Select(l => l.Picture).Distinct().Count(), Is.EqualTo(pictures.Length));

            // The one picture outside the family's lessons is the rule for continuing a descent, drawn by the same kit.
            var others = LessonCatalog.All.Where(l => l.Kind != LessonKind.Family && l.Picture != null).ToList();
            Assert.That(others.Select(l => l.Id), Is.EqualTo(new[] { LessonCatalog.For(BasicLesson.Continue).Id }));
            Assert.That(others[0].Picture, Is.EqualTo(LessonCatalog.ResumePicture));
            Assert.That(LessonCatalog.For(FamilyLesson.MarriedIn).Lines.Any(l => l.Contains("Gabalio's Den")), Is.True);
        }

        [Test]
        public void The_match_words_say_why_and_what_renown_gives()
        {
            Assert.That(FamilyWords.MatchLock(MatchCheck.Ok), Is.Null);
            Assert.That(FamilyWords.MatchLock(MatchCheck.NeedsGold, 240), Is.EqualTo("The dowry is 240 gold"));
            Assert.That(FamilyWords.MatchLock(MatchCheck.AlreadyWed), Is.EqualTo("Already wed"));
            Assert.That(FamilyWords.MatchLock(MatchCheck.NotOfTheBlood), Does.StartWith("Married in"));

            var house = Bloodline.Found(new TestNursery(), new SeededRandom(8));
            var random = new SeededRandom(81);
            Heir adult = null;
            for (int i = 0; i < 12 && adult == null; i++)
            {
                house.PassYears(random);
                adult = house.Living.FirstOrDefault(p => house.CheckMatch(p) == MatchCheck.Ok);
            }

            Assert.That(adult, Is.Not.Null, "someone grows up unwed");
            var suitors = house.SuitorsFor(adult);
            Assert.That(suitors.Count, Is.EqualTo(FamilyTuning.Suitors + FamilyTuning.HouseSuitors));
            foreach (var suitor in suitors)
            {
                Assert.That(FamilyWords.SuitorLine(house, suitor), Does.StartWith(suitor.ClassInfo.Name).And.Contain("House " + suitor.House));
                string renown = FamilyWords.RenownLine(suitor);
                if (suitor.Renown > 0) Assert.That(renown, Does.Contain("+" + suitor.Renown + " blood might"));
                else Assert.That(renown, Is.EqualTo("No renown"));
            }
        }
    }
}
