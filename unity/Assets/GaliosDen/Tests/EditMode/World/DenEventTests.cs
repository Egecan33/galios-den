using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The den events as data, and the schedule that deals them: which floors, in what order, on whose dice.</summary>
    public sealed class DenEventTests
    {
        private static IEnumerable<DenEventId> Ids => (DenEventId[])Enum.GetValues(typeof(DenEventId));

        [Test]
        public void There_are_ten_events_in_enum_order_with_short_texts()
        {
            Assert.That(DenEventCatalog.All.Count, Is.EqualTo(10));
            Assert.That(DenEventCatalog.All.Select(e => e.Title).Distinct().Count(), Is.EqualTo(10));
            foreach (var id in Ids)
            {
                var info = DenEventCatalog.Get(id);
                Assert.That(info.Id, Is.EqualTo(id));
                Assert.That(info.Title, Does.StartWith("The ").Or.StartWith("A "));
                Assert.That(info.Story.Count, Is.InRange(2, 3), id.ToString());
                foreach (var line in info.Story.Where(l => !l.StartsWith("{"))) Assert.That(line.Length, Is.InRange(8, 64), line);
                Assert.That(info.Choices.Count, Is.InRange(2, 3), id.ToString());
                Assert.That(info.Choices.Select(c => c.Label).Distinct().Count(), Is.EqualTo(info.Choices.Count));
                foreach (var choice in info.Choices)
                {
                    Assert.That(choice.Label.Length, Is.InRange(3, 22), choice.Label);
                    Assert.That(choice.WonText, Is.Not.Empty, choice.Label);
                    if (choice.IsRisky)
                    {
                        Assert.That(choice.Odds, Is.InRange(1, 99), choice.Label);
                        Assert.That(choice.LostText, Is.Not.Empty, choice.Label);
                    }
                    else
                    {
                        Assert.That(choice.Odds, Is.EqualTo(100));
                        Assert.That(choice.Lose, Is.Empty, "only odds can lose");
                    }
                }
            }
        }

        [Test]
        public void Every_event_has_a_choice_that_costs_nothing_up_front()
        {
            foreach (var info in DenEventCatalog.All) Assert.That(info.Choices.Any(c => c.Cost.Count == 0), Is.True, info.Title);
        }

        [Test]
        public void Codex_keys_tell_the_event_from_its_choices()
        {
            Assert.That(DenEventCatalog.Key(DenEventId.ShutGate), Is.EqualTo("event:ShutGate"));
            Assert.That(DenEventCatalog.Key(DenEventId.TitheBowl, 2), Is.EqualTo("event:TitheBowl:2"));
            var keys = Ids.SelectMany(id => new[] { DenEventCatalog.Key(id) }.Concat(DenEventCatalog.Get(id).Choices.Select((c, i) => DenEventCatalog.Key(id, i)))).ToList();
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Count));
        }

        // ---------- The schedule ----------

        private static List<DenEventId?> Plan(ulong seed, int floors, bool enabled = true, double scale = 1, bool escape = true)
        {
            var schedule = new DenEventSchedule(enabled, scale, seed);
            var plan = new List<DenEventId?>();
            for (int floor = 1; floor <= floors; floor++) plan.Add(schedule.Plan(floor, Balance.IsBossFloor(floor), escape));
            return plan;
        }

        [Test]
        public void The_same_seed_deals_the_same_events_and_another_seed_others()
        {
            Assert.That(Plan(41, 15), Is.EqualTo(Plan(41, 15)));
            Assert.That(Enumerable.Range(1, 20).Select(s => string.Join(",", Plan((ulong)s, 12))).Distinct().Count(), Is.GreaterThan(15));
        }

        [Test]
        public void Floor_one_has_none_and_no_two_floors_in_a_row_go_without()
        {
            int with = 0, floors = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var plan = Plan(seed, 12);
                Assert.That(plan[0], Is.Null);
                for (int i = DenEventTuning.FirstFloor - 1; i < plan.Count; i++)
                {
                    floors++;
                    if (plan[i].HasValue) with++;
                    else if (i >= DenEventTuning.FirstFloor) Assert.That(plan[i - 1].HasValue, Is.True, $"seed {seed}: floors {i} and {i + 1} both empty");
                }
            }

            // Half the floors roll one, and a floor after an empty one always has one: two in three in the long run.
            Assert.That(with / (double)floors, Is.EqualTo(2 / 3.0).Within(0.04));
        }

        [Test]
        public void No_event_repeats_until_all_have_come_and_the_Ledger_comes_once()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var dealt = Plan(seed, 40).Where(e => e.HasValue).Select(e => e.Value).ToList();
                Assert.That(dealt.Count(e => e == DenEventId.OpenLedger), Is.LessThanOrEqualTo(1));
                var round = new HashSet<DenEventId>();
                foreach (var id in dealt)
                {
                    if (!round.Add(id))
                    {
                        // A repeat means the round was over: nothing that could still be dealt was left out.
                        Assert.That(round.Count, Is.GreaterThanOrEqualTo(8), $"seed {seed}: {id} came back early");
                        round.Clear();
                        round.Add(id);
                    }
                }
            }
        }

        [Test]
        public void No_event_comes_twice_in_a_row_not_even_when_they_come_round_again()
        {
            for (ulong seed = 1; seed <= 400; seed++)
            {
                DenEventId? last = null;
                foreach (var dealt in Plan(seed, 60).Where(e => e.HasValue))
                {
                    Assert.That(dealt, Is.Not.EqualTo(last), $"seed {seed}: {dealt} was dealt twice in a row");
                    last = dealt;
                }
            }
        }

        [Test]
        public void The_Shut_Gate_keeps_off_boss_floors_and_out_of_modes_without_an_escape()
        {
            for (ulong seed = 1; seed <= 150; seed++)
            {
                var plan = Plan(seed, 15);
                for (int i = 0; i < plan.Count; i++)
                {
                    if (plan[i] == DenEventId.ShutGate) Assert.That(Balance.IsBossFloor(i + 1), Is.False);
                }

                Assert.That(Plan(seed, 15, true, 1, false), Has.No.Member((DenEventId?)DenEventId.ShutGate));
            }
        }

        [Test]
        public void An_event_is_three_times_as_likely_at_home()
        {
            // Floor 2 is the Crypt: its two events have weight 3 each among ten.
            var first = Enumerable.Range(1, 3000).Select(s => Plan((ulong)s, 2)[1]).Where(e => e.HasValue).Select(e => e.Value).ToList();
            double home = first.Count(e => DenEventCatalog.Get(e).Home == BiomeId.Crypt) / (double)first.Count;
            int total = DenEventCatalog.All.Sum(e => e.WeightOn(2));
            Assert.That(total, Is.EqualTo(8 + 2 * DenEventTuning.HomeWeight));
            Assert.That(home, Is.EqualTo(2.0 * DenEventTuning.HomeWeight / total).Within(0.04));
            Assert.That(DenEventCatalog.Get(DenEventId.QuenchingTrough).WeightOn(8), Is.EqualTo(DenEventTuning.HomeWeight));
            Assert.That(DenEventCatalog.Get(DenEventId.QuenchingTrough).WeightOn(2), Is.EqualTo(1));
        }

        [Test]
        public void A_schedule_that_is_off_deals_nothing_and_a_Collector_meets_one_on_every_floor()
        {
            Assert.That(Plan(9, 15, false), Is.All.Null);
            var collector = Plan(9, 15, true, 2);
            Assert.That(collector.Skip(DenEventTuning.FirstFloor - 1), Is.All.Not.Null);
        }
    }
}
