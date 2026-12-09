using System;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class FamilyProgressionTests
    {
        private static Progression NewFamily() => Progression.NewGame(new SeededRandom(21));

        private static RunReport Run(RunOutcome outcome, int floor = 3, int gold = 0, GameModeId mode = GameModeId.Bloodline) =>
            new RunReport { Mode = mode, Outcome = outcome, Floor = floor, GoldCarried = gold };

        private static RunReport Beat(params BossId[] bosses)
        {
            var report = Run(RunOutcome.Escaped, 6);
            report.Stats.BossesDefeated.AddRange(bosses);
            return report;
        }

        /// <summary>Picks the first child so the next Bloodline run can be recorded.</summary>
        private static Heir NextHeir(Progression progression, int seed = 2)
        {
            progression.OfferChildren(new SeededRandom((ulong)seed));
            return progression.ChooseHeir(0);
        }

        private static Progression Rich(int gold)
        {
            var progression = NewFamily();
            progression.Record(Run(RunOutcome.Escaped, 2, gold));
            NextHeir(progression);
            return progression;
        }

        [Test]
        public void A_new_family_has_a_founder_an_empty_wallet_and_the_starting_modes()
        {
            var progression = NewFamily();
            Assert.That(progression.Wallet, Is.Zero);
            Assert.That(progression.Bloodline.Current.Id, Is.EqualTo(Bloodline.FounderId));
            Assert.That(progression.NeedsHeir, Is.False);
            Assert.That(progression.UnlockedModes, Is.EquivalentTo(new[] { GameModeId.Bloodline, GameModeId.Classic, GameModeId.TrainingYard }));
        }

        [Test]
        public void An_escape_banks_everything_and_ends_the_heirs_story()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            var summary = progression.Record(Run(RunOutcome.Escaped, 5, 700));

            Assert.That(summary.GoldBanked, Is.EqualTo(700));
            Assert.That(summary.GoldLost, Is.Zero);
            Assert.That(progression.Wallet, Is.EqualTo(700 + summary.FeatGold));
            Assert.That(founder.Fate, Is.EqualTo(HeirFate.Escaped));
            Assert.That(summary.Heir, Is.SameAs(founder));
            Assert.That(summary.Story, Does.Contain("Escaped from floor 5 with 700 gold"));
            Assert.That(summary.ChildrenAwait && progression.NeedsHeir, Is.True);
            Assert.That(progression.Stats.Escapes, Is.EqualTo(1));
            Assert.That(progression.Stats.GoldBanked, Is.EqualTo(700));
        }

        [Test]
        public void A_fall_keeps_only_the_Family_Vaults_share()
        {
            var progression = Rich(2000);
            progression.TryBuild(BuildingId.FamilyVault);
            progression.TryBuild(BuildingId.FamilyVault);
            int wallet = progression.Wallet;

            var summary = progression.Record(Run(RunOutcome.Fallen, 4, 1000));
            Assert.That(summary.VaultKept, Is.EqualTo(400), "a fifth, and 20 points for Vault 2");
            Assert.That(summary.GoldBanked, Is.EqualTo(400));
            Assert.That(summary.GoldLost, Is.EqualTo(600));
            Assert.That(progression.Wallet, Is.EqualTo(wallet + 400 + summary.FeatGold));
            Assert.That(summary.Heir.GoldLost, Is.EqualTo(600), "what the den kept");
        }

        [Test]
        public void A_second_Bloodline_run_waits_for_the_next_heir_but_other_modes_do_not()
        {
            var progression = NewFamily();
            progression.Record(Run(RunOutcome.Fallen));
            Assert.Throws<InvalidOperationException>(() => progression.Record(Run(RunOutcome.Fallen)));
            Assert.DoesNotThrow(() => progression.Record(Run(RunOutcome.Fallen, mode: GameModeId.Gauntlet)));
            Assert.DoesNotThrow(() => progression.Record(Run(RunOutcome.Fallen, mode: GameModeId.Classic)));

            NextHeir(progression);
            Assert.DoesNotThrow(() => progression.Record(Run(RunOutcome.Fallen)));
        }

        [Test]
        public void Each_heirloom_is_found_once_by_the_heir_who_beat_its_boss()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            var first = progression.Record(Beat(BossId.Galio, BossId.Hexmother));
            Assert.That(first.NewHeirlooms, Is.EqualTo(new[] { HeirloomId.Gatekey, HeirloomId.HexThread }));
            Assert.That(progression.Heirlooms.FoundBy(HeirloomId.Gatekey), Is.EqualTo(founder.Id));
            Assert.That(progression.Codex.HasFound(HeirloomId.HexThread), Is.True);
            Assert.That(founder.HeirloomsFound, Is.EqualTo(new[] { HeirloomId.Gatekey, HeirloomId.HexThread }));

            NextHeir(progression);
            var second = progression.Record(Beat(BossId.Galio));
            Assert.That(second.NewHeirlooms, Is.Empty);
            Assert.That(progression.Heirlooms.FoundBy(HeirloomId.Gatekey), Is.EqualTo(founder.Id));
        }

        [Test]
        public void Beating_the_First_Keeper_brings_the_Lantern_and_ends_the_saga_once()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            var summary = progression.Record(Beat(BossId.FirstKeeper));

            Assert.That(summary.SagaEnded, Is.True);
            Assert.That(summary.NewHeirlooms, Is.EqualTo(new[] { HeirloomId.KeepersLantern }));
            Assert.That(summary.NewFeats, Has.Member(FeatId.BeatFirstKeeper));
            Assert.That(progression.Bloodline.SagaEndedById, Is.EqualTo(founder.Id));

            var heir = NextHeir(progression);
            Assert.That(progression.Record(Beat(BossId.FirstKeeper)).SagaEnded, Is.False);
            Assert.That(progression.Bloodline.SagaEndedById, Is.EqualTo(founder.Id));
            Assert.That(progression.BuildProfile(heir, GameModeId.Bloodline).StartingFocus, Is.EqualTo(HeirloomCatalog.LanternStartingFocus));
        }

        [Test]
        public void Shades_wait_on_their_floor_until_an_heir_lays_them_to_rest()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            var fall = Run(RunOutcome.Fallen, 5, 400);
            fall.KillerName = "Bone Hound";
            progression.Record(fall);
            var heir = NextHeir(progression);

            Assert.That(progression.ShadesOn(5), Is.EqualTo(new[] { founder }));
            Assert.That(progression.ShadesOn(4), Is.Empty);

            int wallet = progression.Wallet;
            var report = Run(RunOutcome.Fallen, 6);
            report.Stats.ShadesLaidToRest.Add(founder.Id);
            report.Stats.ShadesLaidToRest.Add(founder.Id);
            report.Stats.ShadesLaidToRest.Add(heir.Id);
            report.Stats.ShadesLaidToRest.Add(999);
            var summary = progression.Record(report);

            Assert.That(summary.ShadesLaidToRest, Is.EqualTo(new[] { founder }));
            Assert.That(summary.ShadeGold, Is.EqualTo(80), "25% of the 320 the founder lost (a fifth of 400 went home)");
            Assert.That(progression.Wallet, Is.EqualTo(wallet + 80 + summary.VaultKept + summary.FeatGold));
            Assert.That(founder.IsLaidToRest, Is.True);
            Assert.That(founder.LaidToRestBy, Is.EqualTo(heir.Title));
            Assert.That(founder.Story(), Does.EndWith("Laid to rest by " + heir.Title + "."));
            Assert.That(progression.ShadesOn(5), Is.Empty);
        }

        [Test]
        public void Shade_gold_is_paid_only_in_modes_that_pay()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            progression.Record(Run(RunOutcome.Fallen, 5, 400));
            NextHeir(progression);

            var report = Run(RunOutcome.Fallen, 5, mode: GameModeId.Gauntlet);
            report.Stats.ShadesLaidToRest.Add(founder.Id);
            var summary = progression.Record(report);
            Assert.That(summary.ShadesLaidToRest, Is.EqualTo(new[] { founder }));
            Assert.That(summary.ShadeGold, Is.Zero);
        }

        [Test]
        public void Curses_open_once_the_Shade_Knight_falls()
        {
            var progression = NewFamily();
            Assert.That(progression.SetCurse(CurseId.Fog, true), Is.False);

            var summary = progression.Record(Beat(BossId.ShadeKnight));
            Assert.That(summary.CursesUnlocked, Is.True);
            Assert.That(progression.SetCurse(CurseId.Fog, true), Is.True);
            Assert.That(progression.Curses.Active, Is.EqualTo(new[] { CurseId.Fog }));

            NextHeir(progression);
            Assert.That(progression.Record(Beat(BossId.ShadeKnight)).CursesUnlocked, Is.False);
        }

        [Test]
        public void Feats_pay_their_gold_once()
        {
            var progression = NewFamily();
            var first = progression.Record(Beat(BossId.Galio));
            Assert.That(first.NewFeats, Is.EqualTo(new[] { FeatId.BeatGalio }));
            Assert.That(first.FeatGold, Is.EqualTo(200));
            Assert.That(progression.Feats.Has(FeatId.BeatGalio), Is.True);

            NextHeir(progression);
            var second = progression.Record(Beat(BossId.Galio));
            Assert.That(second.NewFeats, Has.No.Member(FeatId.BeatGalio));
            Assert.That(second.FeatGold, Is.EqualTo(second.NewFeats.Sum(f => FeatCatalog.Get(f).RewardGold)));
        }

        [Test]
        public void Three_active_curses_count_only_in_Bloodline()
        {
            var progression = NewFamily();
            progression.Record(Beat(BossId.ShadeKnight));
            NextHeir(progression);
            progression.SetCurse(CurseId.Fog, true);
            progression.SetCurse(CurseId.NoRest, true);
            progression.SetCurse(CurseId.IronHides, true);

            Assert.That(progression.Record(Run(RunOutcome.Fallen, mode: GameModeId.Classic)).NewFeats, Has.No.Member(FeatId.ThreeCurses));
            Assert.That(progression.Record(Run(RunOutcome.Fallen)).NewFeats, Has.Member(FeatId.ThreeCurses));
        }

        [Test]
        public void Six_combos_seen_in_offers_earn_the_matchmaker()
        {
            var progression = NewFamily();
            var pairs = GeneComboCatalog.All.Take(6).Select(c => c.Genes);
            int id = 100;
            foreach (var pair in pairs)
            {
                progression.Codex.SeeHeir(new Heir(id++, 1, 2, "Ada", HeroClassId.Knight,
                    new[] { pair.First, pair.Second }, Array.Empty<GeneId>(), LineageTestKit.ParentLook));
            }

            Assert.That(progression.Codex.Combos, Has.Count.EqualTo(6));
            Assert.That(progression.Record(Run(RunOutcome.Fallen)).NewFeats, Has.Member(FeatId.DiscoverSixCombos));
        }

        [Test]
        public void The_Daily_Den_keeps_a_best_per_day_and_leaves_the_family_alone()
        {
            var progression = NewFamily();
            var founder = progression.Bloodline.Current;
            int today = DailyDen.DateKey(2026, 12, 8);

            var daily = Run(RunOutcome.Escaped, 4, 300, GameModeId.DailyDen);
            daily.DailyDate = today;
            var first = progression.Record(daily);
            Assert.That(first.NewDailyBest, Is.True);
            Assert.That(first.Score, Is.EqualTo(300));
            Assert.That(progression.DailyBest(today), Is.EqualTo(300));
            Assert.That(progression.Wallet, Is.EqualTo(first.FeatGold), "the Daily Den banks no gold, only feats pay");
            Assert.That(first.NewFeats, Has.Member(FeatId.DailyDenFinished));
            Assert.That(founder.Fate, Is.EqualTo(HeirFate.Alive));
            Assert.That(first.Heir, Is.Null);

            var worse = Run(RunOutcome.Escaped, 4, 100, GameModeId.DailyDen);
            worse.DailyDate = today;
            Assert.That(progression.Record(worse).NewDailyBest, Is.False);
            Assert.That(progression.DailyBest(today), Is.EqualTo(300));
        }

        [Test]
        public void Only_the_last_60_daily_bests_are_kept()
        {
            var progression = NewFamily();
            var day = new DateTime(2026, 1, 1);
            for (int i = 0; i < DailyDen.KeepDays + 1; i++)
            {
                var date = day.AddDays(i);
                var daily = Run(RunOutcome.Escaped, 2, 10 + i, GameModeId.DailyDen);
                daily.DailyDate = DailyDen.DateKey(date.Year, date.Month, date.Day);
                progression.Record(daily);
            }

            Assert.That(progression.DailyBest(20260101), Is.Zero);
            Assert.That(progression.DailyBest(20260102), Is.EqualTo(11));
            Assert.That(progression.ToSaveData().dailyBests, Has.Count.EqualTo(DailyDen.KeepDays));
        }

        [Test]
        public void A_practice_run_only_teaches_the_codex()
        {
            var progression = NewFamily();
            var report = Run(RunOutcome.Escaped, 9, 5000, GameModeId.TrainingYard);
            report.Stats.PatternsPerfected.Add(PatternId.Grapple);
            report.Stats.BossesDefeated.Add(BossId.Galio);
            var summary = progression.Record(report);

            Assert.That(progression.Codex.HasPerfected(PatternId.Grapple), Is.True);
            Assert.That(progression.Wallet, Is.Zero);
            Assert.That(progression.Stats.Runs, Is.Zero);
            Assert.That(progression.Heirlooms.Found, Is.Empty);
            Assert.That(progression.Feats.Earned, Is.Empty);
            Assert.That(progression.NeedsHeir, Is.False);
            Assert.That(summary.Mode, Is.EqualTo(GameModeId.TrainingYard));
        }

        [Test]
        public void Modes_open_as_the_family_earns_them()
        {
            var progression = NewFamily();
            var fall = progression.Record(Run(RunOutcome.Fallen, 4));
            Assert.That(fall.ModesUnlocked, Is.EqualTo(new[] { GameModeId.Gauntlet }));

            NextHeir(progression);
            var escape = progression.Record(Beat(BossId.Galio));
            Assert.That(escape.ModesUnlocked, Is.EqualTo(new[] { GameModeId.DailyDen, GameModeId.BossRush }));
            Assert.That(ModeCatalog.All.All(m => progression.IsModeUnlocked(m.Id)), Is.True);
        }

        [Test]
        public void Depth_and_best_score_are_kept_by_depth_modes_only()
        {
            var progression = NewFamily();
            var gauntlet = Run(RunOutcome.Fallen, 30, mode: GameModeId.Gauntlet);
            gauntlet.Stats.Kills = 42;
            progression.Record(gauntlet);
            Assert.That(progression.DeepestFloor, Is.Zero);
            Assert.That(progression.Stats.GauntletBestKills, Is.EqualTo(42));

            var summary = progression.Record(Run(RunOutcome.Escaped, 8, 900));
            Assert.That(summary.NewDeepestFloor && summary.NewBestScore, Is.True);
            Assert.That(progression.DeepestFloor, Is.EqualTo(8));
            Assert.That(progression.BestScore, Is.EqualTo(900));
        }

        [Test]
        public void Children_on_offer_enter_the_codex_once()
        {
            var progression = NewFamily();
            progression.Record(Run(RunOutcome.Fallen));
            var offer = progression.OfferChildren(new SeededRandom(8));
            foreach (var child in offer)
            {
                foreach (var gene in child.Genes)
                {
                    Assert.That(progression.Codex.HasSeen(gene), Is.True);
                    int first = progression.Codex.FirstSeenBy(gene).Value;
                    Assert.That(first == child.Id || first < child.Id, Is.True, gene.ToString());
                }

                foreach (var combo in child.Combos) Assert.That(progression.Codex.HasSeen(combo), Is.True);
            }

            var seen = progression.Codex.Genes.ToArray();
            Assert.That(progression.OfferChildren(new SeededRandom(99)), Is.SameAs(offer));
            Assert.That(progression.Codex.Genes, Is.EquivalentTo(seen));
        }

        [Test]
        public void A_reroll_shows_new_children_to_the_codex()
        {
            var progression = Rich(5000);
            progression.TryBuild(BuildingId.Nursery);
            progression.TryBuild(BuildingId.Nursery);
            progression.Record(Run(RunOutcome.Fallen));
            progression.OfferChildren(new SeededRandom(8));

            Assert.That(progression.CanReroll, Is.True);
            var reroll = progression.RerollChildren(new SeededRandom(77));
            Assert.That(reroll, Has.Count.EqualTo(4));
            foreach (var gene in reroll.SelectMany(c => c.Genes)) Assert.That(progression.Codex.HasSeen(gene), Is.True);
            Assert.That(progression.CanReroll, Is.False);
        }

        [Test]
        public void Building_and_unlocking_spend_the_wallet()
        {
            var progression = NewFamily();
            Assert.That(progression.CheckBuild(BuildingId.Forge), Is.EqualTo(BuildCheck.NeedsGold));
            Assert.That(progression.TryBuild(BuildingId.Forge), Is.False);

            progression = Rich(1000);
            int wallet = progression.Wallet;
            int changes = 0;
            progression.Changed += () => changes++;

            Assert.That(progression.TryBuild(BuildingId.Forge), Is.True);
            Assert.That(progression.Wallet, Is.EqualTo(wallet - 50));
            Assert.That(progression.TryUnlock(HeroClassId.Duelist), Is.True);
            Assert.That(progression.Wallet, Is.EqualTo(wallet - 350));
            Assert.That(progression.TryUnlock(HeroClassId.Duelist), Is.False);
            Assert.That(progression.CheckUnlock(HeroClassId.Duelist), Is.EqualTo(BuildCheck.AlreadyUnlocked));
            Assert.That(progression.CheckBuild(BuildingId.MapRoom), Is.EqualTo(BuildCheck.NeedsBoss));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void Changed_fires_when_a_run_is_recorded_and_settings_move()
        {
            var progression = NewFamily();
            int changes = 0;
            progression.Changed += () => changes++;
            progression.Record(Run(RunOutcome.Fallen));
            Assert.That(changes, Is.EqualTo(1));

            progression.Muted = true;
            progression.Muted = true;
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void A_profile_uses_the_familys_manor_heirlooms_curses_and_the_parents_name()
        {
            var progression = Rich(3000);
            progression.TryBuild(BuildingId.Infirmary);
            var heir = progression.Bloodline.Current;
            var profile = progression.BuildProfile();

            Assert.That(profile.Name, Is.EqualTo(heir.Name));
            Assert.That(profile.MaxHp, Is.EqualTo(HeroProfileBuilder.For(heir).WithManor(progression.Manor).Build().MaxHp));
            Assert.That(progression.BuildProfile(heir, GameModeId.Classic).Class, Is.EqualTo(HeroClassId.Knight));
        }

        // The first edition's API

        [Test]
        public void A_first_edition_run_banks_gold_and_keeps_records()
        {
            var progression = NewFamily();
            Assert.That(progression.Record(new RunResult(RunOutcome.Escaped, 450, 0, 5, 5, 9, 1)), Is.True);
            Assert.That(progression.Wallet, Is.EqualTo(450));
            Assert.That(progression.BestScore, Is.EqualTo(450));
            Assert.That(progression.DeepestFloor, Is.EqualTo(5));
            Assert.That(progression.Runs, Is.EqualTo(1));
            Assert.That(progression.NeedsHeir, Is.False, "the first edition never touches the family tree");
            Assert.That(progression.IsModeUnlocked(GameModeId.Gauntlet), Is.True);

            Assert.That(progression.Record(new RunResult(RunOutcome.Fallen, 0, 300, 2, 2, 1, 0)), Is.False);
            Assert.That(progression.Stats.Falls, Is.EqualTo(1));
            Assert.That(progression.Wallet, Is.EqualTo(510), "a fall sends a fifth of the purse home");
        }

        [Test]
        public void The_first_edition_loadout_is_the_classic_hero()
        {
            var progression = Rich(1000);
            Assert.That(progression.TryBuy(UpgradeType.Sword), Is.True);
            Assert.That(progression.TryBuy(UpgradeType.Heart), Is.True);
            var loadout = progression.CreateLoadout();
            var classic = progression.BuildProfile(GameModeId.Classic);
            Assert.That(loadout.MaxHp, Is.EqualTo(classic.MaxHp));
            Assert.That(loadout.MaxHp, Is.EqualTo(115));
            Assert.That(progression.Level(UpgradeType.Sword), Is.EqualTo(1));
        }
    }
}
