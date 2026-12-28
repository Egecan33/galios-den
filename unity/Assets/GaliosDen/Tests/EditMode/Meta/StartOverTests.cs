using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;

using NUnit.Framework;

namespace GaliosDen.Core.Tests.Meta
{
    /// <summary>Reset all progress, the Tips switch and the Hall's music in the family's record.</summary>
    public sealed class StartOverTests
    {
        private static Progression Played()
        {
            var family = Progression.NewGame(new SeededRandom(11), "en");
            family.RenameHouse("Hartwell");
            family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 900 });
            family.OfferChildren(new SeededRandom(3));
            family.ChooseHeir(0);
            family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 200, KillerName = "Bone Hound" });
            foreach (var lesson in LessonCatalog.All.Take(5)) family.MarkLearned(lesson);
            family.Codex.Read("page:one");
            family.Muted = true;
            family.ReducedMotion = true;
            family.Haptics = false;
            family.VisualCues = true;
            family.Graphics = 1;
            family.HallMusic = "crypt";
            return family;
        }

        [Test]
        public void Starting_over_founds_a_new_family_and_keeps_only_the_device_preferences()
        {
            var family = Played();
            string founder = family.Bloodline.Founder.Name;
            Assert.That(family.Stats.Runs, Is.EqualTo(2));
            int changed = 0;
            family.Changed += () => changed++;

            family.StartOver(new SeededRandom(99));

            Assert.That(changed, Is.GreaterThan(0), "the caller must hear of it to save");
            Assert.That(family.Stats.Runs, Is.EqualTo(0));
            Assert.That(family.Wallet, Is.EqualTo(0));
            Assert.That(family.Bloodline.Year, Is.EqualTo(1));
            Assert.That(family.Bloodline.All.Count, Is.LessThanOrEqualTo(4));
            Assert.That(family.Bloodline.All.Any(p => p.Name == founder && p.Generation > 1), Is.False);
            Assert.That(family.AwaitsHouseName, Is.True, "the new house asks for its name");
            Assert.That(family.Codex.Lessons, Is.Empty);
            Assert.That(family.Codex.ReadPages, Is.Empty);
            Assert.That(family.TutorialDone, Is.False);
            Assert.That(family.CreditsSeen, Is.False);
            Assert.That(System.Enum.GetValues(typeof(BuildingId)).Cast<BuildingId>().Sum(b => family.Manor.Level(b)), Is.EqualTo(0));
            Assert.That(family.Live.Renown, Is.EqualTo(0));

            Assert.That(family.Muted, Is.True);
            Assert.That(family.ReducedMotion, Is.True);
            Assert.That(family.Haptics, Is.False);
            Assert.That(family.VisualCues, Is.True, "Visual sound cues is a device preference: reset keeps it");
            Assert.That(family.Graphics, Is.EqualTo(1), "Graphics is a device preference: reset keeps it");
            Assert.That(family.Language, Is.EqualTo("en"));
            Assert.That(family.HallMusic, Is.EqualTo("crypt"));

            var reloaded = new Progression(family.ToSaveData());
            Assert.That(reloaded.Stats.Runs, Is.EqualTo(0));
            Assert.That(reloaded.HallMusic, Is.EqualTo("crypt"));
            Assert.That(reloaded.Muted, Is.True);
        }

        [Test]
        public void With_the_tips_off_a_lesson_is_passed_by_noted_and_left_unread()
        {
            var family = Progression.NewGame(new SeededRandom(5));
            var lesson = LessonCatalog.All[0];
            Assert.That(family.Tips, Is.True, "the tips are on by default");
            family.Tips = false;

            Assert.That(family.HasLearned(lesson), Is.True, "no card asks to be shown");
            family.MarkLearned(lesson);
            Assert.That(family.Codex.HasLearned(lesson.Id), Is.False, "it stays unread in the Codex");
            Assert.That(family.SkippedLessons, Does.Contain(lesson.Id));

            var reloaded = new Progression(family.ToSaveData());
            Assert.That(reloaded.Tips, Is.False, "the switch is saved");
            Assert.That(reloaded.SkippedLessons, Does.Contain(lesson.Id));

            family.Tips = true;
            Assert.That(family.HasLearned(lesson), Is.False, "with the tips on again it waits for its moment");
            family.MarkLearned(lesson);
            Assert.That(family.HasLearned(lesson), Is.True);
            Assert.That(family.SkippedLessons, Does.Not.Contain(lesson.Id));

            family.Tips = false;
            family.StartOver(new SeededRandom(1));
            Assert.That(family.Tips, Is.False, "a reset keeps the switch");
            Assert.That(family.SkippedLessons, Is.Empty, "and forgets what was passed by");
        }

        [Test]
        public void An_older_save_reads_as_tips_on_and_the_halls_own_music()
        {
            var data = Progression.NewGame(new SeededRandom(2)).ToSaveData();
            data.settings.tipsOff = false;
            data.settings.hallMusic = null;
            data.settings.skippedLessons = null;
            var family = new Progression(data);
            Assert.That(family.Tips, Is.True);
            Assert.That(family.HallMusic, Is.Empty);
            Assert.That(family.SkippedLessons, Is.Empty);
        }
    }
}
