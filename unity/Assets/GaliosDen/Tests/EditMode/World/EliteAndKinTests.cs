using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class EliteAndKinTests
    {
        private static EnemyTraits Plain => new EnemyTraits("PLAIN", "", "");

        /// <summary>Defne fell on floor 6 (369 gold lost); Ece the Bard leads now.</summary>
        private static Bloodline FamilyWithAShade()
        {
            var bloodline = LineageTestKit.FourGenerations();
            bloodline.EndRun(new HeirEnding(HeirFate.Fell, 6, "The Hexmother", 410, 41));
            bloodline.Offer(new SeededRandom(3));
            bloodline.Choose(0);
            return bloodline;
        }

        [Test]
        public void Elites_take_the_fourth_slot_from_floor_four()
        {
            Assert.That(EliteRules.CanAppear(3, 4), Is.False);
            Assert.That(EliteRules.CanAppear(4, 4), Is.True);
            Assert.That(EliteRules.CanAppear(4, 3), Is.False);
            Assert.That(EliteRules.Rolls(3, 4, TestRandom.AlwaysLow(percent: true)), Is.False);
            Assert.That(EliteRules.Rolls(4, 4, TestRandom.AlwaysLow(percent: true)), Is.True);
        }

        [Test]
        public void An_eligible_slot_is_elite_35_percent_of_the_time()
        {
            var random = new SeededRandom(11);
            int elites = Enumerable.Range(0, 20000).Count(_ => EliteRules.Rolls(5, EliteRules.Slot, random));
            Assert.That(elites / 20000.0, Is.EqualTo(0.35).Within(0.012));
        }

        [Test]
        public void An_elite_gets_a_trait_it_lacks_and_half_again_its_hp()
        {
            var armored = Plain.WithArmor(50).WithStats(1.2, 1.1);
            var random = new SeededRandom(2);
            var picks = Enumerable.Range(0, 2000).Select(_ => EliteRules.PickTrait(armored, random)).ToList();
            Assert.That(picks, Has.No.Member(EliteTrait.Armor));
            Assert.That(picks.Distinct().Count(), Is.EqualTo(EliteRules.AllTraits.Count - 1));

            var elite = EliteRules.Apply(armored, EliteTrait.LifeDrain);
            Assert.That(elite.Vampiric, Is.True);
            Assert.That(elite.GoodDamagePercent, Is.EqualTo(50));
            Assert.That(elite.HpScale, Is.EqualTo(1.2 * 1.6).Within(1e-9));
            Assert.That(elite.AttackScale, Is.EqualTo(1.1));
            Assert.That(armored.Vampiric, Is.False, "the base traits are not changed");
        }

        [TestCase(EliteTrait.Armor)]
        [TestCase(EliteTrait.Evasion)]
        [TestCase(EliteTrait.Thorns)]
        [TestCase(EliteTrait.Regeneration)]
        [TestCase(EliteTrait.LifeDrain)]
        [TestCase(EliteTrait.Warded)]
        [TestCase(EliteTrait.Frenzied)]
        [TestCase(EliteTrait.Thieving)]
        [TestCase(EliteTrait.Deathless)]
        public void Each_extra_trait_is_really_added(EliteTrait trait)
        {
            Assert.That(EliteRules.Has(Plain, trait), Is.False);
            Assert.That(EliteRules.Has(EliteRules.Apply(Plain, trait), trait), Is.True);
        }

        [Test]
        public void An_enemy_with_every_trait_still_gets_one()
        {
            var everything = Plain.WithArmor(50).WithDodge(25).WithThorns().WithRegen(5).WithVampirism()
                .WithWard().WithFrenzy(40).WithTheft(8).WithSecondLife(35);
            Assert.That(EliteRules.AllTraits.All(t => EliteRules.Has(everything, t)), Is.True);
            Assert.DoesNotThrow(() => EliteRules.PickTrait(everything, new SeededRandom(1)));
        }

        [Test]
        public void Elites_throw_longer_combos_and_the_gold_rat_never_turns()
        {
            var combo = EliteRules.Combo(BiomeCatalog.ComboRangeFor(4, false));
            Assert.That((combo.Min, combo.Max), Is.EqualTo((2, 2)));
            Assert.That(EliteRules.CanBeElite("gold-rat"), Is.False);
            Assert.That(EliteRules.CanBeElite("zombie"), Is.True);
            Assert.That(EliteRules.GoldScale, Is.EqualTo(3));
            Assert.That(EliteRules.AlwaysDropsPotion, Is.True);
        }

        [TestCase(HeroClassId.Knight, new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge })]
        [TestCase(HeroClassId.Duelist, new[] { PatternId.Twin, PatternId.Feint, PatternId.Sweep })]
        [TestCase(HeroClassId.Brute, new[] { PatternId.Heavy, PatternId.Charge, PatternId.Grapple })]
        [TestCase(HeroClassId.Alchemist, new[] { PatternId.Bomb, PatternId.Sigil, PatternId.Flurry })]
        [TestCase(HeroClassId.Bard, new[] { PatternId.Chant, PatternId.Shadow, PatternId.Twin })]
        public void A_shade_fights_with_its_class_moves(HeroClassId heroClass, PatternId[] moves)
        {
            Assert.That(FallenKinRules.MovesFor(heroClass), Is.EqualTo(moves));
            Assert.That(FallenKinRules.MovesFor(heroClass, 4), Is.EqualTo(moves.Take(1)));
            Assert.That(FallenKinRules.MovesFor(heroClass, 13), Is.EqualTo(moves));
        }

        [Test]
        public void Shades_appear_only_where_an_ancestor_fell_and_from_floor_two()
        {
            var bloodline = FamilyWithAShade();
            Assert.That(FallenKinRules.Candidates(bloodline, 6).Single().Name, Is.EqualTo("Defne"));
            Assert.That(FallenKinRules.Candidates(bloodline, 5), Is.Empty);

            var early = LineageTestKit.FourGenerations();
            early.EndRun(new HeirEnding(HeirFate.Fell, 1, "Zombie", 10, 0));
            Assert.That(FallenKinRules.Candidates(early, 1), Is.Empty, "never on floor 1");

            var shades = FallenKinRules.Candidates(bloodline, 6);
            Assert.That(FallenKinRules.Pick(shades, 6, 3, TestRandom.AlwaysLow(percent: true)), Is.Null, "only the fourth slot");
            Assert.That(FallenKinRules.Pick(shades, 6, 4, TestRandom.AlwaysLow(percent: false)), Is.Null);
            Assert.That(FallenKinRules.Pick(shades, 6, 4, TestRandom.AlwaysLow(percent: true)).Name, Is.EqualTo("Defne"));
            Assert.That(FallenKinRules.Pick(Array.Empty<Heir>(), 6, 4, TestRandom.AlwaysLow(percent: true)), Is.Null);
        }

        [Test]
        public void A_shade_appears_half_the_time()
        {
            var shades = FallenKinRules.Candidates(FamilyWithAShade(), 6);
            var random = new SeededRandom(8);
            int seen = Enumerable.Range(0, 20000).Count(_ => FallenKinRules.Pick(shades, 6, 4, random) != null);
            Assert.That(seen / 20000.0, Is.EqualTo(0.5).Within(0.012));
        }

        [Test]
        public void A_shade_returns_a_quarter_of_the_lost_gold_and_is_named_for_the_heir()
        {
            var defne = FamilyWithAShade().Get(4);
            Assert.That(FallenKinRules.GoldReturned(defne), Is.EqualTo(92));
            Assert.That(FallenKinRules.NameFor(defne), Is.EqualTo("Shade of Defne the Eagle-Eyed"));
            Assert.That(FallenKinRules.TraitsFor(defne).HpScale, Is.EqualTo(1.3));
        }

        [Test]
        public void The_fourth_slot_rolls_the_shade_first_then_the_elite()
        {
            var shades = FallenKinRules.Candidates(FamilyWithAShade(), 6);
            var yes = TestRandom.AlwaysLow(percent: true);
            var no = TestRandom.AlwaysLow(percent: false);

            Assert.That(FourthSlot.Roll(6, shades, yes).Kind, Is.EqualTo(FourthSlotKind.FallenKin));
            Assert.That(FourthSlot.Roll(6, shades, yes).Shade.Name, Is.EqualTo("Defne"));
            Assert.That(FourthSlot.Roll(5, Array.Empty<Heir>(), yes).Kind, Is.EqualTo(FourthSlotKind.Elite));
            Assert.That(FourthSlot.Roll(3, Array.Empty<Heir>(), yes).Kind, Is.EqualTo(FourthSlotKind.Common));
            Assert.That(FourthSlot.Roll(6, shades, no).Kind, Is.EqualTo(FourthSlotKind.Common));
            Assert.Throws<ArgumentException>(() => new FourthSlotPlan(FourthSlotKind.FallenKin, null));
        }

        [Test]
        public void New_enemies_carry_the_design_traits()
        {
            EnemyTraits Traits(string id) => DenRoster.NewEnemies.Single(e => e.Id == id).Traits;

            Assert.That(Traits("coffin-mimic").GoodDamagePercent, Is.EqualTo(70), "armor 30");
            Assert.That(Traits("candle-wraith").WindupJitter, Is.EqualTo(0.2), "erratic 0.2");
            Assert.That(Traits("bone-hound").WindupScale, Is.EqualTo(0.8));
            Assert.That(Traits("ink-imp").DodgePercent, Is.EqualTo(20));
            Assert.That(Traits("librarian-lich").RegenPercent, Is.EqualTo(4));
            Assert.That(Traits("living-tome").Thorns, Is.True);
            Assert.That(Traits("crystal-golem").GoodDamagePercent, Is.EqualTo(50));
            Assert.That(Traits("forge-golem").GoodDamagePercent, Is.EqualTo(60));
            Assert.That(Traits("forge-golem").HpScale, Is.EqualTo(1.3));
            Assert.That(Traits("ember-bats").WindupScale, Is.EqualTo(0.85));
            Assert.That(Traits("slag-slime").RegenPercent, Is.EqualTo(6));
            Assert.That(Traits("masked-courtier").DodgePercent, Is.EqualTo(25));
            Assert.That(Traits("royal-executioner").AttackScale, Is.EqualTo(1.3));
            Assert.That(Traits("twin-shadows").WindupJitter, Is.EqualTo(0.2));
            Assert.That(Traits("crossbow-guard").GoodDamagePercent, Is.EqualTo(75));
            Assert.That(Traits("rust-sentinel").GoodDamagePercent, Is.EqualTo(50));
            Assert.That(Traits("den-leech").Vampiric, Is.True);
            Assert.That(Traits("mirror-shade").DodgePercent, Is.EqualTo(30));
            Assert.That(Traits("gravedigger").Signature, Is.EqualTo(EnemyTraits.None.Signature));

            Assert.That(DenRoster.NewEnemies.Count, Is.EqualTo(20));
            Assert.That(DenRoster.NewEnemies.All(e => e.Kind == EnemyKind.Common), Is.True);
            // The catalog takes them as they are, after the original roster; every old id stays.
            Assert.That(EnemyCatalog.NewCommons, Is.EqualTo(DenRoster.NewEnemies));
            Assert.That(EnemyCatalog.AllCommons.Select(e => e.Id),
                Is.EqualTo(EnemyCatalog.Commons.Concat(DenRoster.NewEnemies).Select(e => e.Id)));
            Assert.That(DenRoster.NewEnemies.All(e => EnemyCatalog.Find(e.Id) == e), Is.True);
        }

        [Test]
        public void Archetypes_follow_the_design()
        {
            var expected = new Dictionary<string, Archetype>
            {
                ["gravedigger"] = Archetype.Humanoid, ["coffin-mimic"] = Archetype.Brute, ["candle-wraith"] = Archetype.Spirit,
                ["bone-hound"] = Archetype.Rat, ["ink-imp"] = Archetype.Spirit, ["librarian-lich"] = Archetype.Caster,
                ["living-tome"] = Archetype.Caster, ["crystal-golem"] = Archetype.Brute, ["forge-golem"] = Archetype.Brute,
                ["ember-bats"] = Archetype.Bird, ["chain-jailer"] = Archetype.Humanoid, ["slag-slime"] = Archetype.Spirit,
                ["masked-courtier"] = Archetype.Humanoid, ["royal-executioner"] = Archetype.Brute, ["twin-shadows"] = Archetype.Spirit,
                ["crossbow-guard"] = Archetype.Humanoid, ["abyss-eye"] = Archetype.Spirit, ["rust-sentinel"] = Archetype.Humanoid,
                ["den-leech"] = Archetype.Rat, ["mirror-shade"] = Archetype.Spirit,
            };
            foreach (var enemy in DenRoster.NewEnemies) Assert.That(enemy.Archetype, Is.EqualTo(expected[enemy.Id]), enemy.Id);
        }
    }
}
