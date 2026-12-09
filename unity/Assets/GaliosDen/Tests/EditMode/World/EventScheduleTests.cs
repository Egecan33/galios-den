using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class EventScheduleTests
    {
        private static List<FloorPlan> Plans(int runs, int floors, ulong seed = 1, bool enabled = true)
        {
            var random = new SeededRandom(seed);
            var plans = new List<FloorPlan>();
            for (int run = 0; run < runs; run++)
            {
                var schedule = new EventSchedule(enabled);
                for (int floor = 1; floor <= floors; floor++) plans.Add(schedule.Plan(floor, random));
            }

            return plans;
        }

        [Test]
        public void Boss_floors_never_hold_an_event()
        {
            var plans = Plans(200, 15);
            Assert.That(plans.Where(p => Balance.IsBossFloor(p.Floor)).All(p => !p.HasEvent && p.IsBossFloor), Is.True);
        }

        [Test]
        public void Two_floors_in_a_row_never_pass_without_an_event()
        {
            var random = new SeededRandom(5);
            for (int run = 0; run < 500; run++)
            {
                var schedule = new EventSchedule();
                bool previous = true;
                for (int floor = 1; floor <= 20; floor++)
                {
                    var plan = schedule.Plan(floor, random);
                    if (plan.IsBossFloor) continue;
                    Assert.That(previous || plan.HasEvent, Is.True, $"floor {floor}");
                    previous = plan.HasEvent;
                }
            }
        }

        [Test]
        public void An_unforced_floor_rolls_an_event_45_percent_of_the_time()
        {
            var random = new SeededRandom(9);
            int rolled = 0, events = 0, all = 0, allEvents = 0;
            for (int run = 0; run < 3000; run++)
            {
                var schedule = new EventSchedule();
                bool previous = true;
                for (int floor = 1; floor <= 20; floor++)
                {
                    var plan = schedule.Plan(floor, random);
                    if (plan.IsBossFloor) continue;
                    all++;
                    if (plan.HasEvent) allEvents++;
                    if (previous)
                    {
                        rolled++;
                        if (plan.HasEvent) events++;
                    }

                    previous = plan.HasEvent;
                }
            }

            Assert.That(events / (double)rolled, Is.EqualTo(0.45).Within(0.01));
            Assert.That(allEvents / (double)all, Is.EqualTo(1 / 1.55).Within(0.01), "the forced rule lifts the long-run share to about 64.5%");
        }

        [Test]
        public void The_event_takes_the_third_slot()
        {
            var plan = new FloorPlan(2, MinigameId.Brew);
            Assert.That(plan.IsEventSlot(3), Is.True);
            Assert.That(plan.IsEventSlot(2), Is.False);
            Assert.That(new FloorPlan(2, null).IsEventSlot(3), Is.False);
            Assert.Throws<ArgumentException>(() => new FloorPlan(3, MinigameId.Brew));
        }

        [Test]
        public void A_disabled_schedule_has_no_events()
        {
            Assert.That(Plans(50, 15, enabled: false).Any(p => p.HasEvent), Is.False);
        }

        [TestCase(BiomeId.Crypt, "Lockpick,RatChase,SkullCups")]
        [TestCase(BiomeId.HexLibrary, "RuneDoor,Brew")]
        [TestCase(BiomeId.OssuaryForge, "Temper,SpikeRun,ChainHaul")]
        [TestCase(BiomeId.ShadowCourt, "Lockpick,SpikeRun,DartHall")]
        public void A_biome_favours_its_signature_rooms(BiomeId biome, string rooms)
        {
            var signature = rooms.Split(',').Select(name => (MinigameId)Enum.Parse(typeof(MinigameId), name)).ToArray();
            Assert.That(BiomeCatalog.Get(biome).SignatureRooms, Is.EquivalentTo(signature));
            var random = new SeededRandom(13);
            var counts = new Dictionary<MinigameId, int>();
            const int samples = 30000;
            for (int i = 0; i < samples; i++)
            {
                var room = EventSchedule.PickRoom(biome, random);
                counts[room] = counts.TryGetValue(room, out int n) ? n + 1 : 1;
            }

            // A signature room weighs 3 and every other room 1: with nine rooms, 3/13 against 1/13, or 3/15 against 1/15.
            int count = Enum.GetValues(typeof(MinigameId)).Length;
            double total = signature.Length * EventSchedule.SignatureWeight + (count - signature.Length) * EventSchedule.BaseWeight;
            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId)))
            {
                double expected = (signature.Contains(room) ? EventSchedule.SignatureWeight : EventSchedule.BaseWeight) / total;
                Assert.That(counts[room] / (double)samples, Is.EqualTo(expected).Within(0.012), room.ToString());
            }
        }

        [Test]
        public void The_Deep_picks_rooms_uniformly()
        {
            var random = new SeededRandom(17);
            var picks = Enumerable.Range(0, 30000).Select(_ => EventSchedule.PickRoom(BiomeId.Deep, random)).ToList();
            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId)))
            {
                Assert.That(picks.Count(p => p == room) / 30000.0, Is.EqualTo(1.0 / 9).Within(0.012), room.ToString());
            }
        }

        [Test]
        public void Collector_doubles_the_event_chance_up_to_certain()
        {
            Assert.That(new EventSchedule().Percent, Is.EqualTo(45));
            Assert.That(new EventSchedule(true, 2).Percent, Is.EqualTo(90));
            Assert.That(new EventSchedule(true, 3).Percent, Is.EqualTo(100));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EventSchedule(true, 0));

            var random = new SeededRandom(21);
            int floors = 0, events = 0;
            for (int run = 0; run < 2000; run++)
            {
                var schedule = new EventSchedule(true, 2);
                var plan = schedule.Plan(1, random);
                floors++;
                if (plan.HasEvent) events++;
            }

            Assert.That(events / (double)floors, Is.EqualTo(0.90).Within(0.02));
        }
    }
}
