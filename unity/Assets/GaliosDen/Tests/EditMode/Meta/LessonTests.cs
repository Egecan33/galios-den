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
            Assert.That(DenLessons.Events.Kind, Is.EqualTo(LessonKind.Event));

            // The later genes (51 on) act by themselves in a fight and the senses change the whole picture, so each has a card;
            // the rest of the first fifty are read on the heir's card.
            var taught = ((GeneId[])Enum.GetValues(typeof(GeneId))).Where(g => DenLessons.For(g) != null).ToList();
            Assert.That(taught, Is.EqualTo(((GeneId[])Enum.GetValues(typeof(GeneId))).Where(g => g >= GeneId.ThickSkull || DenLessons.Senses.Contains(g)).ToList()));
            foreach (var sense in DenLessons.Senses) Assert.That(string.Join(" ", DenLessons.For(sense).Lines), Does.Contain("whole descent").Or.Contain("where you choose"), sense.ToString());
            foreach (var gene in taught) Assert.That(DenLessons.For(gene).Kind, Is.EqualTo(LessonKind.Gene), gene.ToString());

            int expected = Enum.GetValues(typeof(PatternId)).Length + Enum.GetValues(typeof(BasicLesson)).Length + Enum.GetValues(typeof(EliteTrait)).Length + Enum.GetValues(typeof(MinigameId)).Length
                + Enum.GetValues(typeof(GameModeId)).Length + 1 + taught.Count;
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
    }
}
