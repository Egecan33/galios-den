using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The family's legacy (unity/DESIGN.md, "The family's legacy"): points from deeds, boons in steps, saved by name.</summary>
    public sealed class LegacyTests
    {
        private static Progression FamilyWithDeeds()
        {
            var family = Progression.NewGame(new SeededRandom(5));
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 7, GoldCarried = 100 };
            report.Stats.BossesDefeated.AddRange(new[] { BossId.Galio, BossId.Hexmother });
            family.Record(report);
            return family;
        }

        [Test]
        public void Deeds_earn_points_from_the_lifetime_record()
        {
            Assert.That(LegacyCatalog.Earned(0, 0, 0, 0), Is.Zero);
            Assert.That(LegacyCatalog.Earned(10, 2, 3, 4), Is.EqualTo(2 * 10 + 8 * 2 + 2 * 3 + 4));
            Assert.That(LegacyCatalog.Earned(99, 0, 0, 0), Is.EqualTo(LegacyCatalog.PointsPerDeepestFloor * LegacyCatalog.DeepestFloorCounted), "the deepest floor counts up to a cap");

            var family = FamilyWithDeeds();
            Assert.That(family.LegacyEarned, Is.EqualTo(LegacyCatalog.Earned(family.Stats, family.Feats)));
            Assert.That(family.LegacyEarned, Is.GreaterThanOrEqualTo(2 * 7 + 8 * 2), "floor 7 and two bosses");
            Assert.That(family.LegacyPoints, Is.EqualTo(family.LegacyEarned));
        }

        [Test]
        public void Boons_are_bought_in_steps_until_maxed()
        {
            var family = FamilyWithDeeds();
            int before = family.LegacyPoints;
            Assert.That(family.TryLegacy(LegacyBoonId.Vigor), Is.True);
            Assert.That(family.Legacy.Steps(LegacyBoonId.Vigor), Is.EqualTo(1));
            Assert.That(family.LegacyPoints, Is.EqualTo(before - LegacyCatalog.Get(LegacyBoonId.Vigor).Costs[0]));

            var book = new LegacyBook();
            Assert.That(book.Check(LegacyBoonId.SecondWind, 0), Is.EqualTo(LegacyCheck.NeedsPoints));
            book.Restore(LegacyBoonId.SecondWind, 9);
            Assert.That(book.Steps(LegacyBoonId.SecondWind), Is.EqualTo(1), "steps are clamped to the boon's last");
            Assert.That(book.Check(LegacyBoonId.SecondWind, 999), Is.EqualTo(LegacyCheck.Maxed));
            Assert.That(LegacyCatalog.TotalCost(), Is.EqualTo(LegacyCatalog.All.Sum(b => b.Costs.Sum())));
        }

        [Test]
        public void The_legacy_survives_a_save_and_an_older_save_has_none()
        {
            var family = FamilyWithDeeds();
            family.TryLegacy(LegacyBoonId.Vigor);
            family.TryLegacy(LegacyBoonId.Edge);
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Legacy.Steps(LegacyBoonId.Vigor), Is.EqualTo(1));
            Assert.That(loaded.Legacy.Steps(LegacyBoonId.Edge), Is.EqualTo(1));

            var old = family.ToSaveData();
            old.legacy = null;
            var fromOld = new Progression(old);
            Assert.That(fromOld.Legacy.TotalSteps, Is.Zero);
            Assert.That(fromOld.LegacyPoints, Is.EqualTo(family.LegacyEarned), "an older save gets the points its deeds already earned");

            var junk = family.ToSaveData();
            junk.legacy.steps.Add("NoSuchBoon:3");
            junk.legacy.steps.Add("Vigor");
            Assert.That(new Progression(junk).Legacy.Steps(LegacyBoonId.Vigor), Is.EqualTo(1), "unknown entries are skipped");
        }

        [Test]
        public void Boons_shape_every_heir_in_the_modes_the_manor_counts()
        {
            var family = FamilyWithDeeds();
            var plain = family.BuildProfile(GameModeId.Bloodline);
            family.Legacy.Restore(LegacyBoonId.Vigor, 2);
            family.Legacy.Restore(LegacyBoonId.Edge, 1);
            family.Legacy.Restore(LegacyBoonId.Brew, 1);
            family.Legacy.Restore(LegacyBoonId.ClearMind, 1);
            family.Legacy.Restore(LegacyBoonId.SecondWind, 1);
            var boosted = family.BuildProfile(GameModeId.Bloodline);
            Assert.That(boosted.MaxHp, Is.EqualTo(plain.MaxHp + 2 * LegacyCatalog.VigorHpPerStep));
            Assert.That(boosted.AttackBonus, Is.EqualTo(plain.AttackBonus + LegacyCatalog.EdgeAttackPerStep));
            Assert.That(boosted.PotionHealScale, Is.EqualTo(plain.PotionHealScale * 1.1).Within(1e-9));
            Assert.That(boosted.PerfectFocusScale, Is.EqualTo(plain.PerfectFocusScale * 1.5).Within(1e-9));
            Assert.That(boosted.SecondWindShare, Is.EqualTo(LegacyCatalog.SecondWindHpShare));

            var daily = family.BuildProfile(family.Bloodline.Current, GameModeId.DailyDen);
            Assert.That(daily.SecondWindShare, Is.Zero, "the Daily Den ignores the Manor, and the legacy with it");
        }

        [Test]
        public void Second_wind_turns_one_killing_blow_aside_per_descent()
        {
            var profile = HeroProfile.Basic(100, 0, 0);
            profile.SecondWindShare = 0.5;
            var hero = new Hero(profile);
            hero.TakeDamage(80);
            Assert.That(hero.Hp, Is.EqualTo(20));
            hero.TakeDamage(500);
            Assert.That(hero.Hp, Is.EqualTo(50), "the first killing blow leaves half");
            Assert.That(hero.SecondWindUsed, Is.True);
            hero.TakeDamage(500);
            Assert.That(hero.IsDead, Is.True, "only once");
        }

        [Test]
        public void The_developer_house_maxes_the_legacy_and_the_raised_caps()
        {
            var dev = DevHouse.Build();
            Assert.That(dev.Legacy.IsComplete, Is.True);
            Assert.That(dev.Manor.Level(BuildingId.Forge), Is.EqualTo(8));
            Assert.That(dev.Manor.Level(BuildingId.Apothecary), Is.EqualTo(4));
            Assert.That(dev.Gear.Loadout.All(item => item.Level == Gear.GearTuning.MaxLevel), Is.True);
            Assert.That(Gear.GearTuning.MaxLevel, Is.EqualTo(8));
        }
    }
}
