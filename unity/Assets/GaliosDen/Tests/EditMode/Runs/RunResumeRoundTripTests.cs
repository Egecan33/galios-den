using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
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
    /// A game that is closed at every single safe point: two copies of one
    /// grown family play the same descent, one without a stop, one saved and
    /// opened again (through a copy as JsonUtility would make it) before every
    /// room, at every gate and on every stair. Both must stand in the same
    /// place each time, and the family must come out of both the same.
    /// <see cref="RunSnapshotTests"/> continues few runs from every point; this
    /// one crosses many: all modes, classes, genes, pact conditions and events.
    /// </summary>
    public sealed class RunResumeRoundTripTests
    {
        private const int SeedsPerMode = 20;

        private static readonly GameModeId[] Modes =
        {
            GameModeId.Bloodline, GameModeId.DailyDen, GameModeId.BossRush, GameModeId.Gauntlet, GameModeId.Classic,
        };

        private sealed class Player
        {
            public Progression Family;
            public Run Run;
            public Duel Duel;
            public SeededRandom Dice;
            public ChallengePilot Pilot;
            public bool GatekeyUsed;
            public readonly List<string> Diary = new List<string>();

            /// <summary>Close the game at each safe point and open it again.</summary>
            public bool Closes;
            public int Closed;
        }

        private sealed class Tally
        {
            public int Closed;
            public int Runs;
            public int Shades;
            public int Bodies;
            public readonly HashSet<GeneId> Genes = new HashSet<GeneId>();
            public readonly HashSet<HeroClassId> Classes = new HashSet<HeroClassId>();
            public readonly HashSet<PactConditionId> Pact = new HashSet<PactConditionId>();
            public readonly HashSet<DenEventId> Events = new HashSet<DenEventId>();
        }

        [Test]
        public void A_game_closed_at_every_safe_point_plays_the_same_descent()
        {
            var house = DevHouse.Build().ToSaveData();
            var tally = new Tally();
            var problems = new List<string>();
            for (int m = 0; m < Modes.Length; m++)
            {
                for (int i = 0; i < SeedsPerMode; i++) Compare(house, Modes[m], m * SeedsPerMode + i, tally, problems);
            }

            TestContext.WriteLine($"{tally.Runs} runs closed {tally.Closed} times; {tally.Genes.Count} genes, {tally.Classes.Count} classes, {tally.Pact.Count} conditions, {tally.Events.Count} events, {tally.Shades} shades, {tally.Bodies} bodies");
            Assert.That(problems, Is.Empty, string.Join("\n", problems.Take(12)));
            Assert.That(tally.Closed, Is.GreaterThan(1000));
            Assert.That(tally.Genes.Count, Is.EqualTo(GeneCatalog.All.Count), "every gene goes down once");
            Assert.That(tally.Classes.Count, Is.EqualTo(HeroClassCatalog.All.Count), "every class goes down once");
            Assert.That(tally.Pact.Count, Is.EqualTo(PactCatalog.Count), "every condition is sworn once");
            Assert.That(tally.Events.Count, Is.EqualTo(Enum.GetValues(typeof(DenEventId)).Length), "every den event is met once");
            Assert.That(tally.Bodies, Is.GreaterThan(5), "bodies give their gear back");
        }

        private static void Compare(SaveData house, GameModeId mode, int index, Tally tally, List<string> problems)
        {
            var save = JsonCopy(house);
            Dress(save, index);
            var straight = Sit(save, mode, index, closes: false);
            var closing = Sit(save, mode, index, closes: true);
            string name = $"{mode} #{index} ({straight.Run.Profile.Class}, {string.Join("+", straight.Family.Bloodline.Current.Genes)}, {straight.Run.Pact})";
            Play(straight, index, tally);
            Play(closing, index, null);

            tally.Runs++;
            tally.Closed += closing.Closed;
            tally.Shades += straight.Run.Stats.ShadesLaidToRest.Count;
            tally.Bodies += straight.Run.Stats.GearRecoveries.Count;
            foreach (var gene in straight.Family.Bloodline.Current.Genes) tally.Genes.Add(gene);
            tally.Classes.Add(straight.Run.Profile.Class);
            foreach (var id in straight.Run.Pact.Sworn) tally.Pact.Add(id);

            for (int i = 0; i < Math.Max(straight.Diary.Count, closing.Diary.Count); i++)
            {
                string a = i < straight.Diary.Count ? straight.Diary[i] : "(over)";
                string b = i < closing.Diary.Count ? closing.Diary[i] : "(over)";
                if (a == b) continue;
                problems.Add($"{name}: step {i}: {Difference(a, b)}");
                return;
            }

            // The family takes both reports the same way: gold, gear, feats, codex, deeds, boards.
            var report = closing.Run.Report;
            Assert.That(report.Resumes, Is.EqualTo(closing.Closed), name);
            report.Resumes = 0;
            string first = Dump(straight.Family.Record(straight.Run.Report)) + Dump(straight.Family.ToSaveData());
            string second = Dump(closing.Family.Record(report)) + Dump(closing.Family.ToSaveData());
            if (first != second) problems.Add($"{name}: the family differs: {Difference(first, second)}");
        }

        /// <summary>Gives the current heir a class and genes of the case, so that all of them go down once.</summary>
        private static void Dress(SaveData save, int index)
        {
            var heir = save.bloodline.heirs.Single(h => h.id == save.bloodline.currentId);
            heir.heroClass = HeroClassCatalog.All[index % HeroClassCatalog.All.Count].Id.ToString();
            var genes = new List<GeneId>();
            for (int i = 0; genes.Count < 3; i += 7)
            {
                var gene = GeneCatalog.All[(index + i) % GeneCatalog.All.Count];
                if (!genes.Contains(gene.Id) && !genes.Any(g => gene.Excludes.Contains(g))) genes.Add(gene.Id);
            }

            heir.genes = genes.ConvertAll(g => g.ToString());
            heir.inheritedGenes = new List<string>();
            heir.trueBred = new List<string>();

            // Every shade that still walks lies there with gear on, some of it worn, levelled or shiny.
            foreach (var fallen in save.bloodline.heirs.Where(h => h.fate == HeirFate.Fell.ToString() && string.IsNullOrEmpty(h.laidToRestBy)))
            {
                if (save.gear.bodies.Any(b => b.heirId == fallen.id)) continue;
                var body = new GearBodyRecord { heirId = fallen.id, floor = Math.Max(1, fallen.fateFloor) };
                body.items.Add(new GearItemRecord { baseId = "bone-handled-axe", rarity = "Rare", level = 2, worn = 7 });
                body.items.Add(new GearItemRecord { baseId = "gravemoss-mail", rarity = "Epic", shiny = true });
                body.items.Add(new GearItemRecord { baseId = "apothecarys-locket", rarity = "Uncommon", level = 1 });
                save.gear.bodies.Add(body);
            }
        }

        private static Player Sit(SaveData save, GameModeId mode, int index, bool closes)
        {
            var family = new Progression(JsonCopy(save)) { Clock = FixedClock.On(2026, 12, 9) };
            family.PlaytestPact = SwornBy(index);
            RunSetup setup;
            if (mode == GameModeId.DailyDen)
            {
                setup = RunSetup.ForDaily(family, 2026, 1 + index % 12, 1 + index % 28);
            }
            else
            {
                int start = ModeCatalog.RulesFor(mode).UsesMapRoom ? family.StartFloors[index % family.StartFloors.Count] : 1;
                setup = RunSetup.ForFamily(family, mode, (ulong)(7919 * (index + 1)), start);
            }

            var dice = new SeededRandom((ulong)(977 * index + 5));
            var run = new Run(setup);
            var player = new Player { Family = family, Run = run, Duel = new Duel(run), Dice = dice, Closes = closes };
            player.Pilot = new ChallengePilot(Skill(run, index), dice);
            if (mode == GameModeId.Bloodline)
            {
                var events = (DenEventId[])Enum.GetValues(typeof(DenEventId));
                run.ForceEvent(events[index % events.Length]);
            }

            return player;
        }

        /// <summary>A perfect hand never falls in the endless hall, so the Gauntlet is always played by a human one.</summary>
        private static PilotSkill Skill(Run run, int index) => run.Rules.Endless || index % 3 == 0 ? PilotSkill.Human : PilotSkill.Perfect;

        private static BotPolicy Policy(int index) => index % 4 == 0 ? BotPolicy.Sensible() : BotPolicy.Pushing(4 + index % 9);

        /// <summary>Every third run is free of a pact; the others swear three conditions each, in turn.</summary>
        private static Pact SwornBy(int index)
        {
            var pact = new Pact();
            if (index % 3 == 0) return pact;
            for (int i = 0; i < 3; i++)
            {
                var condition = PactCatalog.All[(index + i * 5) % PactCatalog.Count];
                pact = pact.With(condition.Id, 1 + index % condition.MaxRank);
            }

            return pact;
        }

        private static void Play(Player p, int index, Tally tally)
        {
            var policy = Policy(index);
            var skill = Skill(p.Run, index);
            var choices = new SeededRandom((ulong)index + 1);
            Close(p, RunPending.Start);
            p.Run.Start();
            int guard = 0;
            while (!p.Run.IsOver)
            {
                Assert.That(++guard, Is.LessThan(400000), "the run never ended");
                var run = p.Run;
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        if (RunSimulator.Decide(run, p.Duel, policy, ref p.GatekeyUsed)) continue;
                        p.Pilot.Play(p.Duel.NextChallenge().Challenge);
                        p.Duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        run.ResolveRoom(p.Pilot.Play(run.OpenRoom())[0]);
                        break;
                    case RunPhase.EnemyDefeated:
                    case RunPhase.RoomCleared:
                        Close(p, RunPending.None);
                        p.Run.NextEncounter();
                        break;
                    case RunPhase.Crossroads:
                        tally?.Events.Add(run.CurrentEvent.Id);
                        var open = Enumerable.Range(0, run.CurrentEvent.Options.Count).Where(o => run.CurrentEvent.Options[o].Available).ToList();
                        run.Choose(open.Count > 0 && index % 2 == 0 ? open[choices.Range(0, open.Count - 1)] : DenEventBot.Choose(run, skill, policy));
                        break;
                    case RunPhase.FloorCleared:
                        Close(p, RunPending.None);
                        RunSimulator.TopUp(p.Run, policy);
                        if (RunSimulator.LeavesAtGate(p.Run, policy))
                        {
                            p.Run.Escape();
                        }
                        else
                        {
                            Close(p, RunPending.Descend);
                            p.Run.Descend();
                        }

                        break;
                    default:
                        Assert.Fail("unexpected phase " + run.Phase);
                        break;
                }
            }

            Note(p, RunPending.None);
            var end = p.Run.Report;
            p.Diary.Add($"{end.Outcome}|{end.Floor}|{end.GoldCarried}|{end.KillerName}|{end.GateToll}|{end.Mode}|{end.DailyDate}|{end.Pact}|{Dump(end.Stats)}");
        }

        private static void Close(Player p, RunPending pending)
        {
            Note(p, pending);
            if (!p.Closes) return;
            var saved = JsonCopy(p.Run.Snapshot(pending));
            p.Run = Run.Resume(RunSetup.Resume(p.Family, saved), saved);
            p.Duel = new Duel(p.Run);
            p.Closed++;
        }

        private static void Note(Player p, RunPending pending)
        {
            var now = p.Run.Snapshot(pending);
            now.resumes = 0;

            // The legacy flag and the shape of empty text are the store's business, not the run's.
            p.Diary.Add($"hand {p.Dice.State} " + Dump(JsonCopy(now)));
        }

        [Test]
        public void Every_count_of_a_descent_is_written_down()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            var run = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, 9));
            int n = 3;
            var numbers = typeof(RunStats).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && (p.PropertyType == typeof(int) || p.PropertyType == typeof(double))).ToList();
            Assert.That(numbers.Count, Is.GreaterThan(15));
            foreach (var number in numbers) number.SetValue(run.Stats, Convert.ChangeType(n++, number.PropertyType, CultureInfo.InvariantCulture));

            var saved = JsonCopy(run.Snapshot(RunPending.Start));
            var again = Run.Resume(RunSetup.Resume(family, saved), saved);
            foreach (var number in numbers)
            {
                Assert.That(number.GetValue(again.Stats), Is.EqualTo(number.GetValue(run.Stats)), number.Name + " is forgotten when the descent is continued");
            }
        }

        // ---------- Helpers ----------

        /// <summary>A copy as JsonUtility's round trip leaves it: null text comes back empty, a null record as an empty one.</summary>
        private static T JsonCopy<T>(T value) => (T)CopyOf(value, typeof(T));

        private static object CopyOf(object value, Type type)
        {
            if (type == typeof(string)) return value ?? string.Empty;
            if (type.IsPrimitive || type.IsEnum) return value;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var item = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(type);
                if (value == null) return list;
                foreach (var element in (IList)value) list.Add(CopyOf(element, item));
                return list;
            }

            var copy = Activator.CreateInstance(type);
            if (value == null) return copy;
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsInitOnly || field.IsLiteral) continue;
                field.SetValue(copy, CopyOf(field.GetValue(value), field.FieldType));
            }

            return copy;
        }

        private static string Difference(string a, string b)
        {
            int at = 0;
            while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
            int from = Math.Max(0, at - 60);
            return $"...{a.Substring(from, Math.Min(110, a.Length - from))} | against | {b.Substring(Math.Min(from, b.Length), Math.Min(110, b.Length - Math.Min(from, b.Length)))}";
        }

        private static string Dump(object value)
        {
            var text = new StringBuilder();
            Dump(value, text, 0);
            return text.ToString();
        }

        /// <summary>Public fields and properties, nested, as text.</summary>
        private static void Dump(object value, StringBuilder text, int depth)
        {
            if (value == null)
            {
                text.Append("null");
                return;
            }

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string || value is decimal)
            {
                text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            if (value is Pact)
            {
                text.Append(value);
                return;
            }

            if (value is Heir heir)
            {
                text.Append(heir.Id).Append(' ').Append(heir.Title);
                return;
            }

            if (value is IEnumerable list)
            {
                text.Append('[');
                foreach (var element in list)
                {
                    Dump(element, text, depth + 1);
                    text.Append(',');
                }

                text.Append(']');
                return;
            }

            if (depth > 6) return;
            text.Append('{');
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                text.Append(field.Name).Append('=');
                Dump(field.GetValue(value), text, depth + 1);
                text.Append(';');
            }

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || !property.CanRead) continue;
                text.Append(property.Name).Append('=');
                Dump(property.GetValue(value), text, depth + 1);
                text.Append(';');
            }

            text.Append('}');
        }
    }
}
