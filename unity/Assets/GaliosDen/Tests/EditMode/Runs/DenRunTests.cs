using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The Bloodline den's turn loop, driven through the step API the game uses.</summary>
    public sealed class DenDuelTests
    {
        private static HeroProfile Knight => SimFamilies.Profile(HeroClassId.Knight);

        /// <summary>Plays the run's current fight to its end and returns every duel event.</summary>
        private static List<DuelEvent> PlayFight(Run run, Duel duel, ChallengePilot pilot, List<DuelStep> steps = null)
        {
            var events = new List<DuelEvent>();
            Action<DuelEvent> listen = e => events.Add(e);
            duel.EventRaised += listen;
            int guard = 0;
            while (run.Phase == RunPhase.Fighting)
            {
                Assert.That(++guard, Is.LessThan(2000), "the fight never ends");
                var step = duel.NextChallenge();
                Assert.That(step, Is.Not.Null);
                steps?.Add(step);
                pilot.Play(step.Challenge);
                duel.Complete();
            }

            duel.EventRaised -= listen;
            return events;
        }

        [Test]
        public void A_perfect_pilot_wins_a_fight_turn_by_turn()
        {
            var run = new Run(new RunSetup(Knight, 5));
            var duel = new Duel(run);
            run.Start();
            Assert.That(duel.Turn, Is.EqualTo(DuelTurn.Enemy));

            var steps = new List<DuelStep>();
            var events = PlayFight(run, duel, new ChallengePilot(PilotSkill.Perfect, new SeededRandom(1)), steps);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EnemyDefeated));
            Assert.That(events.Any(e => e.Kind == DuelEventKind.ComboStarted), Is.True);
            Assert.That(events.Any(e => e.Kind == DuelEventKind.Parried || e.Kind == DuelEventKind.Dodged), Is.True);
            Assert.That(events.Any(e => e.Kind == DuelEventKind.EnemyHit), Is.True);
            Assert.That(events.Last().Kind, Is.EqualTo(DuelEventKind.EnemyDefeated));
            Assert.That(events.Any(e => e.Kind == DuelEventKind.HeroHit), Is.False, "a perfect pilot is never hit");
            Assert.That(steps.First().Kind, Is.EqualTo(DuelStepKind.Attack));
            Assert.That(steps.Any(s => s.IsHeroTurn || s.Kind == DuelStepKind.Stagger), Is.True);
            Assert.That(duel.NextChallenge(), Is.Null, "no step between fights");
        }

        [Test]
        public void A_combo_answered_by_parries_alone_staggers_the_enemy()
        {
            int staggers = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var run = new Run(new RunSetup(Knight, seed));
                var duel = new Duel(run);
                run.Start();
                var answers = new List<DuelEventKind>();
                duel.EventRaised += e =>
                {
                    if (e.Kind == DuelEventKind.ComboStarted) answers.Clear();
                    if (e.Kind == DuelEventKind.Parried || e.Kind == DuelEventKind.Dodged || e.Kind == DuelEventKind.HeroHit) answers.Add(e.Kind);
                    if (e.Kind == DuelEventKind.StaggerStarted)
                    {
                        staggers++;
                        Assert.That(answers.All(a => a == DuelEventKind.Parried), Is.True, "only a fully parried combo staggers");
                    }
                };
                var steps = new List<DuelStep>();
                PlayFight(run, duel, new ChallengePilot(PilotSkill.Perfect, new SeededRandom(seed)), steps);
                Assert.That(steps.Where(s => s.Kind == DuelStepKind.Stagger).All(s => s.Turn == DuelTurn.Stagger), Is.True);
            }

            Assert.That(staggers, Is.GreaterThan(0));
        }

        [Test]
        public void Every_boss_follows_the_catalog_and_changes_phase_with_a_banner()
        {
            var phases = new Dictionary<string, int>();
            var counts = new Dictionary<string, int>();
            var sim = RunSimulator.Simulate(new RunSetup(Knight, 3), PilotSkill.Perfect, BotPolicy.Pushing(15), 3, true, (run, duel) =>
            {
                duel.EventRaised += e =>
                {
                    if (e.Kind != DuelEventKind.PhaseChanged) return;
                    string id = run.Current.Enemy.Definition.Id;
                    phases[id] = phases.TryGetValue(id, out int n) ? n + 1 : 1;
                    Assert.That(e.Amount, Is.EqualTo(run.Current.Phase));
                };
                run.EncounterStarted += e =>
                {
                    if (e.IsBoss) counts[e.Enemy.Definition.Id] = e.PhaseCount;
                };
            });

            Assert.That(sim.Escaped && sim.Floor == 15, Is.True);
            var bosses = sim.Encounters.Where(e => e.IsBoss).ToList();
            Assert.That(bosses.Select(e => e.Encounter.Floor).ToArray(), Is.EqualTo(new[] { 3, 6, 9, 12, 15 }));
            Assert.That(bosses.Select(e => e.EnemyId).ToArray(), Is.EqualTo(new[] { "galio", "hexmother", "colossus", "shade-knight", "first-keeper" }));
            foreach (var boss in bosses)
            {
                int expected = boss.EnemyId == "first-keeper" ? 4 : 3;
                Assert.That(counts[boss.EnemyId], Is.EqualTo(expected), boss.EnemyId);
                Assert.That(phases[boss.EnemyId], Is.EqualTo(expected - 1), boss.EnemyId + " roars at every threshold");
            }
        }

        [Test]
        public void The_ability_takes_the_hero_turn_and_focus_empties_between_fights()
        {
            var run = new Run(new RunSetup(Knight, 9));
            var duel = new Duel(run);
            run.Start();
            var pilot = new ChallengePilot(PilotSkill.Human, new SeededRandom(2));
            bool used = false;
            for (int fights = 0; fights < 40 && !run.IsOver && !used; fights++)
            {
                while (run.Phase == RunPhase.Fighting)
                {
                    if (duel.CanUseAbility)
                    {
                        var outcome = duel.UseAbility();
                        Assert.That(outcome.Events.Any(e => e.Kind == DuelEventKind.AbilityUsed && e.Ability == AbilityId.Bulwark), Is.True);
                        Assert.That(run.Hero.BulwarkBlocks, Is.EqualTo(AbilityTuning.BulwarkBlocks));
                        Assert.That(duel.Turn, Is.EqualTo(DuelTurn.Enemy), "the ability takes the hero's turn");
                        used = true;
                        continue;
                    }

                    pilot.Play(duel.NextChallenge().Challenge);
                    duel.Complete();
                }

                if (run.Phase == RunPhase.EnemyDefeated || run.Phase == RunPhase.RoomCleared) run.NextEncounter();
                else if (run.Phase == RunPhase.EventRoom)
                {
                    run.ResolveRoom(pilot.Play(run.OpenRoom())[0]);
                    run.NextEncounter();
                }
                else if (run.Phase == RunPhase.FloorCleared) run.Descend();
                if (run.Phase == RunPhase.Fighting) Assert.That(run.Hero.Focus, Is.EqualTo(run.Hero.Profile.StartingFocus), "Focus empties between fights");
            }

            Assert.That(used, Is.True);
        }

        [Test]
        public void The_den_tempo_grows_two_percent_per_depth_and_stops_at_one_point_six()
        {
            Assert.That(Run.TempoAt(1), Is.EqualTo(1));
            Assert.That(Run.TempoAt(11), Is.EqualTo(1.2).Within(1e-9));
            Assert.That(Run.TempoAt(31), Is.EqualTo(1.6).Within(1e-9));
            Assert.That(Run.TempoAt(200), Is.EqualTo(1.6).Within(1e-9));
        }
    }

    public sealed class DenRunTests
    {
        private static HeroProfile Knight => SimFamilies.Profile(HeroClassId.Knight);

        private static List<SimulatedRun> Many(int count, Func<ulong, RunSetup> setup, PilotSkill skill, BotPolicy policy) =>
            Enumerable.Range(1, count).Select(i => RunSimulator.Simulate(setup((ulong)i), skill, policy, (ulong)(100 + i), true)).ToList();

        [Test]
        public void Simulated_runs_are_deterministic()
        {
            var a = RunSimulator.Simulate(new RunSetup(Knight, 77), PilotSkill.Human, BotPolicy.Sensible(), 5, true);
            var b = RunSimulator.Simulate(new RunSetup(Knight, 77), PilotSkill.Human, BotPolicy.Sensible(), 5, true);
            Assert.That(b.Floor, Is.EqualTo(a.Floor));
            Assert.That(b.GoldCarried, Is.EqualTo(a.GoldCarried));
            Assert.That(b.Seconds, Is.EqualTo(a.Seconds));
            Assert.That(b.Stats.Parries, Is.EqualTo(a.Stats.Parries));
            Assert.That(b.Encounters.Select(e => e.EnemyId).ToArray(), Is.EqualTo(a.Encounters.Select(e => e.EnemyId).ToArray()));
        }

        [Test]
        public void Floors_draw_their_enemies_from_the_biome_and_elites_take_the_fourth_slot()
        {
            var runs = Many(40, s => new RunSetup(Knight, s), PilotSkill.Perfect, BotPolicy.Pushing(9));
            int elites = 0;
            foreach (var log in runs.SelectMany(r => r.Encounters))
            {
                var e = log.Encounter;
                if (log.IsBoss || e.Enemy.Kind == EnemyKind.Monk || e.Enemy.Kind == EnemyKind.Servant) continue;
                var pool = BiomeCatalog.PoolFor(e.Floor).Select(p => p.EnemyId).ToList();
                Assert.That(pool.Contains(log.EnemyId), Is.True, $"{log.EnemyId} on floor {e.Floor}");
                if (log.IsElite)
                {
                    elites++;
                    Assert.That(e.Floor, Is.GreaterThanOrEqualTo(EliteRules.FirstFloor));
                    Assert.That(e.Slot, Is.EqualTo(FourthSlot.Slot));
                    Assert.That(e.GoldMultiplier, Is.EqualTo(EliteRules.GoldScale));
                    Assert.That(log.EnemyId, Is.Not.EqualTo("gold-rat"));
                }
            }

            Assert.That(elites, Is.GreaterThan(5));
        }

        [Test]
        public void A_fallen_ancestor_haunts_the_fourth_slot_of_the_floor_where_they_fell()
        {
            var ancestor = HeirGenerator.Founder(7, new SeededRandom(7));
            int met = 0, floors = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var setup = new RunSetup(Knight, seed) { ShadesOn = f => f == 2 ? new[] { ancestor } : Array.Empty<Heir>() };
                var sim = RunSimulator.Simulate(setup, PilotSkill.Perfect, BotPolicy.Pushing(2), seed, true);
                floors++;
                foreach (var log in sim.Encounters.Where(e => e.Kind == EnemyKind.FallenKin))
                {
                    met++;
                    Assert.That(log.Encounter.Floor, Is.EqualTo(2));
                    Assert.That(log.Encounter.Slot, Is.EqualTo(FourthSlot.Slot));
                    Assert.That(log.Encounter.IsFallenKin, Is.True);
                    if (log.Won) Assert.That(sim.Stats.ShadesLaidToRest, Has.Member(ancestor.Id));
                }
            }

            Assert.That(met / (double)floors, Is.InRange(0.3, 0.7), "about half the floors");
        }

        [Test]
        public void Event_rooms_take_the_third_slot_and_pay_by_the_table()
        {
            int rooms = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var sim = RunSimulator.Simulate(new RunSetup(Knight, seed), PilotSkill.Perfect, BotPolicy.Pushing(6), seed, false, (run, duel) =>
                {
                    run.RoomResolved += result =>
                    {
                        rooms++;
                        Assert.That(run.Slot, Is.EqualTo(3));
                        Assert.That(Balance.IsBossFloor(run.Floor), Is.False);
                        Assert.That(result.Gold, Is.GreaterThanOrEqualTo(0));
                    };
                });
                Assert.That(sim.Stats.MinigamesPlayed.Count, Is.GreaterThan(0), "at least one room in six floors");
            }

            Assert.That(rooms, Is.GreaterThan(30));
        }

        [Test]
        public void Room_rewards_follow_the_design_table()
        {
            var perfect = new ChallengeVerdict(StrikeJudgement.Perfect, 0, 1, 1);
            var good = new ChallengeVerdict(StrikeJudgement.Good, 0, 1, 0.5);
            var failed = new ChallengeVerdict(StrikeJudgement.Late, 1, 1, 0, 2);

            var chest = RoomRewards.For(MinigameId.Lockpick, perfect, 2, 100);
            Assert.That(chest.Gold, Is.EqualTo(80));
            Assert.That(chest.HealthPotions, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.Lockpick, failed, 2, 100).Damage, Is.EqualTo(10), "the chest bites for 10%");
            Assert.That(RoomRewards.For(MinigameId.RuneDoor, perfect, 3, 100).Gold, Is.EqualTo(180));
            Assert.That(RoomRewards.For(MinigameId.RuneDoor, perfect, 3, 100).RagePotions, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.Brew, perfect, 1, 100).HealthPotions, Is.EqualTo(2));
            Assert.That(RoomRewards.For(MinigameId.Brew, good, 1, 100).HealthPotions, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.RatChase, good, 2, 100).Gold, Is.EqualTo(80), "80 x floor x catch fraction");
            Assert.That(RoomRewards.For(MinigameId.Temper, perfect, 1, 100).AttackBonus, Is.EqualTo(6));
            Assert.That(RoomRewards.For(MinigameId.SpikeRun, failed, 1, 100).Damage, Is.EqualTo(16), "8% per hit");
            Assert.That(RoomRewards.For(MinigameId.SkullCups, perfect, 2, 100).Gold, Is.EqualTo(160));
            Assert.That(RoomRewards.For(MinigameId.SkullCups, good, 2, 100).Gold, Is.EqualTo(80), "two rounds pay half");
            Assert.That(RoomRewards.For(MinigameId.SkullCups, failed, 2, 100).Gold, Is.Zero);
            var haul = RoomRewards.For(MinigameId.ChainHaul, perfect, 1, 100);
            Assert.That(haul.AttackBonus, Is.EqualTo(3));
            Assert.That(haul.HealthPotions, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.ChainHaul, good, 1, 100).AttackBonus, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.ChainHaul, good, 1, 100).HealthPotions, Is.Zero, "a slipped chain brings up no potion");
            Assert.That(RoomRewards.For(MinigameId.ChainHaul, failed, 1, 100).AttackBonus, Is.Zero);
            var gallery = RoomRewards.For(MinigameId.DartHall, perfect, 3, 100);
            Assert.That(gallery.Gold, Is.EqualTo(150));
            Assert.That(gallery.RagePotions, Is.EqualTo(1));
            Assert.That(RoomRewards.For(MinigameId.DartHall, good, 3, 100).RagePotions, Is.Zero);
            Assert.That(RoomRewards.For(MinigameId.DartHall, good, 3, 100).Damage, Is.Zero, "a Good gallery shrugs its hits off");
            Assert.That(RoomRewards.For(MinigameId.DartHall, failed, 3, 100).Damage, Is.EqualTo(8), "4% per dart");
        }

        [Test]
        public void Boss_rush_fights_the_four_bosses_and_ends_escaped()
        {
            var sim = RunSimulator.Simulate(new RunSetup(Knight, 4, GameModeId.BossRush), PilotSkill.Perfect, BotPolicy.Pushing(), 4, true);
            Assert.That(sim.Outcome, Is.EqualTo(RunOutcome.Escaped));
            Assert.That(sim.Encounters.Select(e => e.EnemyId).ToArray(), Is.EqualTo(new[] { "galio", "hexmother", "colossus", "shade-knight" }));
            Assert.That(sim.Encounters.Select(e => e.Encounter.Floor).ToArray(), Is.EqualTo(new[] { 3, 6, 9, 12 }));
        }

        [Test]
        public void Classic_keeps_the_first_edition_shape()
        {
            var patterns = new HashSet<PatternId>();
            var sim = RunSimulator.Simulate(new RunSetup(Knight, 6, GameModeId.Classic), PilotSkill.Perfect, BotPolicy.Pushing(3), 6, true,
                (run, duel) => duel.EventRaised += e => { if (e.Pattern.HasValue) patterns.Add(e.Pattern.Value); });
            Assert.That(sim.Escaped, Is.True);
            Assert.That(sim.Stats.MinigamesPlayed.Count, Is.EqualTo(0), "no event rooms");
            Assert.That(patterns.All(p => p == PatternId.Strike || p == PatternId.Heavy), Is.True, string.Join(",", patterns));
            Assert.That(sim.Encounters.Last().EnemyId, Is.EqualTo("galio"));
            Assert.That(sim.Encounters.Where(e => !e.IsBoss && e.Kind != EnemyKind.Monk && e.Kind != EnemyKind.Servant)
                .All(e => EnemyCatalog.Commons.Any(c => c.Id == e.EnemyId)), Is.True, "only the original roster");
        }

        [Test]
        public void The_gauntlet_is_one_endless_floor()
        {
            var sim = RunSimulator.Simulate(new RunSetup(Knight, 8, GameModeId.Gauntlet), PilotSkill.Novice, BotPolicy.Greedy(), 8, true);
            Assert.That(sim.Outcome, Is.EqualTo(RunOutcome.Fallen));
            Assert.That(sim.Floor, Is.EqualTo(1));
            Assert.That(sim.Stats.Kills, Is.GreaterThan(0));
        }

        [Test]
        public void The_daily_den_is_the_same_for_everyone_on_a_day()
        {
            var a = RunSetup.ForDaily(Progression.NewGame(new SeededRandom(1)), 2026, 12, 8);
            var b = RunSetup.ForDaily(Progression.NewGame(new SeededRandom(2)), 2026, 12, 8);
            Assert.That(b.Seed, Is.EqualTo(a.Seed));
            Assert.That(b.Profile.Class, Is.EqualTo(a.Profile.Class));
            Assert.That(b.DailyDate, Is.EqualTo(20261208));
            var first = RunSimulator.Simulate(a, PilotSkill.Human, BotPolicy.Sensible(), 1);
            var second = RunSimulator.Simulate(b, PilotSkill.Human, BotPolicy.Sensible(), 1);
            Assert.That(second.Floor, Is.EqualTo(first.Floor));
            Assert.That(second.GoldCarried, Is.EqualTo(first.GoldCarried));
            Assert.That(first.Report.DailyDate, Is.EqualTo(20261208));
        }

        [Test]
        public void A_run_report_records_into_the_family_end_to_end()
        {
            var progression = Progression.NewGame(new SeededRandom(3));
            var setup = RunSetup.ForFamily(progression, GameModeId.Bloodline, 11);
            var sim = RunSimulator.Simulate(setup, PilotSkill.Perfect, BotPolicy.Pushing(3), 11);
            Assert.That(sim.Escaped && sim.Beat(BossId.Galio), Is.True);

            var summary = progression.Record(sim.Report);
            Assert.That(summary.GoldBanked, Is.EqualTo(sim.GoldCarried));
            Assert.That(progression.Wallet, Is.EqualTo(sim.GoldCarried + summary.FeatGold + summary.ShadeGold));
            Assert.That(summary.NewHeirlooms, Has.Member(HeirloomId.Gatekey));
            Assert.That(progression.NeedsHeir, Is.True);
            Assert.That(progression.Runs, Is.EqualTo(1));
            Assert.That(progression.DeepestFloor, Is.EqualTo(3));
        }

        [Test]
        public void A_family_plays_on_and_spends_its_gold_on_the_manor()
        {
            var family = FamilySimulator.Play(5, PilotSkill.Human, BotPolicy.Sensible(), 25);
            Assert.That(family.Runs.Count, Is.EqualTo(25));
            Assert.That(family.Runs.Last().ManorSpent, Is.GreaterThan(0));
            Assert.That(family.Progression.Runs, Is.EqualTo(25));
            for (int i = 1; i < family.Runs.Count; i++)
            {
                Assert.That(family.Runs[i].ManorSpent, Is.GreaterThanOrEqualTo(family.Runs[i - 1].ManorSpent));
                Assert.That(family.Runs[i].TotalSeconds, Is.GreaterThan(family.Runs[i - 1].TotalSeconds));
            }
        }

        [Test]
        public void The_first_edition_run_and_pilots_still_play()
        {
            var result = RunSimulator.Play(1, TimingPilot.Perfect(), new SensiblePolicy(targetFloor: 3));
            Assert.That(result.Outcome, Is.EqualTo(RunOutcome.Escaped));
            Assert.That(result.BossesDefeated, Is.EqualTo(1));
        }
    }
}
