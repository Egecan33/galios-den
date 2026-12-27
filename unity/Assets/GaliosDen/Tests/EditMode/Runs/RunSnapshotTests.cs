using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Runs
{
    /// <summary>
    /// Continuing a descent (unity/DESIGN.md, "Continuing a descent"): seeded
    /// autopilot runs are saved at every safe point, each snapshot is played on
    /// in a fresh object graph with the same hand, and every one of them must
    /// end exactly where the run that never stopped ended.
    /// </summary>
    public sealed class RunSnapshotTests
    {
        /// <summary>The bot's hand: its dice and whether it spent the Gatekey (what a player would carry in their head).</summary>
        private sealed class Hand
        {
            public SeededRandom Dice;
            public bool GatekeyUsed;
            public ChallengePilot Pilot;

            public static Hand From(ulong state, bool gatekeyUsed, PilotSkill skill)
            {
                var dice = new SeededRandom(state);
                return new Hand { Dice = dice, GatekeyUsed = gatekeyUsed, Pilot = new ChallengePilot(skill, dice) };
            }
        }

        private sealed class SavePoint
        {
            public RunSnapshot Snapshot;
            public string Text;
            public ulong Hand;
            public bool GatekeyUsed;
        }

        private sealed class Case
        {
            public string Name;
            public GameModeId Mode;
            public ulong Seed;
            public PilotSkill Skill;
            public BotPolicy Policy;
            public int Blight;
            public bool Gear;

            /// <summary>Some of every legacy boon: more HP and attack, stronger potions, the Second Wind.</summary>
            public bool Legacy;
            public DenEventId? Forced;

            /// <summary>Takes the first choice of every den event (the Carved Hall's vow, the shade bound with blood) instead of the bot's.</summary>
            public bool FirstChoice;
        }

        private static IEnumerable<Case> Cases()
        {
            yield return new Case { Name = "bloodline, gear and a pact", Mode = GameModeId.Bloodline, Seed = 11, Skill = PilotSkill.Perfect, Policy = BotPolicy.Pushing(7), Blight = 6, Gear = true };
            yield return new Case { Name = "bloodline, human hand", Mode = GameModeId.Bloodline, Seed = 23, Skill = PilotSkill.Human, Policy = BotPolicy.Sensible(), Gear = true };
            yield return new Case { Name = "bloodline, forced Carved Hall", Mode = GameModeId.Bloodline, Seed = 5, Skill = PilotSkill.Human, Policy = BotPolicy.Pushing(5), Forced = DenEventId.CarvedHall, FirstChoice = true };
            yield return new Case { Name = "bloodline, forced Lingering Shade", Mode = GameModeId.Bloodline, Seed = 8, Skill = PilotSkill.Perfect, Policy = BotPolicy.Pushing(5), Forced = DenEventId.LingeringShade, Blight = 3, FirstChoice = true };
            yield return new Case { Name = "daily den", Mode = GameModeId.DailyDen, Seed = 0, Skill = PilotSkill.Human, Policy = BotPolicy.Pushing(6) };
            yield return new Case { Name = "boss rush with a pact", Mode = GameModeId.BossRush, Seed = 31, Skill = PilotSkill.Perfect, Policy = BotPolicy.Sensible(), Blight = 4, Gear = true };
            yield return new Case { Name = "gauntlet", Mode = GameModeId.Gauntlet, Seed = 41, Skill = PilotSkill.Human, Policy = BotPolicy.Sensible() };
            yield return new Case { Name = "classic", Mode = GameModeId.Classic, Seed = 53, Skill = PilotSkill.Human, Policy = BotPolicy.Pushing(6) };
            yield return new Case { Name = "bloodline, gear and the legacy", Mode = GameModeId.Bloodline, Seed = 71, Skill = PilotSkill.Human, Policy = BotPolicy.Pushing(8), Gear = true, Legacy = true };
        }

        private static Progression Family(Case c)
        {
            var family = Progression.NewGame(new SeededRandom(c.Seed + 100));
            if (c.Gear)
            {
                family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Rare, 2));
                family.Receive(GearItem.Create("gravemoss-mail", GearRarity.Uncommon, 1));
                family.Receive(GearItem.Create("apothecarys-locket", GearRarity.Epic));
                family.EquipBest();
            }

            if (c.Legacy)
            {
                foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, (boon.MaxSteps + 1) / 2);
            }

            if (c.Blight > 0) family.PlaytestPact = PactRules.Standard(c.Blight);
            return family;
        }

        private static RunSetup Setup(Progression family, Case c) =>
            c.Mode == GameModeId.DailyDen ? RunSetup.ForDaily(family, 2026, 12, 9) : RunSetup.ForFamily(family, c.Mode, c.Seed);

        /// <summary>
        /// Plays the run on to its end as the simulator's bot does, calling
        /// <paramref name="save"/> at every safe point: before it starts,
        /// after each fight or room or den event, at the gate, and with the
        /// stairs chosen.
        /// </summary>
        private static void Drive(Run run, Duel duel, Hand hand, Case c, Action<RunPending, Hand> save)
        {
            if (run.Phase == RunPhase.NotStarted)
            {
                save?.Invoke(RunPending.Start, hand);
                run.Start();
            }

            int guard = 0;
            while (!run.IsOver)
            {
                Assert.That(++guard, Is.LessThan(400000), "the run never ended");
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        if (RunSimulator.Decide(run, duel, c.Policy, ref hand.GatekeyUsed)) continue;
                        var step = duel.NextChallenge();
                        hand.Pilot.Play(step.Challenge);
                        duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        var verdicts = hand.Pilot.Play(run.OpenRoom());
                        run.ResolveRoom(verdicts[0]);
                        break;
                    case RunPhase.EnemyDefeated:
                    case RunPhase.RoomCleared:
                        save?.Invoke(RunPending.None, hand);
                        run.NextEncounter();
                        break;
                    case RunPhase.Crossroads:
                        int first = run.CurrentEvent.Options.ToList().FindIndex(o => o.Available);
                        run.Choose(c.FirstChoice && first >= 0 ? first : DenEventBot.Choose(run, c.Skill, c.Policy));
                        break;
                    case RunPhase.FloorCleared:
                        save?.Invoke(RunPending.None, hand);
                        RunSimulator.TopUp(run, c.Policy);
                        if (RunSimulator.LeavesAtGate(run, c.Policy))
                        {
                            run.Escape();
                        }
                        else
                        {
                            save?.Invoke(RunPending.Descend, hand);
                            run.Descend();
                        }

                        break;
                    default:
                        Assert.Fail("unexpected phase " + run.Phase);
                        break;
                }
            }
        }

        /// <summary>What a finished run comes to: every saved field (the resume count aside) and the report's ending.</summary>
        private static string Ending(Run run)
        {
            var end = run.Snapshot();
            end.resumes = 0;
            var report = run.Report;
            return Dump(end) + $"|{report.Outcome}|{report.Floor}|{report.GoldCarried}|{report.KillerName}|{report.GateToll}|{report.Mode}|{report.DailyDate}|{report.Pact}";
        }

        [Test]
        public void Every_safe_point_continues_to_the_same_end_as_the_run_that_never_stopped()
        {
            int restores = 0;
            var modes = new HashSet<GameModeId>();
            bool pactSeen = false, gearDropped = false, eventSeen = false, vowSaved = false, shadeSaved = false, descendSaved = false;
            foreach (var c in Cases())
            {
                var family = Family(c);
                var setup = Setup(family, c);
                var run = new Run(setup);
                if (c.Forced.HasValue) run.ForceEvent(c.Forced.Value);
                var duel = new Duel(run);
                var points = new List<SavePoint>();
                Drive(run, duel, Hand.From(c.Seed * 977 + 1, false, c.Skill), c, (pending, hand) =>
                {
                    var snapshot = run.Snapshot(pending);
                    points.Add(new SavePoint { Snapshot = snapshot, Text = Dump(snapshot), Hand = hand.Dice.State, GatekeyUsed = hand.GatekeyUsed });
                    vowSaved |= snapshot.hasVow;
                    shadeSaved |= snapshot.shadeStrikes > 0;
                    descendSaved |= pending == RunPending.Descend;
                });
                string expected = Ending(run);
                Assert.That(points.Count, Is.GreaterThan(3), c.Name + ": too short to test");
                modes.Add(c.Mode);
                pactSeen |= run.Blight > 0;
                gearDropped |= run.Stats.GearFound.Count > 0;
                eventSeen |= run.EventsMet > 0;

                foreach (var point in points)
                {
                    // Nothing the first run did after the save touched the snapshot it wrote.
                    Assert.That(Dump(point.Snapshot), Is.EqualTo(point.Text), c.Name + ": a snapshot changed after it was taken");
                    var again = Continue(family, point, c);
                    Assert.That(again.Report.Resumes, Is.EqualTo(1), c.Name + ": the resume is not counted");
                    Assert.That(Ending(again), Is.EqualTo(expected), $"{c.Name}: continued from floor {point.Snapshot.floor} slot {point.Snapshot.slot} ({point.Snapshot.phase}, {point.Snapshot.pending}) it ended elsewhere");
                    restores++;
                }
            }

            Assert.That(modes.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(pactSeen && gearDropped && eventSeen, Is.True, $"pact {pactSeen}, gear {gearDropped}, events {eventSeen}");
            Assert.That(vowSaved && shadeSaved && descendSaved, Is.True, $"vow {vowSaved}, shade {shadeSaved}, stairs {descendSaved}");
            TestContext.WriteLine($"{restores} restores");
        }

        private static Run Continue(Progression family, SavePoint point, Case c)
        {
            // A fresh graph: the snapshot goes through its own copy, as it would through the store.
            var copy = Clone(point.Snapshot);
            var setup = RunSetup.Resume(family, copy);
            var run = Run.Resume(setup, copy);
            var duel = new Duel(run);
            var hand = Hand.From(point.Hand, point.GatekeyUsed, c.Skill);
            if (copy.PendingAction() == RunPending.Descend) run.Descend();
            Drive(run, duel, hand, c, null);
            return run;
        }

        [Test]
        public void A_twice_continued_run_counts_both_resumes()
        {
            var c = Cases().First();
            var family = Family(c);
            var run = new Run(Setup(family, c));
            var duel = new Duel(run);
            run.Start();
            var hand = Hand.From(3, false, c.Skill);
            while (run.Phase == RunPhase.Fighting)
            {
                hand.Pilot.Play(duel.NextChallenge().Challenge);
                duel.Complete();
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EnemyDefeated));

            var first = Run.Resume(RunSetup.Resume(family, run.Snapshot()), Clone(run.Snapshot()));
            var second = Run.Resume(RunSetup.Resume(family, first.Snapshot()), Clone(first.Snapshot()));
            Assert.That(first.Resumes, Is.EqualTo(1));
            Assert.That(second.Resumes, Is.EqualTo(2));
            Assert.That(second.Snapshot().resumes, Is.EqualTo(2));
        }

        [Test]
        public void The_first_find_and_a_shiny_keep_what_they_are_across_a_continue()
        {
            var c = Cases().First();
            var family = Family(c);
            var run = new Run(Setup(family, c));
            var shiny = GearItem.Create("tallow-dagger", GearRarity.Rare, 0, shiny: true);
            run.Stats.GearFound.Add(GearItem.Create("tallow-dagger", GearRarity.Common));
            run.Stats.GearFound.Add(shiny);
            run.Stats.FirstFind = shiny;

            var saved = run.Snapshot(RunPending.Start);
            var again = Run.Resume(RunSetup.Resume(family, saved), Clone(saved));
            Assert.That(again.Stats.GearFound.Count, Is.EqualTo(2));
            Assert.That(again.Stats.GearFound[1].IsShiny, Is.True, "a shiny found below stays shiny when the descent is continued");
            Assert.That(again.Stats.GearFound[0].IsShiny, Is.False);
            Assert.That(again.Stats.FirstFind, Is.SameAs(again.Stats.GearFound[1]), "the first find is still the one that goes home on a fall");

            var none = new Run(Setup(family, c));
            Assert.That(Run.Resume(RunSetup.Resume(family, none.Snapshot(RunPending.Start)), Clone(none.Snapshot(RunPending.Start))).Stats.FirstFind, Is.Null);
        }

        [Test]
        public void The_hero_is_rebuilt_from_the_snapshot_not_from_the_hall()
        {
            foreach (var c in Cases())
            {
                var family = Family(c);
                var setup = Setup(family, c);
                var run = new Run(setup);
                var snapshot = Clone(run.Snapshot(RunPending.Start));

                // The Hall changes while the heir waits below: the hero in the den does not.
                family.Receive(GearItem.Create("tallow-dagger", GearRarity.Legendary, 5));
                family.EquipBest();
                family.PlaytestPact = PactRules.Standard(20);
                var rebuilt = RunSetup.Resume(family, snapshot).Profile;
                var problems = new List<string>();
                Same("profile", setup.Profile, rebuilt, problems);
                Assert.That(problems, Is.Empty, c.Name);
            }
        }

        [TestCase(GameModeId.Bloodline)]
        [TestCase(GameModeId.BossRush)]
        [TestCase(GameModeId.Gauntlet)]
        [TestCase(GameModeId.Classic)]
        public void A_continued_descent_keeps_the_familys_legacy(GameModeId mode)
        {
            var c = new Case { Name = mode + " with the legacy", Mode = mode, Seed = 61, Skill = PilotSkill.Human, Policy = BotPolicy.Sensible() };
            var plain = Setup(Family(c), c).Profile;
            var family = Family(c);
            foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, boon.MaxSteps);
            var setup = Setup(family, c);
            Assert.That(setup.Profile.MaxHp, Is.EqualTo(plain.MaxHp + 5 * LegacyCatalog.VigorHpPerStep), "the legacy counts in this mode");

            var snapshot = Clone(new Run(setup).Snapshot(RunPending.Start));
            var problems = new List<string>();
            Same("profile", setup.Profile, RunSetup.Resume(family, snapshot).Profile, problems);
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void Boons_bought_while_the_heir_waits_below_do_not_reach_the_den()
        {
            var c = new Case { Name = "bloodline", Mode = GameModeId.Bloodline, Seed = 62, Skill = PilotSkill.Human, Policy = BotPolicy.Sensible() };
            var family = Family(c);
            family.Legacy.Restore(LegacyBoonId.Vigor, 2);
            var setup = Setup(family, c);
            var snapshot = Clone(new Run(setup).Snapshot(RunPending.Start));

            family.Legacy.Restore(LegacyBoonId.Vigor, 5);
            family.Legacy.Restore(LegacyBoonId.SecondWind, 1);
            var problems = new List<string>();
            Same("profile", setup.Profile, RunSetup.Resume(family, snapshot).Profile, problems);
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void A_snapshot_from_before_the_legacy_was_saved_takes_the_familys_book()
        {
            var c = new Case { Name = "bloodline", Mode = GameModeId.Bloodline, Seed = 63, Skill = PilotSkill.Human, Policy = BotPolicy.Sensible() };
            var family = Family(c);
            foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, boon.MaxSteps);
            var setup = Setup(family, c);

            // JsonUtility leaves a class field it finds no JSON for as an empty record, not null.
            foreach (var missing in new[] { new LegacyRecord(), null })
            {
                var old = Clone(new Run(setup).Snapshot(RunPending.Start));
                old.profile.hasLegacy = false;
                old.profile.legacy = missing;
                var problems = new List<string>();
                var resumed = RunSetup.Resume(family, old);
                Same("profile", setup.Profile, resumed.Profile, problems);
                Assert.That(problems, Is.Empty);

                // From here on the hero carries the boons, and the next save writes them down.
                var next = Run.Resume(resumed, old).Snapshot(RunPending.Start);
                Assert.That(next.profile.hasLegacy, Is.True);
                Assert.That(next.profile.legacy.steps, Has.Count.EqualTo(LegacyCatalog.All.Count));
            }
        }

        [Test]
        public void A_snapshot_is_never_taken_or_continued_inside_a_fight()
        {
            var c = Cases().First();
            var family = Family(c);
            var run = new Run(Setup(family, c));
            Assert.That(run.AtSafePoint, Is.True);
            run.Start();
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fighting));
            Assert.That(run.AtSafePoint, Is.False);
            Assert.Throws<InvalidOperationException>(() => run.Snapshot());

            var hand = new Run(Setup(family, c)).Snapshot(RunPending.Start);
            hand.phase = RunPhase.Fighting.ToString();
            Assert.Throws<ArgumentException>(() => Run.Resume(RunSetup.Resume(family, hand), hand));
        }

        [Test]
        public void A_stale_or_unreadable_snapshot_is_refused_with_an_argument_exception()
        {
            var c = Cases().First();
            var family = Family(c);
            var run = new Run(Setup(family, c));
            var good = run.Snapshot(RunPending.Start);

            var cases = new List<(string, Action<RunSnapshot>)>
            {
                ("older version", s => s.version = RunSnapshot.CurrentVersion - 1),
                ("newer version", s => s.version = RunSnapshot.CurrentVersion + 1),
                ("unknown mode", s => s.mode = "Chess"),
                ("a run recorded since", s => s.familyRuns += 1),
                ("another year", s => s.familyYear += 4),
                ("another heir", s => s.profile.heir.id += 1000),
                ("bad seed", s => s.seed = "not hex"),
                ("bad dice", s => s.random = "zz"),
                ("bad gear", s => s.stats.gearFound.Add(new GearItemRecord { baseId = "no-such-thing", rarity = "Rare" })),
                ("bad enum", s => s.stats.patternsMet.Add("Sneeze")),
                ("no hero", s => s.profile = null),
                ("bad number", s => s.stats.seconds = string.Empty),
            };
            foreach (var (name, spoil) in cases)
            {
                var bad = Clone(good);
                spoil(bad);
                Assert.Throws(Is.InstanceOf<ArgumentException>(), () => Run.Resume(RunSetup.Resume(family, bad), bad), name);
            }

            Assert.DoesNotThrow(() => Run.Resume(RunSetup.Resume(family, Clone(good)), Clone(good)));
        }

        [Test]
        public void The_snapshot_is_plain_enough_for_JsonUtility()
        {
            var problems = new List<string>();
            SaveTests.JsonUtilityRules.Check(typeof(RunSnapshot), problems, new HashSet<Type>());
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void A_snapshot_is_small()
        {
            var c = Cases().First();
            var family = Family(c);
            var run = new Run(Setup(family, c));
            var duel = new Duel(run);
            int largest = 0;
            Drive(run, duel, Hand.From(9, false, c.Skill), c, (pending, hand) => largest = Math.Max(largest, Dump(run.Snapshot(pending)).Length));
            // The dump is close to the JSON the store keeps; a few kilobytes, not the family's save.
            Assert.That(largest, Is.LessThan(16000), "snapshot text " + largest);
            TestContext.WriteLine("largest snapshot text: " + largest);
        }

        // ---------- Helpers ----------

        /// <summary>A deep copy through the dump's own reading of the fields: no reference survives.</summary>
        private static RunSnapshot Clone(RunSnapshot snapshot) => (RunSnapshot)CopyOf(snapshot, typeof(RunSnapshot));

        private static object CopyOf(object value, Type type)
        {
            if (value == null) return null;
            if (type.IsPrimitive || type.IsEnum || type == typeof(string)) return value;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var item = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(type);
                foreach (var element in (IList)value) list.Add(CopyOf(element, item));
                return list;
            }

            var copy = Activator.CreateInstance(type);
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) field.SetValue(copy, CopyOf(field.GetValue(value), field.FieldType));
            return copy;
        }

        /// <summary>Every public field, nested, as text: two snapshots with the same dump are the same snapshot.</summary>
        private static string Dump(object value)
        {
            var text = new StringBuilder();
            Dump(value, text);
            return text.ToString();
        }

        private static void Dump(object value, StringBuilder text)
        {
            if (value == null)
            {
                text.Append("null");
                return;
            }

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string)
            {
                text.Append(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
                return;
            }

            if (value is IList list)
            {
                text.Append('[');
                foreach (var element in list)
                {
                    Dump(element, text);
                    text.Append(',');
                }

                text.Append(']');
                return;
            }

            text.Append('{');
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                text.Append(field.Name).Append('=');
                Dump(field.GetValue(value), text);
                text.Append(';');
            }

            text.Append('}');
        }

        /// <summary>Compares every public property, nested through the profile's own types.</summary>
        private static void Same(string path, object a, object b, List<string> problems, int depth = 0)
        {
            if (a == null || b == null)
            {
                if (!(a == null && b == null)) problems.Add(path + ": one is null");
                return;
            }

            var type = a.GetType();
            if (type != b.GetType())
            {
                problems.Add($"{path}: {type.Name} against {b.GetType().Name}");
                return;
            }

            if (type.IsPrimitive || type.IsEnum || a is string || a is decimal)
            {
                if (!Equals(a, b)) problems.Add($"{path}: {a} against {b}");
                return;
            }

            if (a is Pact pa)
            {
                if (pa.ToString() != b.ToString()) problems.Add($"{path}: {pa} against {b}");
                return;
            }

            if (a is IEnumerable ea && !(a is string))
            {
                var la = ea.Cast<object>().ToList();
                var lb = ((IEnumerable)b).Cast<object>().ToList();
                if (la.Count != lb.Count)
                {
                    problems.Add($"{path}: {la.Count} items against {lb.Count}");
                    return;
                }

                for (int i = 0; i < la.Count; i++) Same($"{path}[{i}]", la[i], lb[i], problems, depth + 1);
                return;
            }

            if (depth > 4) return;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0) continue;
                Same(path + "." + property.Name, property.GetValue(a), property.GetValue(b), problems, depth + 1);
            }

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Same(path + "." + field.Name, field.GetValue(a), field.GetValue(b), problems, depth + 1);
            }
        }
    }
}
