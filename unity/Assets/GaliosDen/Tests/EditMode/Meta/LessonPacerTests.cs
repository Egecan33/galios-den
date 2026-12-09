using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Meta
{
    /// <summary>Pacing the lessons: needed now or good to know, the gap between cards, the Hall's one card, the tip queue, then the Codex.</summary>
    public sealed class LessonPacerTests
    {
        private static Lesson Basic(BasicLesson b) => LessonCatalog.For(b);

        [Test]
        public void Parry_dodge_rooms_the_slash_chain_the_finisher_the_gate_and_who_goes_down_are_needed_now()
        {
            Assert.That(LessonNeeds.Of(LessonCatalog.For(PatternId.Strike)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(MinigameId.Brew)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(Basic(BasicLesson.YourTurn)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(Basic(BasicLesson.Stagger)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(Basic(BasicLesson.FloorGate)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(FamilyLesson.WhoGoesDown)), Is.EqualTo(LessonNeed.Now));

            Assert.That(LessonNeeds.Of(LessonCatalog.For(PatternId.Heavy)), Is.EqualTo(LessonNeed.Now));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(PatternId.Twin)), Is.EqualTo(LessonNeed.GoodToKnow), "later attacks carry their own line over the enemy");
            Assert.That(LessonNeeds.Of(Basic(BasicLesson.Potions)), Is.EqualTo(LessonNeed.GoodToKnow));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(GearLesson.FirstDrop)), Is.EqualTo(LessonNeed.GoodToKnow));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(LiveLesson.Today)), Is.EqualTo(LessonNeed.GoodToKnow));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(DiscoveryLesson.Manor)), Is.EqualTo(LessonNeed.GoodToKnow));
            Assert.That(LessonNeeds.Of(DenLessons.Events), Is.EqualTo(LessonNeed.GoodToKnow));
            Assert.That(LessonNeeds.Of(LessonCatalog.For(PactLesson.Opened)), Is.EqualTo(LessonNeed.GoodToKnow));
        }

        [Test]
        public void Every_lesson_has_a_kind_and_most_are_good_to_know()
        {
            var all = LessonCatalog.All.Concat(LessonCatalog.Secrets).ToList();
            int now = all.Count(l => LessonNeeds.Of(l) == LessonNeed.Now);
            Assert.That(now, Is.GreaterThan(0));
            Assert.That(all.Count - now, Is.GreaterThan(now), "good-to-know lessons should outnumber the ones that interrupt");
        }

        [Test]
        public void A_needed_now_card_never_follows_another_back_to_back()
        {
            var pacer = new LessonPacer();
            var strike = LessonCatalog.For(PatternId.Strike);
            var turn = Basic(BasicLesson.YourTurn);
            Assert.That(pacer.Ask(strike, LessonMoment.Fight, 10, 0), Is.EqualTo(PaceVerdict.Card));
            pacer.CardShown(LessonMoment.Fight, 10);
            Assert.That(pacer.Ask(turn, LessonMoment.Fight, 10 + LessonPacer.BackToBack - 1, 0), Is.EqualTo(PaceVerdict.Later));
            Assert.That(pacer.Ask(turn, LessonMoment.Fight, 10 + LessonPacer.BackToBack, 0), Is.EqualTo(PaceVerdict.Card));
        }

        [Test]
        public void The_Hall_shows_one_card_a_visit()
        {
            var pacer = new LessonPacer();
            var gate = Basic(BasicLesson.FloorGate);
            var down = LessonCatalog.For(FamilyLesson.WhoGoesDown);
            pacer.EnterHall();
            Assert.That(pacer.Ask(gate, LessonMoment.Hall, 100, 0), Is.EqualTo(PaceVerdict.Card));
            pacer.CardShown(LessonMoment.Hall, 100);
            Assert.That(pacer.Ask(down, LessonMoment.Hall, 400, 0), Is.EqualTo(PaceVerdict.Later), "a second card waits for the next visit");
            pacer.EnterHall();
            Assert.That(pacer.Ask(down, LessonMoment.Hall, 500, 0), Is.EqualTo(PaceVerdict.Card));
        }

        [Test]
        public void A_good_to_know_lesson_is_a_tip_never_in_a_fight_and_queued_most_useful_first()
        {
            var pacer = new LessonPacer();
            var potions = Basic(BasicLesson.Potions);
            var drop = LessonCatalog.For(GearLesson.FirstDrop);
            var manor = LessonCatalog.For(DiscoveryLesson.Manor);
            Assert.That(pacer.Ask(manor, LessonMoment.Fight, 5, 0), Is.EqualTo(PaceVerdict.Later));
            Assert.That(pacer.Ask(drop, LessonMoment.Fight, 6, 0), Is.EqualTo(PaceVerdict.Later));
            Assert.That(pacer.Ask(potions, LessonMoment.Fight, 7, 0), Is.EqualTo(PaceVerdict.Later));
            Assert.That(pacer.Queued, Is.EqualTo(new[] { potions, drop, manor }), "the rules of play first, then gear, then the rest");
            Assert.That(pacer.NextTip(LessonMoment.Fight, 30), Is.Null, "no tip while a fight is on screen");

            var first = pacer.NextTip(LessonMoment.Calm, 30);
            Assert.That(first, Is.SameAs(potions));
            pacer.TipShown(first, 30);
            Assert.That(pacer.NextTip(LessonMoment.Calm, 30 + LessonPacer.TipGap - 1), Is.Null, "tips keep their own gap");
            Assert.That(pacer.NextTip(LessonMoment.Calm, 30 + LessonPacer.TipGap), Is.SameAs(drop));
            Assert.That(pacer.Ask(LessonCatalog.For(LiveLesson.Today), LessonMoment.Hall, 200, 0), Is.EqualTo(PaceVerdict.Tip));
            Assert.That(pacer.Cards, Is.Zero, "good-to-know lessons never cost a card");
        }

        [Test]
        public void A_tip_comes_back_once_then_the_lesson_lives_in_the_Codex_marked_new()
        {
            var family = Progression.NewGame(new SeededRandom(5), "en");
            var pacer = new LessonPacer();
            var today = LessonCatalog.For(LiveLesson.Today);
            family.Admit = lesson => pacer.Ask(lesson, LessonMoment.Hall, 0, family.TipsShown(lesson)) == PaceVerdict.Card;

            for (int moment = 0; moment < LessonPacer.TipShows; moment++)
            {
                Assert.That(family.HasLearned(today), Is.False);
                family.MarkLearned(today);
                Assert.That(family.HasLearned(today), Is.False, "a held card leaves the lesson unread");
                family.TipShown(today);
            }

            Assert.That(pacer.Ask(today, LessonMoment.Calm, 1000, family.TipsShown(today)), Is.EqualTo(PaceVerdict.Quiet));
            Assert.That(family.Codex.TipsShown(today.Id), Is.EqualTo(LessonPacer.TipShows));
            Assert.That(CodexKnowledge.ListedLessons(family.Codex), Has.Member(today));

            // The page read in the Codex reads the lesson; the save keeps the tips of the unread ones.
            var gate = Basic(BasicLesson.Potions);
            family.TipShown(gate);
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Codex.TipsShown(gate.Id), Is.EqualTo(1));
            loaded.Codex.Read("lesson:" + gate.Id);
            Assert.That(loaded.HasLearned(gate), Is.True);
            Assert.That(loaded.Codex.TipsShown(gate.Id), Is.Zero);
        }

        [Test]
        public void A_tip_comes_back_only_after_a_while_of_play()
        {
            var pacer = new LessonPacer();
            var potions = Basic(BasicLesson.Potions);
            Assert.That(pacer.Ask(potions, LessonMoment.Calm, 10, 0), Is.EqualTo(PaceVerdict.Tip));
            pacer.TipShown(potions, 10);
            Assert.That(pacer.Ask(potions, LessonMoment.Calm, 19, 1), Is.EqualTo(PaceVerdict.Quiet), "back nine seconds on");
            Assert.That(pacer.Queued, Has.No.Member(potions));
            Assert.That(pacer.Ask(potions, LessonMoment.Calm, 10 + LessonPacer.TipReturn, 1), Is.EqualTo(PaceVerdict.Tip));
        }

        [Test]
        public void Tips_off_shows_nothing_and_reset_tips_brings_the_tips_back()
        {
            var family = Progression.NewGame(new SeededRandom(6), "en");
            var today = LessonCatalog.For(LiveLesson.Today);
            family.TipShown(today);
            family.TipShown(today);
            family.Tips = false;
            Assert.That(family.HasLearned(today), Is.True, "with the tips off nothing asks to be shown");
            family.Tips = true;
            family.Codex.ShowAllAgain();
            Assert.That(family.TipsShown(today), Is.Zero, "Reset tips: every tip may show again");
        }
    }
}
