using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The builder's fixed order: mode, flat HP, modifiers, Training Yard, heirlooms, den curses.</summary>
    public sealed class HeroProfileBuilderTests
    {
        private static Manor ManorWith(BuildingId id, int levels)
        {
            var manor = new Manor();
            for (int i = 0; i < levels; i++) manor.Build(id);
            return manor;
        }

        private static Manor FullManor()
        {
            var manor = new Manor();
            foreach (var building in ManorCatalog.All)
            {
                if (building.Id == BuildingId.Barracks) continue;
                for (int i = 0; i < building.MaxLevel; i++) manor.Build(building.Id);
            }

            return manor;
        }

        private static HeroProfileBuilder Loaded(HeroClassId heroClass) =>
            new HeroProfileBuilder()
                .WithClass(heroClass)
                .WithGenes(GeneId.EagleEye, GeneId.Giant)
                .WithManor(FullManor())
                .WithHeirlooms(HeirloomId.Gatekey, HeirloomId.ColossusMarrow, HeirloomId.ShadeCloak)
                .WithCurses(CurseId.IronHides);

        [Test]
        public void A_bare_knight_is_the_class_row()
        {
            var profile = new HeroProfileBuilder().Build();
            Assert.That(profile.Class, Is.EqualTo(HeroClassId.Knight));
            Assert.That(profile.MaxHp, Is.EqualTo(100));
            Assert.That(profile.StartingHealthPotions, Is.EqualTo(Balance.StartingHealthPotions));
            Assert.That(profile.Ability, Is.EqualTo(AbilityId.Bulwark));
            Assert.That(profile.Timing.GoodScale, Is.EqualTo(1.25));
            Assert.That(profile.Timing.DodgeScale, Is.EqualTo(1.25));
            Assert.That(profile.Timing.PerfectScale, Is.EqualTo(1));
            Assert.That(profile.RunGoldScale, Is.EqualTo(1));
            Assert.That(profile.StartingFocus, Is.Zero);
        }

        [Test]
        public void Classic_is_a_knight_with_the_manor_and_heirlooms_but_no_ability_genes_or_curses()
        {
            var profile = Loaded(HeroClassId.Brute).ForMode(GameModeId.Classic).Build();
            Assert.That(profile.Class, Is.EqualTo(HeroClassId.Knight));
            Assert.That(profile.Ability, Is.EqualTo(AbilityId.None));
            Assert.That(profile.Genes, Is.Empty);
            Assert.That(profile.Curses, Is.Empty);
            Assert.That(profile.EnemyHpScale, Is.EqualTo(1));
            Assert.That(profile.MaxHp, Is.EqualTo(100 + 120 + HeirloomCatalog.ColossusMarrowHp), "Infirmary 8");
            Assert.That(profile.AttackBonus, Is.EqualTo(24), "Forge 8");
            Assert.That(profile.HasGatekey && profile.HasShadeCloak, Is.True);
        }

        [Test]
        public void The_Daily_Den_drops_the_manor_heirlooms_and_curses_but_keeps_class_and_genes()
        {
            var profile = Loaded(HeroClassId.Brute).ForMode(GameModeId.DailyDen).Build();
            Assert.That(profile.Class, Is.EqualTo(HeroClassId.Brute));
            Assert.That(profile.Genes, Is.EqualTo(new[] { GeneId.EagleEye, GeneId.Giant }));
            Assert.That(profile.MaxHp, Is.EqualTo(144), "125 x Giant 1.15 = 143.75");
            Assert.That(profile.AttackBonus, Is.Zero);
            Assert.That(profile.StartingHealthPotions, Is.EqualTo(Balance.StartingHealthPotions));
            Assert.That(profile.HasGatekey || profile.HasShadeCloak, Is.False);
            Assert.That(profile.EnemyHpScale, Is.EqualTo(1));
            Assert.That(profile.Timing.PerfectScale, Is.EqualTo(0.8 * 1.4).Within(1e-9));
        }

        [Test]
        public void Windows_are_class_times_genes_times_the_Training_Yard()
        {
            var profile = new HeroProfileBuilder()
                .WithClass(HeroClassId.Knight)
                .WithGenes(GeneId.EagleEye, GeneId.Giant)
                .WithManor(ManorWith(BuildingId.TrainingYard, 3))
                .Build();
            Assert.That(profile.Timing.PerfectScale, Is.EqualTo(1.4 * 1.18).Within(1e-9));
            Assert.That(profile.Timing.GoodScale, Is.EqualTo(1.25 * 0.8 * 1.18).Within(1e-9));
            Assert.That(profile.Timing.DodgeScale, Is.EqualTo(1.25 * 0.8 * 1.18).Within(1e-9));
        }

        [Test]
        public void Max_hp_is_flat_hp_times_every_scale_rounded_half_away()
        {
            var brute = new HeroProfileBuilder()
                .WithClass(HeroClassId.Brute)
                .WithManor(ManorWith(BuildingId.Infirmary, 2))
                .WithHeirlooms(HeirloomId.ColossusMarrow)
                .WithGenes(GeneId.Giant)
                .Build();
            Assert.That(brute.MaxHp, Is.EqualTo(192), "(125 + 30 + 12) x 1.15 = 192.05");

            var glass = new HeroProfileBuilder().WithGenes(GeneId.Tiny, GeneId.GlassCannon).Build();
            Assert.That(glass.MaxHp, Is.EqualTo(72), "100 x 0.85 x 0.85 = 72.25");
        }

        [Test]
        public void Never_fading_rings_win_over_Fog_and_Night_Blind()
        {
            var fog = new HeroProfileBuilder().WithCurses(CurseId.Fog).Build();
            Assert.That(fog.Timing.AlwaysFadeRings, Is.True);

            var nightBlind = new HeroProfileBuilder().WithGenes(GeneId.NightBlind).Build();
            Assert.That(nightBlind.Timing.AlwaysFadeRings, Is.True);

            var touched = new HeroProfileBuilder().WithGenes(GeneId.NightBlind, GeneId.GhostTouched).WithCurses(CurseId.Fog).Build();
            Assert.That(touched.Timing.AlwaysFadeRings, Is.False);
            Assert.That(touched.Timing.NeverFadeRings, Is.True);
        }

        [Test]
        public void Hex_Thread_stacks_on_Bookworm()
        {
            var profile = new HeroProfileBuilder().WithGenes(GeneId.Bookworm).WithHeirlooms(HeirloomId.HexThread).Build();
            Assert.That(profile.Timing.ExtraTimeScale, Is.EqualTo(1.25 * 1.25).Within(1e-9));
            Assert.That(profile.Timing.FeintTell, Is.True);

            var plain = new HeroProfileBuilder().WithGenes(GeneId.Bookworm).Build();
            Assert.That(plain.Timing.FeintTell, Is.False);
        }

        [Test]
        public void The_Keepers_Lantern_fills_a_pip_and_adds_gold()
        {
            var knight = new HeroProfileBuilder().WithHeirlooms(HeirloomId.KeepersLantern).Build();
            Assert.That(knight.StartingFocus, Is.EqualTo(HeirloomCatalog.LanternStartingFocus));
            Assert.That(knight.RunGoldScale, Is.EqualTo(1.1).Within(1e-9));

            var bard = new HeroProfileBuilder().WithClass(HeroClassId.Bard).WithHeirlooms(HeirloomId.KeepersLantern).Build();
            Assert.That(bard.RunGoldScale, Is.EqualTo(1.3).Within(1e-9));

            var daily = new HeroProfileBuilder().WithHeirlooms(HeirloomId.KeepersLantern).ForMode(GameModeId.DailyDen).Build();
            Assert.That(daily.StartingFocus, Is.Zero);
        }

        [Test]
        public void Curse_tempo_multiplies_the_genes_tempo_but_minigames_keep_the_genes_only()
        {
            var profile = new HeroProfileBuilder().WithGenes(GeneId.Restless).WithCurses(CurseId.SwiftFoes).Build();
            Assert.That(profile.PatternSpeedScale, Is.EqualTo(1.05 * 1.15).Within(1e-9));
            Assert.That(profile.MinigameSpeedScale, Is.EqualTo(1.05).Within(1e-9));
            Assert.That(profile.RunGoldScale, Is.EqualTo(2.0).Within(1e-9), "Restless 80% + Swift Foes 20%");
        }

        [Test]
        public void Den_curses_stack_and_the_latest_boss_phase_wins()
        {
            var profile = new HeroProfileBuilder()
                .WithCurses(CurseId.IronHides, CurseId.HeavyHands, CurseId.NoRest, CurseId.RestlessDead, CurseId.IronHides)
                .Build();
            Assert.That(profile.Curses, Is.EqualTo(new[] { CurseId.IronHides, CurseId.HeavyHands, CurseId.NoRest, CurseId.RestlessDead }));
            Assert.That(profile.EnemyHpScale, Is.EqualTo(1.25));
            Assert.That(profile.EnemyDamageScale, Is.EqualTo(1.25));
            Assert.That(profile.NoEvents, Is.True);
            Assert.That(profile.BossStartPhase, Is.EqualTo(2));
        }

        [Test]
        public void Gatekey_and_Shade_Cloak_set_their_flags()
        {
            var none = new HeroProfileBuilder().Build();
            Assert.That(none.HasGatekey || none.HasShadeCloak, Is.False);

            var both = new HeroProfileBuilder().WithHeirlooms(HeirloomId.Gatekey, HeirloomId.ShadeCloak).Build();
            Assert.That(both.HasGatekey && both.HasShadeCloak, Is.True);
        }

        [Test]
        public void Run_gold_never_goes_below_nothing_and_focus_never_below_one_pip()
        {
            var sleepy = new HeroProfileBuilder().WithGenes(GeneId.Sleepy).Build();
            Assert.That(sleepy.RunGoldScale, Is.EqualTo(0.85).Within(1e-9));

            foreach (var info in HeroClassCatalog.All)
            {
                foreach (var gene in GeneCatalog.All)
                {
                    var profile = new HeroProfileBuilder().WithClass(info.Id).WithGenes(gene.Id).Build();
                    Assert.That(profile.FocusNeeded, Is.GreaterThanOrEqualTo(1), info.Name + " " + gene.Name);
                    Assert.That(profile.RunGoldScale, Is.GreaterThanOrEqualTo(0), info.Name + " " + gene.Name);
                    Assert.That(profile.MaxHp, Is.GreaterThanOrEqualTo(1), info.Name + " " + gene.Name);
                }
            }
        }

        [Test]
        public void A_heirs_profile_carries_its_name_look_and_genes()
        {
            var heir = LineageTestKit.Parent(GeneId.Haunted, GeneId.GhostTouched);
            var profile = HeroProfileBuilder.For(heir, "Bora").Build();
            Assert.That(profile.Name, Is.EqualTo("Kaan"));
            Assert.That(profile.Class, Is.EqualTo(HeroClassId.Duelist));
            Assert.That(profile.Look, Is.EqualTo(LineageTestKit.ParentLook));
            Assert.That(profile.Combos, Is.EqualTo(new[] { GeneComboId.Medium }));
            Assert.That(profile.GhostName, Is.EqualTo("Bora"));
            Assert.That(profile.HauntStrikes, Is.EqualTo(2));
        }
    }
}
