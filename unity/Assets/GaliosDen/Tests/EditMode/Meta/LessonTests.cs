using System;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Core.Modes;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Every mechanic has a first-meeting lesson the family reads once, and the save remembers it.</summary>
    public class LessonTests
    {
        [Test]
        public void Every_attack_rule_trait_room_and_mode_has_a_lesson()
        {
            foreach (PatternId pattern in Enum.GetValues(typeof(PatternId))) Assert.That(LessonCatalog.For(pattern).Kind, Is.EqualTo(LessonKind.Attack), pattern.ToString());
            foreach (BasicLesson basic in Enum.GetValues(typeof(BasicLesson))) Assert.That(LessonCatalog.For(basic).Kind, Is.EqualTo(LessonKind.Basics), basic.ToString());
            foreach (EliteTrait trait in Enum.GetValues(typeof(EliteTrait))) Assert.That(LessonCatalog.For(trait).Kind, Is.EqualTo(LessonKind.Trait), trait.ToString());
            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId))) Assert.That(LessonCatalog.For(room).Kind, Is.EqualTo(LessonKind.Room), room.ToString());
            foreach (GameModeId mode in Enum.GetValues(typeof(GameModeId))) Assert.That(LessonCatalog.For(mode).Kind, Is.EqualTo(LessonKind.Mode), mode.ToString());
            foreach (GearLesson gear in Enum.GetValues(typeof(GearLesson))) Assert.That(LessonCatalog.For(gear).Kind, Is.EqualTo(LessonKind.Gear), gear.ToString());
            foreach (LiveLesson live in Enum.GetValues(typeof(LiveLesson))) Assert.That(LessonCatalog.For(live).Kind, Is.EqualTo(LessonKind.Live), live.ToString());
            foreach (PactLesson pact in Enum.GetValues(typeof(PactLesson))) Assert.That(LessonCatalog.For(pact).Kind, Is.EqualTo(LessonKind.Pact), pact.ToString());
            foreach (FamilyLesson family in Enum.GetValues(typeof(FamilyLesson))) Assert.That(LessonCatalog.For(family).Kind, Is.EqualTo(LessonKind.Family), family.ToString());
            foreach (DiscoveryLesson discovery in Enum.GetValues(typeof(DiscoveryLesson))) Assert.That(LessonCatalog.For(discovery).Kind, Is.EqualTo(LessonKind.Discovery), discovery.ToString());
            Assert.That(DenLessons.Events.Kind, Is.EqualTo(LessonKind.Event));

            // The later genes (51 on) act by themselves in a fight and the senses change the whole picture, so each has a card;
            // the rest of the first fifty are read on the heir's card.
            var taught = ((GeneId[])Enum.GetValues(typeof(GeneId))).Where(g => DenLessons.For(g) != null).ToList();
            Assert.That(taught, Is.EqualTo(((GeneId[])Enum.GetValues(typeof(GeneId))).Where(g => g >= GeneId.ThickSkull || DenLessons.Senses.Contains(g)).ToList()));
            foreach (var sense in DenLessons.Senses) Assert.That(string.Join(" ", DenLessons.For(sense).Lines), Does.Contain("whole descent").Or.Contain("where you choose"), sense.ToString());
            foreach (var gene in taught) Assert.That(DenLessons.For(gene).Kind, Is.EqualTo(LessonKind.Gene), gene.ToString());

            int expected = Enum.GetValues(typeof(PatternId)).Length + Enum.GetValues(typeof(BasicLesson)).Length + Enum.GetValues(typeof(EliteTrait)).Length + Enum.GetValues(typeof(MinigameId)).Length + Enum.GetValues(typeof(GearLesson)).Length + Enum.GetValues(typeof(LiveLesson)).Length
                + Enum.GetValues(typeof(GameModeId)).Length + Enum.GetValues(typeof(PactLesson)).Length
                + Enum.GetValues(typeof(FamilyLesson)).Length + Enum.GetValues(typeof(DiscoveryLesson)).Length + 1 + taught.Count;
            Assert.That(LessonCatalog.All.Count, Is.EqualTo(expected));
            Assert.That(LessonCatalog.All.Select(l => l.Id).Distinct().Count(), Is.EqualTo(expected));
        }

        [Test]
        public void Each_lesson_is_short_enough_to_read_on_a_phone()
        {
            foreach (var lesson in LessonCatalog.All)
            {
                Assert.That(string.IsNullOrEmpty(lesson.Title) || string.IsNullOrEmpty(lesson.Verb), Is.False, lesson.Id);
                Assert.That(lesson.Lines.Count >= 2 && lesson.Lines.Count <= 3, Is.True, lesson.Id + " has " + lesson.Lines.Count + " lines");
                foreach (var line in lesson.Lines)
                {
                    Assert.That(string.IsNullOrEmpty(line), Is.False, lesson.Id);
                    Assert.That(line.Length, Is.LessThanOrEqualTo(120), lesson.Id + ": " + line);
                }
            }
        }

        [Test]
        public void An_armored_enemy_teaches_armor()
        {
            var mimic = DenRoster.NewEnemies.First(e => e.Id == "coffin-mimic");
            Assert.That(LessonCatalog.TraitsOf(mimic.Traits).Select(l => l.Id), Has.Member(LessonCatalog.TraitId(EliteTrait.Armor)));
        }

        [Test]
        public void A_lesson_is_read_once_and_the_save_remembers_it()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            var strike = LessonCatalog.For(PatternId.Strike);
            Assert.That(family.HasLearned(strike), Is.False);
            family.MarkLearned(strike);
            family.MarkLearned(strike);
            Assert.That(family.HasLearned(strike), Is.True);
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(1));

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.HasLearned(strike), Is.True);
            Assert.That(loaded.HasLearned(LessonCatalog.For(BasicLesson.Stagger)), Is.False);
        }

        [Test]
        public void Resetting_tips_shows_every_card_again_and_keeps_the_codex_record()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            var strike = LessonCatalog.For(PatternId.Strike);
            var unread = LessonCatalog.For(BasicLesson.Stagger);
            family.MarkLearned(strike);
            family.MarkTaught(PatternId.Strike);
            family.TutorialDone = true;
            int saves = 0;
            family.Changed += () => saves++;

            family.ShowTipsAgain();

            Assert.That(saves, Is.EqualTo(1), "the reset is saved");
            Assert.That(family.HasLearned(strike), Is.False, "the card shows again");
            Assert.That(family.IsTaught(PatternId.Strike), Is.False, "the first-sight card shows again");
            Assert.That(family.TutorialDone, Is.False, "the opening hints show again");
            Assert.That(family.HasLearned(unread), Is.False);
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(1), "the Codex keeps what it recorded");
            Assert.That(family.Codex.TaughtPatterns.Count, Is.EqualTo(1));

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.HasLearned(strike), Is.False, "the reset survives a save");
            Assert.That(loaded.IsTaught(PatternId.Strike), Is.False);

            loaded.MarkLearned(strike);
            loaded.MarkTaught(PatternId.Strike);
            Assert.That(loaded.HasLearned(strike), Is.True, "read once more, it stays read");
            Assert.That(loaded.IsTaught(PatternId.Strike), Is.True);
            Assert.That(loaded.Codex.LessonsToShowAgain.Count, Is.EqualTo(0));
            Assert.That(new Progression(loaded.ToSaveData()).HasLearned(strike), Is.True);
        }
    }
}
