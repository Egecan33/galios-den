using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class ManorAndCurseTests
    {
        private static Manor Built(BuildingId id, int levels)
        {
            var manor = new Manor();
            for (int i = 0; i < levels; i++) manor.Build(id);
            return manor;
        }

        [Test]
        public void A_new_manor_is_empty_and_houses_only_the_knight()
        {
            var manor = new Manor();
            foreach (BuildingId id in Enum.GetValues(typeof(BuildingId))) Assert.That(manor.Level(id), Is.Zero, id.ToString());
            Assert.That(manor.UnlockedClasses, Is.EqualTo(new[] { HeroClassId.Knight }));
            Assert.That(manor.ChildrenPerGeneration, Is.EqualTo(3));
            Assert.That(manor.RerollsPerGeneration, Is.Zero);
            Assert.That(manor.VaultShare(1000), Is.EqualTo(200), "a fall sends a fifth home with no Vault");
            Assert.That(manor.StartFloors, Is.EqualTo(new[] { 1 }));
            Assert.That(manor.WindowScale, Is.EqualTo(1));
        }

        [TestCase(BuildingId.Barracks, new[] { 300, 500, 700, 1000 })]
        [TestCase(BuildingId.Forge, new[] { 50, 200, 400, 800, 1600, 1800, 2200, 2600 })]
        [TestCase(BuildingId.Infirmary, new[] { 50, 200, 400, 800, 1600, 1800, 2200, 2600 })]
        [TestCase(BuildingId.Apothecary, new[] { 100, 450, 1000, 2200 })]
        [TestCase(BuildingId.TrainingYard, new[] { 150, 700, 2000 })]
        [TestCase(BuildingId.Nursery, new[] { 400, 900, 2600 })]
        [TestCase(BuildingId.FamilyVault, new[] { 150, 800, 2400 })]
        [TestCase(BuildingId.MapRoom, new[] { 500, 1600, 3000 })]
        public void Building_costs_match_the_design_table(BuildingId id, int[] costs)
        {
            Assert.That(ManorCatalog.Get(id).Costs, Is.EqualTo(costs));
            Assert.That(ManorCatalog.Get(id).MaxLevel, Is.EqualTo(costs.Length));
        }

        [Test]
        public void The_whole_manor_costs_what_its_table_adds_up_to()
        {
            Assert.That(ManorCatalog.TotalCost(), Is.EqualTo(40750));
        }

        [Test]
        public void Levels_do_what_the_table_says()
        {
            Assert.That(Built(BuildingId.Forge, 5).AttackBonus, Is.EqualTo(15));
            Assert.That(Built(BuildingId.Infirmary, 2).BonusMaxHp, Is.EqualTo(30));
            Assert.That(Built(BuildingId.Apothecary, 3).BonusHealthPotions, Is.EqualTo(3));
            Assert.That(Built(BuildingId.TrainingYard, 3).WindowScale, Is.EqualTo(1.18).Within(1e-9));
            Assert.That(Enumerable.Range(0, 4).Select(l => Built(BuildingId.Nursery, l).ChildrenPerGeneration), Is.EqualTo(new[] { 3, 4, 4, 5 }));
            Assert.That(Enumerable.Range(0, 4).Select(l => Built(BuildingId.Nursery, l).RerollsPerGeneration), Is.EqualTo(new[] { 0, 0, 1, 1 }));
            Assert.That(Enumerable.Range(0, 4).Select(l => Built(BuildingId.FamilyVault, l).VaultShare(1000)), Is.EqualTo(new[] { 200, 300, 400, 500 }));
            Assert.That(Built(BuildingId.MapRoom, 3).StartFloors, Is.EqualTo(new[] { 1, 4, 7, 10 }));
        }

        [Test]
        public void Building_checks_gold_levels_and_bosses()
        {
            var manor = new Manor();
            Assert.That(manor.Check(BuildingId.Forge, 49, null), Is.EqualTo(BuildCheck.NeedsGold));
            Assert.That(manor.Check(BuildingId.Forge, 50, null), Is.EqualTo(BuildCheck.Ok));
            Assert.That(manor.Check(BuildingId.MapRoom, 10000, null), Is.EqualTo(BuildCheck.NeedsBoss));
            Assert.That(manor.RequiredBoss(BuildingId.MapRoom), Is.EqualTo(BossId.Galio));
            Assert.That(manor.Check(BuildingId.MapRoom, 10000, new[] { BossId.Galio }), Is.EqualTo(BuildCheck.Ok));
            Assert.That(manor.Check(BuildingId.Barracks, 10000, null), Is.EqualTo(BuildCheck.ChooseClass));

            var maxed = Built(BuildingId.Apothecary, 4);
            Assert.That(maxed.Check(BuildingId.Apothecary, 10000, null), Is.EqualTo(BuildCheck.Maxed));
            Assert.That(maxed.NextCost(BuildingId.Apothecary), Is.Null);
            Assert.Throws<InvalidOperationException>(() => maxed.Build(BuildingId.Apothecary));
            Assert.Throws<ArgumentException>(() => manor.Build(BuildingId.Barracks));
        }

        [Test]
        public void The_barracks_unlock_classes_in_any_order()
        {
            var manor = new Manor();
            Assert.That(manor.Check(HeroClassId.Knight, 0), Is.EqualTo(BuildCheck.AlreadyUnlocked));
            Assert.That(manor.Check(HeroClassId.Bard, 999), Is.EqualTo(BuildCheck.NeedsGold));
            Assert.That(manor.Check(HeroClassId.Bard, 1000), Is.EqualTo(BuildCheck.Ok));
            manor.Unlock(HeroClassId.Bard);
            Assert.That(manor.Level(BuildingId.Barracks), Is.EqualTo(1));
            Assert.That(manor.UnlockedClasses, Is.EqualTo(new[] { HeroClassId.Knight, HeroClassId.Bard }));
            Assert.That(manor.NextCost(HeroClassId.Bard), Is.Null);
            Assert.Throws<InvalidOperationException>(() => manor.Unlock(HeroClassId.Bard));
        }

        [TestCase(CurseId.SwiftFoes, 20)]
        [TestCase(CurseId.IronHides, 20)]
        [TestCase(CurseId.HeavyHands, 20)]
        [TestCase(CurseId.DryFlasks, 15)]
        [TestCase(CurseId.Fog, 25)]
        [TestCase(CurseId.LeanTimes, 15)]
        [TestCase(CurseId.NoRest, 10)]
        [TestCase(CurseId.RestlessDead, 30)]
        public void Each_curse_pays_its_gold(CurseId curse, int gold)
        {
            Assert.That(CurseCatalog.Get(curse).GoldBonusPercent, Is.EqualTo(gold));
            Assert.That(CurseCatalog.Get(curse).HeroEffects.RunGoldPercent, Is.EqualTo(gold));
            var profile = new HeroProfileBuilder().WithCurses(curse).Build();
            Assert.That(profile.RunGoldScale, Is.EqualTo(1 + gold / 100.0).Within(1e-9));
        }

        [Test]
        public void Curses_do_what_they_say()
        {
            HeroProfile_With(CurseId.SwiftFoes, p => Assert.That(p.PatternSpeedScale, Is.EqualTo(1.15)));
            HeroProfile_With(CurseId.IronHides, p => Assert.That(p.EnemyHpScale, Is.EqualTo(1.25)));
            HeroProfile_With(CurseId.HeavyHands, p => Assert.That(p.EnemyDamageScale, Is.EqualTo(1.25)));
            HeroProfile_With(CurseId.DryFlasks, p => Assert.That(p.PotionHealScale, Is.EqualTo(0.7)));
            HeroProfile_With(CurseId.Fog, p => Assert.That(p.Timing.AlwaysFadeRings, Is.True));
            HeroProfile_With(CurseId.LeanTimes, p => Assert.That(p.PotionDropScale, Is.EqualTo(0.5)));
            HeroProfile_With(CurseId.NoRest, p => Assert.That(p.NoEvents, Is.True));
            HeroProfile_With(CurseId.RestlessDead, p => Assert.That(p.BossStartPhase, Is.EqualTo(2)));
        }

        private static void HeroProfile_With(CurseId curse, Action<HeroProfile> check)
        {
            var profile = new HeroProfileBuilder().WithCurses(curse).Build();
            Assert.That(profile.Curses, Is.EqualTo(new[] { curse }));
            check(profile);
        }

        [Test]
        public void Curses_stay_off_until_unlocked_and_add_up()
        {
            var curses = new Curses();
            Assert.That(curses.SetActive(CurseId.Fog, true), Is.False);
            Assert.That(curses.Active, Is.Empty);

            Assert.That(curses.Unlock(), Is.True);
            Assert.That(curses.Unlock(), Is.False);
            curses.SetActive(CurseId.RestlessDead, true);
            curses.SetActive(CurseId.Fog, true);
            curses.SetActive(CurseId.SwiftFoes, true);
            Assert.That(curses.Active, Is.EqualTo(new[] { CurseId.SwiftFoes, CurseId.Fog, CurseId.RestlessDead }));
            Assert.That(curses.TotalGoldBonusPercent, Is.EqualTo(75));

            curses.SetActive(CurseId.Fog, false);
            Assert.That(curses.IsActive(CurseId.Fog), Is.False);
        }

        [Test]
        public void Curses_apply_in_Bloodline_only()
        {
            foreach (var mode in ModeCatalog.All)
            {
                var profile = new HeroProfileBuilder().WithCurses(CurseId.IronHides).ForMode(mode.Id).Build();
                Assert.That(profile.EnemyHpScale, Is.EqualTo(mode.Id == GameModeId.Bloodline ? 1.25 : 1), mode.Name);
            }
        }
    }
}
