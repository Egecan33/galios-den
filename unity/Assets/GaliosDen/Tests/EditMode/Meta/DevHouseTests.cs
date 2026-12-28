using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Meta
{
    /// <summary>
    /// Developer mode's house (<c>?dev=1</c>): everything open, an adult of
    /// every class ready to go down, the Manor at its caps, a purse that never
    /// blocks a purchase, an old tree, and the same house from the same seed.
    /// </summary>
    public sealed class DevHouseTests
    {
        private static Progression _house;

        private static Progression House => _house ?? (_house = DevHouse.Build());

        [Test]
        public void Nothing_is_left_closed()
        {
            Assert.That(DevHouse.Closed(House), Is.Empty);
        }

        [Test]
        public void A_new_family_is_closed_almost_everywhere_so_the_check_has_teeth()
        {
            var plain = Progression.NewGame(new SeededRandom(5), "en");
            var closed = DevHouse.Closed(plain);
            Assert.That(closed, Has.Some.StartsWith("manor "));
            Assert.That(closed, Has.Some.StartsWith("class "));
            Assert.That(closed, Has.Some.StartsWith("mode "));
            Assert.That(closed, Has.Some.StartsWith("codex enemy "));
            Assert.That(closed, Has.Some.StartsWith("lesson "));
            Assert.That(closed, Has.Some.EqualTo("pact"));
            Assert.That(closed, Has.Some.EqualTo("curses"));
        }

        [Test]
        public void Every_class_has_an_adult_who_can_go_down_at_full_might()
        {
            foreach (var info in HeroClassCatalog.All)
            {
                var ready = House.Candidates.Where(p => p.Class == info.Id).ToList();
                Assert.That(ready, Is.Not.Empty, info.Id + " has no adult of age");
                Assert.That(ready.Any(p => House.CheckSend(p) == SendCheck.Ok && House.Might(p) == FamilyTuning.MightCap), Is.True, info.Id.ToString());
            }

            Assert.That(House.NeedsHeir, Is.False, "an heir is chosen and the Hall can descend at once");
            Assert.That(House.AwaitsHouseName, Is.False, "the house is named, so no naming sheet opens");
        }

        [Test]
        public void Each_class_can_actually_be_sent_down()
        {
            foreach (var info in HeroClassCatalog.All)
            {
                var family = DevHouse.Build();
                var person = family.Candidates.First(p => p.Class == info.Id);
                Assert.That(family.SendDown(person), Is.SameAs(person));
                Assert.That(family.Bloodline.Current.Class, Is.EqualTo(info.Id));
            }
        }

        [Test]
        public void The_house_is_old_with_dead_spouses_and_children()
        {
            var tree = House.Bloodline;
            Assert.That(tree.Generations, Is.GreaterThanOrEqualTo(DevHouse.MinGenerations));
            Assert.That(tree.All.Count(p => !p.IsAlive), Is.GreaterThanOrEqualTo(3), "the dead");
            Assert.That(tree.All.Count(p => !p.IsBlood), Is.GreaterThanOrEqualTo(2), "spouses");
            Assert.That(tree.All.Count, Is.InRange(20, 120), "a mid-sized tree");
            Assert.That(House.Runs, Is.GreaterThanOrEqualTo(DevHouse.MinDescents));
        }

        [Test]
        public void Any_seed_and_language_leaves_nothing_closed_and_opens_on_a_sound_heir([Values(1UL, 2UL, 3UL, 7UL, 11UL, 77UL)] ulong seed, [Values(null, "en", "tr", "de")] string language)
        {
            // The game builds it from the launch's seed and the device's language (?dev=1&seed=7 in DevModeTests).
            var family = DevHouse.Build(seed, language);
            Assert.That(DevHouse.Closed(family), Is.Empty);
            var heir = family.Bloodline.Current;
            Assert.That(family.Might(heir), Is.EqualTo(FamilyTuning.MightCap));
            Assert.That(HeirChoice.Flaws(heir), Is.Zero, "no burdens or quirks");
        }

        [Test]
        public void It_opens_on_a_sound_heir_and_the_next_pick_after_a_fall_is_sound_too()
        {
            var family = DevHouse.Build();
            var heir = family.Bloodline.Current;
            Assert.That(heir.IsAlive && heir.IsBlood, Is.True);
            Assert.That(family.Might(heir), Is.EqualTo(FamilyTuning.MightCap), "full might");
            Assert.That(heir.Genes.Where(g => GeneCatalog.Get(g).Kind != GeneKind.Gift), Is.Empty, "no burdens or quirks");
            Assert.That(HeirChoice.Suggest(family)[0].Person, Is.EqualTo(heir), "the picker agrees");

            var fall = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 8, KillerName = "Hexmother" };
            fall.Stats.FloorsCleared = 7;
            family.Record(fall);
            Assert.That(heir.IsAlive, Is.False);
            var next = HeirChoice.Suggest(family)[0].Person;
            Assert.That(family.Might(next), Is.EqualTo(FamilyTuning.MightCap), "the next first suggestion is at full might");
            Assert.That(next.Genes.Where(g => GeneCatalog.Get(g).Kind != GeneKind.Gift), Is.Empty, "and sound");
            Assert.That(HeirChoice.Strongest(family), Is.EqualTo(next), "and preselected in the picker");

            // The flawed stay in the family: the house still shows burdens and quirks.
            Assert.That(family.Bloodline.All.Any(p => p.Genes.Any(g => GeneCatalog.Get(g).Kind == GeneKind.Burden)), Is.True, "burdens in the house");
            Assert.That(family.Bloodline.All.Any(p => p.Genes.Any(g => GeneCatalog.Get(g).Kind == GeneKind.Quirk)), Is.True, "quirks in the house");
        }

        [Test]
        public void It_shows_every_family_choice_once_at_least()
        {
            var tree = House.Bloodline;
            var spouses = tree.All.Where(p => p.Kin == Kin.MarriedIn).ToList();
            Assert.That(spouses.Any(p => p.Match == MatchKind.House), Is.True, "a match within the house (true blood)");
            Assert.That(spouses.Any(p => p.Match == MatchKind.Outsider), Is.True, "a match with another house (new blood)");
            Assert.That(tree.All.Any(p => p.Training == TrainingState.Finished && tree.TeacherOf(p) != null), Is.True, "a teacher pair that finished");
            Assert.That(tree.All.Any(p => p.Training == TrainingState.CutShort && tree.TeacherOf(p) != null), Is.True, "a teacher pair cut short");
            var marks = tree.All.SelectMany(p => tree.MarksOf(p)).Select(m => m.Kind).ToList();
            Assert.That(marks, Has.Member(FamilyMarkKind.ScoreToSettle), "a score to settle");
            Assert.That(marks, Has.Member(FamilyMarkKind.RaisedByTheHouse), "a child raised by the house");
        }

        [Test]
        public void Its_family_choices_survive_a_save_and_a_load()
        {
            var loaded = new Progression(House.ToSaveData()).Bloodline;
            var tree = House.Bloodline;
            Assert.That(loaded.All.Select(p => p.Match + "/" + p.Training + "/" + p.TeacherId),
                Is.EqualTo(tree.All.Select(p => p.Match + "/" + p.Training + "/" + p.TeacherId)));
            Assert.That(loaded.All.SelectMany(p => loaded.MarksOf(p)).Count(), Is.EqualTo(tree.All.SelectMany(p => tree.MarksOf(p)).Count()));
        }

        [Test]
        public void Every_manor_upgrade_is_at_its_cap_and_every_class_is_bought()
        {
            foreach (var info in ManorCatalog.All)
            {
                Assert.That(House.Manor.Level(info.Id), Is.EqualTo(info.MaxLevel), info.Id.ToString());
                if (info.Id != BuildingId.Barracks) Assert.That(House.CheckBuild(info.Id), Is.EqualTo(BuildCheck.Maxed), info.Id.ToString());
            }

            foreach (var info in HeroClassCatalog.All) Assert.That(House.Manor.IsUnlocked(info.Id), Is.True, info.Id.ToString());
        }

        [Test]
        public void Gold_never_blocks_a_purchase_and_the_purse_never_runs_dry()
        {
            var family = DevHouse.Build();
            var dice = new SeededRandom(9);
            Assert.That(family.Wallet, Is.EqualTo(Progression.BottomlessGold));
            for (int i = 0; i < 40; i++)
            {
                Assert.That(family.CheckShrine(ShrineTuning.TenPulls), Is.EqualTo(ShrineCheck.Ok));
                Assert.That(family.PullShrine(ShrineTuning.TenPulls, dice), Is.Not.Null);
                Assert.That(family.Wallet, Is.EqualTo(Progression.BottomlessGold));
            }

            foreach (var pack in PackCatalog.All)
            {
                for (int i = 0; i < 5; i++)
                {
                    Assert.That(family.CheckPack(pack.Id), Is.EqualTo(PackCheck.Ok), pack.Id.ToString());
                    Assert.That(family.BuyPack(pack.Id, dice), Is.Not.Null);
                }
            }

            var unwed = family.Bloodline.Living.FirstOrDefault(p => family.Bloodline.CheckMatch(p) == MatchCheck.Ok);
            if (unwed != null)
            {
                for (int i = 0; i < family.Suitors(unwed).Count; i++) Assert.That(family.CheckMatch(unwed, i), Is.Not.EqualTo(MatchCheck.NeedsGold));
            }

            Assert.That(family.Wallet, Is.EqualTo(Progression.BottomlessGold));
        }

        [Test]
        public void Every_mode_curse_pact_condition_and_codex_section_is_open()
        {
            foreach (GameModeId mode in System.Enum.GetValues(typeof(GameModeId))) Assert.That(House.IsModeUnlocked(mode), Is.True, mode.ToString());
            Assert.That(House.Curses.Unlocked, Is.True);
            Assert.That(House.PactOpen, Is.True);
            Assert.That(House.MaxBlight, Is.EqualTo(PactCatalog.MaxBlight));
            foreach (var lesson in LessonCatalog.Secrets) Assert.That(CodexKnowledge.ListedLessons(House.Codex), Does.Contain(lesson), "the secret lessons are listed");
            Assert.That(House.Codex.PagesPredateTracking, Is.True, "known pages are marked read on first open instead of a NEW on each");
            Assert.That(House.Live.Rank, Is.EqualTo(GaliosDen.Core.Live.RankCurve.MaxRank));
        }

        [Test]
        public void The_best_gear_is_worn_and_every_piece_is_owned_at_its_top()
        {
            Assert.That(House.Gear.Loadout, Is.Not.Empty);
            foreach (var item in House.Gear.Loadout)
            {
                Assert.That(item.Rarity, Is.EqualTo(GearRarity.Legendary));
                Assert.That(item.Level, Is.EqualTo(GearTuning.MaxLevel));
            }

            foreach (var info in GearCatalog.All) Assert.That(House.Codex.HasFoundShiny(info.Id), Is.True, info.Id);
        }

        [Test]
        public void Saved_and_loaded_it_stays_open_and_the_purse_comes_from_the_launch_not_the_save()
        {
            var loaded = new Progression(House.ToSaveData());
            Assert.That(DevHouse.Closed(loaded), Is.Empty);
            Assert.That(loaded.BottomlessPurse, Is.False, "the purse is never saved");
            loaded.BottomlessPurse = true;
            Assert.That(loaded.Wallet, Is.EqualTo(Progression.BottomlessGold));
        }

        [Test]
        public void Loading_it_brings_no_stray_cousins()
        {
            // The catch-up for saves from before open classes came home must find every class already in the blood here.
            var loaded = new Progression(House.ToSaveData());
            Assert.That(loaded.Bloodline.All.Count, Is.EqualTo(House.Bloodline.All.Count));
            var again = new Progression(loaded.ToSaveData());
            Assert.That(again.Bloodline.All.Count, Is.EqualTo(House.Bloodline.All.Count));
        }

        [Test]
        public void The_same_seed_builds_the_same_house()
        {
            var a = DevHouse.Build(77);
            var b = DevHouse.Build(77);
            Assert.That(b.Bloodline.FamilyName, Is.EqualTo(a.Bloodline.FamilyName));
            Assert.That(b.Bloodline.All.Select(p => p.Name + p.Class), Is.EqualTo(a.Bloodline.All.Select(p => p.Name + p.Class)));
        }

        // ---------- The half-built house (?dev=2) ----------

        private static Progression _half;

        private static Progression Half => _half ?? (_half = DevHouse.Build(DevHouse.DefaultSeed, null, DevPreset.Half));

        [Test]
        public void The_half_house_has_the_depth_tests_manor_legacy_and_gear()
        {
            var manor = DepthReport.HalfRaisedManor();
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                Assert.That(Half.Manor.Level(info.Id), Is.EqualTo(manor.Level(info.Id)), info.Id.ToString());
            }

            var legacy = DepthReport.HalfLegacy();
            foreach (var boon in LegacyCatalog.All) Assert.That(Half.Legacy.Steps(boon.Id), Is.EqualTo(legacy.Steps(boon.Id)), boon.Id.ToString());
            Assert.That(Half.Gear.Loadout.Select(i => i.Key).OrderBy(k => k), Is.EqualTo(SimFamilies.MidGear().Select(i => i.Key).OrderBy(k => k)), "the mid gear is worn");
            Assert.That(Half.Gear.Loadout.Count(i => i.Rarity == GearRarity.Rare), Is.EqualTo(2), "a couple of Rare pieces");
        }

        [Test]
        public void The_half_house_is_not_maxed_where_it_should_not_be()
        {
            var closed = DevHouse.Closed(Half);
            TestContext.WriteLine(string.Join("\n", closed.Take(12)));
            Assert.That(HeroClassCatalog.All.Count(c => Half.Manor.IsUnlocked(c.Id)), Is.EqualTo(DevHouse.HalfClasses));
            foreach (var boss in BossCatalog.All)
            {
                bool beaten = DevHouse.HalfBosses.Contains(boss.Id);
                Assert.That(Half.Stats.HasBeaten(boss.Id), Is.EqualTo(beaten), boss.Id.ToString());
            }

            Assert.That(Half.Curses.Unlocked, Is.False, "the curses wait for the Shade Knight");
            Assert.That(Half.PactOpen, Is.False, "the Pact waits for the third boss");
            Assert.That(closed, Has.Some.StartsWith("manor Forge"));
            Assert.That(closed, Has.Some.StartsWith("legacy "));
            Assert.That(closed, Has.Some.StartsWith("codex enemy "), "the Codex is only partly filled");
            Assert.That(closed, Has.Some.StartsWith("lesson "), "lessons of what is not met yet are still to come");
            Assert.That(Half.Codex.Meetings(CodexKnowledge.EnemyKey(BossCatalog.Get(BossId.Galio).EnemyId)), Is.GreaterThan(0), "but holds what was met");
            Assert.That(Half.Live.Rank, Is.LessThan(GaliosDen.Core.Live.RankCurve.MaxRank));
        }

        [Test]
        public void The_half_house_has_a_finite_purse_that_buying_spends()
        {
            var family = DevHouse.Build(DevHouse.DefaultSeed, "en", DevPreset.Half);
            Assert.That(family.BottomlessPurse, Is.False);
            Assert.That(family.Wallet, Is.EqualTo(DevHouse.HalfPurse));
            var buildings = ManorCatalog.All.Where(i => i.Id != BuildingId.Barracks).ToList();
            foreach (var info in buildings) TestContext.WriteLine($"{info.Id} {family.Manor.Level(info.Id)}/{info.MaxLevel} next {family.Manor.NextCost(info.Id)} {family.CheckBuild(info.Id)}");
            var affordable = buildings.First(i => family.CheckBuild(i.Id) == BuildCheck.Ok);
            Assert.That(buildings.Any(i => family.CheckBuild(i.Id) == BuildCheck.NeedsGold) || HeroClassCatalog.All.Any(c => family.CheckUnlock(c.Id) == BuildCheck.NeedsGold), Is.True, "not everything is affordable");
            Assert.That(family.TryBuild(affordable.Id), Is.True);
            Assert.That(family.Wallet, Is.LessThan(DevHouse.HalfPurse), "and buying costs gold");

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Wallet, Is.EqualTo(family.Wallet), "the purse is saved like a player's");
        }

        [Test]
        public void The_half_house_is_a_family_of_a_few_generations_with_weddings_and_a_teacher_pair()
        {
            var tree = Half.Bloodline;
            TestContext.WriteLine($"people {tree.All.Count}, living {tree.Living.Count()}, generations {tree.Generations}, year {tree.Year}");
            Assert.That(tree.Generations, Is.InRange(DevHouse.HalfMinGenerations, 5));
            Assert.That(tree.All.Count, Is.InRange(8, 22), "about a dozen people");
            var spouses = tree.All.Where(p => p.Kin == Kin.MarriedIn).ToList();
            Assert.That(spouses.Any(p => p.Match == MatchKind.House), Is.True, "a match within the house");
            Assert.That(spouses.Any(p => p.Match == MatchKind.Outsider), Is.True, "a match with another house");
            Assert.That(tree.All.Any(p => p.Training == TrainingState.Finished && tree.TeacherOf(p) != null), Is.True, "a teacher pair");
        }

        [Test]
        public void The_half_house_opens_on_a_sound_heir_in_any_seed_and_language([Values(1UL, 7UL, 77UL, DevHouse.DefaultSeed)] ulong seed, [Values("en", "tr", "de", "es", "it", "pt", "fr")] string language)
        {
            var family = DevHouse.Build(seed, language, DevPreset.Half);
            var heir = family.Bloodline.Current;
            Assert.That(family.NeedsHeir, Is.False);
            Assert.That(heir.IsAlive && heir.IsBlood, Is.True);
            Assert.That(family.Manor.IsUnlocked(heir.Class), Is.True);
            Assert.That(family.Might(heir), Is.EqualTo(FamilyTuning.MightCap));
            Assert.That(HeirChoice.Flaws(heir), Is.Zero, "no burdens or quirks");
            Assert.That(family.Wallet, Is.EqualTo(DevHouse.HalfPurse));
            Assert.That(family.AwaitsHouseName, Is.False);
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Bloodline.All.Count, Is.EqualTo(family.Bloodline.All.Count), "loads with no stray cousins");
        }

        [Test]
        public void The_half_house_leaves_the_full_one_untouched()
        {
            Assert.That(DevHouse.Closed(DevHouse.Build(DevHouse.DefaultSeed, null, DevPreset.Maxed)), Is.Empty);
            var a = DevHouse.Build(77);
            var b = DevHouse.Build(77, null, DevPreset.Maxed);
            Assert.That(b.Bloodline.All.Select(p => p.Name + p.Class), Is.EqualTo(a.Bloodline.All.Select(p => p.Name + p.Class)));
            Assert.That(House.Bloodline.All.Count, Is.GreaterThan(Half.Bloodline.All.Count), "the full house is the older one");
        }

        [Test]
        public void A_plain_family_has_an_ordinary_purse()
        {
            var plain = Progression.NewGame(new SeededRandom(5), "en");
            Assert.That(plain.BottomlessPurse, Is.False);
            Assert.That(plain.Wallet, Is.EqualTo(0));
            Assert.That(plain.CheckBuild(BuildingId.Forge), Is.EqualTo(BuildCheck.NeedsGold));
        }
    }
}
