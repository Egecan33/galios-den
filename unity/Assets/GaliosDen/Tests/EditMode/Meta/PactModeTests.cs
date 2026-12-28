using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The pact against its table in unity/DESIGN.md: every sworn point acts in the mode it is paid in, and every chapter that should be open is.</summary>
    public sealed class PactModeTests
    {
        private static HeroProfile Knight(Pact pact, GameModeId mode, params HeirloomId[] heirlooms) =>
            new HeroProfileBuilder().WithClass(HeroClassId.Knight).WithHeirlooms(heirlooms).WithPact(pact).ForMode(mode).Build();

        private static Pact Whole() => PactCatalog.All.Aggregate(new Pact(), (pact, condition) => pact.With(condition.Id, condition.MaxRank));

        /// <summary>Conditions that cannot act in a mode: no gate to pay, no elites' slot, no bosses, or nothing but bosses.</summary>
        [TestCase(GameModeId.Bloodline)]
        [TestCase(GameModeId.BossRush, PactConditionId.GateToll, PactConditionId.SealedGate, PactConditionId.GildedHost, PactConditionId.BloodFury)]
        [TestCase(GameModeId.Gauntlet, PactConditionId.GateToll, PactConditionId.SealedGate, PactConditionId.GildedHost, PactConditionId.WardensWrath)]
        public void A_condition_that_does_nothing_in_a_mode_is_worth_nothing_in_it(GameModeId mode, params PactConditionId[] idle)
        {
            var profile = Knight(Whole(), mode);
            foreach (var condition in PactCatalog.All)
            {
                Assert.That(profile.Pact.IsSworn(condition.Id), Is.EqualTo(!idle.Contains(condition.Id)), condition.Name + " in " + mode);
            }

            Assert.That(profile.Blight, Is.EqualTo(PactCatalog.MaxBlight - idle.Sum(id => PactCatalog.Get(id).MaxPoints)));

            var free = idle.Aggregate(new Pact(), (pact, id) => pact.With(id, 9));
            var plain = Knight(new Pact(), mode);
            var sworn = Knight(free, mode);
            Assert.That(sworn.RunGoldScale, Is.EqualTo(plain.RunGoldScale), "no gold for a condition that never bites");
            Assert.That(PactRules.ScoreMultiplier(sworn.Blight), Is.EqualTo(1), "nor score");
        }

        [Test]
        public void A_family_that_bargained_past_the_Gatekeeper_can_still_swear_his_chapter()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 10 };
            report.Stats.BossesDefeated.Add(BossId.Hexmother);
            report.Stats.BossesDefeated.Add(PactRules.OpeningBoss);
            Assert.That(family.Record(report).PactOpened, Is.True);
            foreach (var condition in PactCatalog.UnlockedBy(BossId.Galio)) Assert.That(family.IsPactUnlocked(condition.Id), Is.True, condition.Name);
            Assert.That(family.IsPactUnlocked(PactConditionId.EndlessLitany), Is.False, "later chapters wait for their boss");
            Assert.That(family.SetPactRank(PactConditionId.WhettedFangs, 1), Is.True);
        }

        [Test]
        public void The_Shade_Cloak_holds_for_an_heir_already_at_one_health()
        {
            var hero = new Hero(Knight(new Pact(), GameModeId.Bloodline, HeirloomId.ShadeCloak));
            hero.TakeDamage(hero.Hp - 1);
            Assert.That(hero.ShadeCloakUsed, Is.False);
            hero.TakeDamage(500);
            Assert.That(hero.Hp, Is.EqualTo(1), "once per run, a lethal hit leaves you at 1 HP");
            Assert.That(hero.ShadeCloakUsed, Is.True);
            hero.TakeDamage(1);
            Assert.That(hero.IsDead, Is.True, "only once");
        }

        [Test]
        public void Curses_and_heirlooms_do_what_their_lines_say()
        {
            var plain = new HeroProfileBuilder().Build();
            HeroProfile Under(CurseId id) => new HeroProfileBuilder().WithCurses(id).Build();
            foreach (var curse in CurseCatalog.All)
            {
                Assert.That(Under(curse.Id).RunGoldScale, Is.EqualTo(plain.RunGoldScale + curse.GoldBonusPercent / 100.0).Within(1e-9), curse.Name);
            }

            Assert.That(CurseCatalog.All.Select(c => c.GoldBonusPercent), Is.EqualTo(new[] { 20, 20, 20, 15, 25, 15, 10, 30 }));
            Assert.That(Under(CurseId.SwiftFoes).PatternSpeedScale, Is.EqualTo(plain.PatternSpeedScale * 1.15).Within(1e-9));
            Assert.That(Under(CurseId.IronHides).EnemyHpScale, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(Under(CurseId.HeavyHands).EnemyDamageScale, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(Under(CurseId.DryFlasks).PotionHealScale, Is.EqualTo(plain.PotionHealScale * 0.7).Within(1e-9));
            Assert.That(Under(CurseId.Fog).Timing.AlwaysFadeRings, Is.True);
            Assert.That(Under(CurseId.LeanTimes).PotionDropScale, Is.EqualTo(plain.PotionDropScale * 0.5).Within(1e-9));
            Assert.That(Under(CurseId.NoRest).NoEvents, Is.True);
            Assert.That(Under(CurseId.RestlessDead).BossStartPhase, Is.EqualTo(2));

            HeroProfile With(HeirloomId id) => new HeroProfileBuilder().WithHeirlooms(id).Build();
            Assert.That(With(HeirloomId.Gatekey).HasGatekey, Is.True);
            Assert.That(With(HeirloomId.HexThread).Timing.FeintTell, Is.True);
            Assert.That(With(HeirloomId.HexThread).Timing.ExtraTimeScale, Is.EqualTo(plain.Timing.ExtraTimeScale * 1.25).Within(1e-9));
            Assert.That(With(HeirloomId.ColossusMarrow).MaxHp, Is.EqualTo(plain.MaxHp + 12));
            Assert.That(With(HeirloomId.ShadeCloak).HasShadeCloak, Is.True);
            Assert.That(With(HeirloomId.KeepersLantern).StartingFocus, Is.EqualTo(plain.StartingFocus + 1));
            Assert.That(With(HeirloomId.KeepersLantern).RunGoldScale, Is.EqualTo(plain.RunGoldScale + 0.1).Within(1e-9));
        }
    }
}
