using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The Pact of Damnation's balance bands (unity/DESIGN.md, "Pact of
    /// Damnation"): the First Keeper gets steadily harder with Blight, a
    /// perfect player can still clear the whole pact, every condition costs
    /// something, and Blight pays a capped premium that turns into a loss
    /// past the player's skill. docs/BALANCE.md has the full tables.
    /// </summary>
    public sealed class PactBalanceTests
    {
        private const int Runs = 160;

        [Test]
        public void The_First_Keeper_gets_steadily_harder_with_Blight()
        {
            double at0 = PactReport.Late(0, PilotSkill.Human, Runs).Beats(BossId.FirstKeeper);
            double at4 = PactReport.Late(4, PilotSkill.Human, Runs).Beats(BossId.FirstKeeper);
            double at10 = PactReport.Late(10, PilotSkill.Human, Runs).Beats(BossId.FirstKeeper);
            double at20 = PactReport.Late(20, PilotSkill.Human, Runs).Beats(BossId.FirstKeeper);

            Assert.That(at0, Is.InRange(0.4, 0.7), "the late family's baseline");
            Assert.That(at4, Is.LessThanOrEqualTo(at0).And.GreaterThan(at0 * 0.7), "a little Blight is a nudge, not a wall");
            Assert.That(at10, Is.InRange(at0 * 0.2, at0 * 0.6), "roughly halved by Blight 10");
            Assert.That(at20, Is.LessThan(0.05), "near the floor by Blight 20");
        }

        [Test]
        public void A_perfect_player_can_clear_the_whole_pact()
        {
            Assert.That(PactReport.Late(40, PilotSkill.Perfect, 60).Beats(BossId.FirstKeeper), Is.GreaterThan(0.8));
            Assert.That(PactReport.Late(PactCatalog.MaxBlight, PilotSkill.Perfect, 60).Beats(BossId.FirstKeeper), Is.GreaterThan(0.1), "the summit is hard but open");
        }

        [Test]
        public void No_condition_is_free_points()
        {
            var none = PactReport.Late(new Pact(), PilotSkill.Human, 300);
            foreach (var condition in PactCatalog.All)
            {
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    var sworn = PactReport.Late(new Pact().With(condition.Id, rank), PilotSkill.Human, 300);
                    // A heir who cannot leave falls more often: escaping 3 points less is a cost too (the Sealed Gate's; it passed the
                    // win-rate check only by one run in 300 before the economy pass, at 59.0% against 59.3%).
                    bool harder = sworn.Beats(BossId.FirstKeeper) < none.Beats(BossId.FirstKeeper) || sworn.Beats(BossId.ShadeKnight) < none.Beats(BossId.ShadeKnight) || sworn.MeanDepth < none.MeanDepth - 0.05
                        || sworn.Rate(r => r.Escaped) < none.Rate(r => r.Escaped) - 0.03;
                    bool poorer = sworn.MeanGold < none.MeanGold * 0.97;
                    Assert.That(harder || poorer, Is.True, condition.Name + " " + rank + " costs nothing");
                }
            }
        }

        [Test]
        public void Blight_pays_a_capped_premium_that_turns_into_a_loss_past_skill()
        {
            double at0 = PactReport.Income(0, PilotSkill.Human, 6, 160, 60).Total;
            double at3 = PactReport.Income(3, PilotSkill.Human, 6, 160, 60).Total;
            double at12 = PactReport.Income(12, PilotSkill.Human, 6, 160, 60).Total;

            Assert.That(at3 / at0, Is.InRange(1.03, 1.35), "the sustainable Blight pays more, and at most about a third more");
            Assert.That(at12, Is.LessThan(at0), "pushing past one's skill loses income");
        }

        [Test]
        public void The_reward_dials_are_capped()
        {
            Assert.That(PactRules.GoldBonus(PactCatalog.MaxBlight), Is.EqualTo(PactTuning.GoldBonusCap));
            Assert.That(PactRules.LootShift(PactCatalog.MaxBlight), Is.EqualTo(PactTuning.LootShiftCap));
            Assert.That(PactRules.GoldBonus(0), Is.Zero);
            Assert.That(PactRules.LootShift(0), Is.Zero);
        }

        [Test, Explicit("Prints the pact tables; a minute or two.")]
        public void Print_the_pact_report()
        {
            TestContext.WriteLine(PactReport.Markdown(TestContext.Parameters.Get("runs", 300), TestContext.Parameters.Get("families", 8), 160, 60));
        }

        [Test, Explicit("Prints each condition's depth on the half manor.")]
        public void Print_each_depth()
        {
            TestContext.WriteLine(PactReport.Depths(TestContext.Parameters.Get("runs", 300)));
        }

        [Test, Explicit("Prints the perfect pilot at full Blight with one condition lifted.")]
        public void Print_perfect_without_each()
        {
            var full = PactRules.Standard(PactCatalog.MaxBlight);
            foreach (var condition in PactCatalog.All)
            {
                var batch = PactReport.Late(full.With(condition.Id, 0), PilotSkill.Perfect, 80);
                TestContext.WriteLine("| " + condition.Name + " | " + batch.Beats(BossId.FirstKeeper).ToString("P0") + " |");
            }
        }

        [Test, Explicit("Prints each condition alone on the late family.")]
        public void Print_each_condition()
        {
            TestContext.WriteLine(PactReport.Conditions(TestContext.Parameters.Get("runs", 300)));
        }
    }
}
