using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// How deep a house goes and what stops it: the hero's numbers for a fresh, a half-built and a finished house,
    /// the den's numbers floor by floor, and descents from floor 1 never leaving, at three skills (docs/BALANCE.md,
    /// "Depth and the wall").
    /// </summary>
    public static class DepthReport
    {
        /// <summary>
        /// The average player of the depth targets: halfway between <see cref="PilotSkill.Novice"/> and
        /// <see cref="PilotSkill.Human"/>. Calibrated on the owner's phone descent with the developer house
        /// before the deep-floor pass (it fell on floor 8; this pilot's mean was 9.4 floors with that house).
        /// </summary>
        public static PilotSkill Steady => new PilotSkill(0.0675, 0.105, 5.5);

        /// <summary>The three players of the depth tables: struggling, average and good.</summary>
        public static readonly (string Name, PilotSkill Skill)[] Players =
        {
            ("struggling", PilotSkill.Novice),
            ("average", Steady),
            ("good", PilotSkill.Human),
        };

        /// <summary>The half-built house's legacy: Vigor 3, Edge 3, Brew 2 and Clear Mind 1 (79 of 222 points, no Second Wind).</summary>
        public static LegacyBook HalfLegacy()
        {
            var book = new LegacyBook();
            book.Restore(LegacyBoonId.Vigor, 3);
            book.Restore(LegacyBoonId.Edge, 3);
            book.Restore(LegacyBoonId.Brew, 2);
            book.Restore(LegacyBoonId.ClearMind, 1);
            return book;
        }

        /// <summary>A house of the depth tables: the heir's profile and the run it starts from a seed.</summary>
        public sealed class House
        {
            public House(string name, HeroProfile profile, Func<ulong, RunSetup> setup = null)
            {
                Name = name;
                Profile = profile;
                Setup = setup ?? (seed => new RunSetup(profile, seed) { StartFloor = 1 });
            }

            public string Name { get; }

            public HeroProfile Profile { get; }

            /// <summary>The run from floor 1 for a den seed (the maxed house meets its own fallen kin, as in the game).</summary>
            public Func<ulong, RunSetup> Setup { get; }
        }

        /// <summary>The three houses, each sending a Knight: fresh, half-built (DESIGN's half manor and mid gear) and the developer house (a gene-free cousin).</summary>
        public static IReadOnlyList<House> Houses() => new[]
        {
            new House("fresh", SimFamilies.Profile(HeroClassId.Knight)),
            new House("half", Half()),
            Maxed(),
        };

        /// <summary>
        /// The developer house sending a Knight cousin without genes at full might, through its own family; with
        /// <paramref name="pact"/> sworn and, when <paramref name="allCurses"/>, every curse on. Without genes the
        /// tables measure the house, not a gene draw. <see cref="Opening"/> is the heir the owner meets instead.
        /// </summary>
        public static House Maxed(Pact pact = null, bool allCurses = false)
        {
            var dev = DevHouse.Build();
            if (pact != null) dev.Swear(pact);
            if (allCurses)
            {
                foreach (CurseId curse in Enum.GetValues(typeof(CurseId))) dev.Curses.SetActive(curse, true);
            }

            var knight = dev.Bloodline.SummonPlainCadet(HeroClassId.Knight, new Randomness.SeededRandom(1), dev.Names);
            dev.Bloodline.HoneEveryAdult();
            return Sending(dev, "maxed", knight);
        }

        /// <summary>The developer house sending the heir it opens on with <c>?dev=1</c> (full might, no burdens or quirks).</summary>
        public static House Opening(string language = null)
        {
            var dev = DevHouse.Build(DevHouse.DefaultSeed, language);
            return Sending(dev, "dev opening", dev.Bloodline.Current);
        }

        private static House Sending(Progression dev, string name, Heir heir) =>
            new House(name, dev.BuildProfile(heir, Modes.GameModeId.Bloodline), seed => RunSetup.ForFamily(dev, Modes.GameModeId.Bloodline, seed, 1, heir));

        /// <summary>
        /// Half of the raised Manor: Forge 4 and Infirmary 4 of 8, Apothecary 2 of 4, Training Yard 1 of 3
        /// (DESIGN's older <see cref="SimFamilies.HalfManor"/> is half of the five-level Manor).
        /// </summary>
        public static Manor HalfRaisedManor()
        {
            var manor = new Manor();
            for (int i = 0; i < 4; i++)
            {
                manor.Build(BuildingId.Forge);
                manor.Build(BuildingId.Infirmary);
            }

            manor.Build(BuildingId.Apothecary);
            manor.Build(BuildingId.Apothecary);
            manor.Build(BuildingId.TrainingYard);
            return manor;
        }

        /// <summary>The half-built house: <see cref="HalfRaisedManor"/>, mid gear, the first three heirlooms and <see cref="HalfLegacy"/>.</summary>
        public static HeroProfile Half()
        {
            var profile = SimFamilies.Profile(HeroClassId.Knight, manor: HalfRaisedManor(), gear: SimFamilies.MidGear(), heirlooms: SimFamilies.ThreeHeirlooms);
            HalfLegacy().Apply(profile);
            return profile;
        }

        /// <summary>Descents of <paramref name="house"/> from floor 1 that never leave (den seed 1000 + i, pilot seed 77 + i).</summary>
        public static RunBatch Descents(House house, PilotSkill skill, int runs, bool log = true, BotPolicy policy = null)
        {
            var list = new List<SimulatedRun>(runs);
            for (int i = 0; i < runs; i++) list.Add(RunSimulator.Simulate(house.Setup((ulong)(1000 + i)), skill, policy ?? BotPolicy.Greedy(), (ulong)(77 + i), log));
            return new RunBatch(list);
        }

        public static string Markdown(int runs, int lastFloor = 18)
        {
            var sb = new StringBuilder();
            var houses = Houses();

            sb.AppendLine("### The heir each house sends (Knight)");
            sb.AppendLine();
            sb.AppendLine("| House | Max HP | Attack roll floor 1 | Attack roll floor 15 | Damage dealt x | Damage taken x | Potions | Heal floor 1 / 15 | Focus at start |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var house in houses)
            {
                var p = house.Profile;
                string name = house.Name;
                int d1 = 1, d15 = 75;
                sb.AppendLine($"| {name} | {p.MaxHp} | {Balance.HeroAttackMin(0) + p.AttackBonus}-{Balance.HeroAttackMax(d1, 0) + p.AttackBonus} | " +
                              $"{Balance.HeroAttackMin(0) + p.AttackBonus}-{Balance.HeroAttackMax(d15, 0) + p.AttackBonus} | {p.OutgoingScale:0.00} | {p.IncomingScale:0.00} | " +
                              $"{p.StartingHealthPotions} | {Heal(p, d1)} / {Heal(p, d15)} | {p.StartingFocus} |");
            }

            var batches = new Dictionary<(string, string), RunBatch>();
            foreach (var house in houses)
            {
                foreach (var (player, skill) in Players) batches[(house.Name, player)] = Descents(house, skill, runs);
            }

            sb.AppendLine();
            sb.AppendLine($"### Descents from floor 1, never leaving ({runs} runs a cell)");
            sb.AppendLine();
            sb.AppendLine("| House | Player | Mean floors cleared | Median fall floor | Galio | Hexmother | Colossus | Shade Knight | First Keeper | Top killers |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var h in houses)
            {
                string house = h.Name;
                foreach (var (player, _) in Players)
                {
                    var b = batches[(house, player)];
                    var floors = b.Runs.Select(r => r.Floor).OrderBy(f => f).ToList();
                    string killers = string.Join(", ", b.Runs.Where(r => r.KillerId != null).GroupBy(r => r.KillerId + "@" + r.Floor)
                        .OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Key} {g.Count() * 100 / b.Count}%"));
                    sb.AppendLine($"| {house} | {player} | {b.Mean(r => r.DeepestCleared):0.0} | {floors[floors.Count / 2]} | " +
                                  $"{b.Beats(BossId.Galio):P0} | {b.Beats(BossId.Hexmother):P0} | {b.Beats(BossId.Colossus):P0} | " +
                                  $"{b.Beats(BossId.ShadeKnight):P0} | {b.Beats(BossId.FirstKeeper):P0} | {killers} |");
                }
            }

            foreach (var h in houses)
            {
                string house = h.Name;
                sb.AppendLine();
                sb.AppendLine($"### Floor by floor: {house} house, average player");
                sb.AppendLine();
                sb.AppendLine("| Floor | Reached | Falls here | Common HP | Common fights: exchanges, damage to hero | Hero damage per exchange | Boss HP | Boss fight: exchanges, damage | Boss won | HP at the floor's start | Potions at the floor's start |");
                sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
                var b = batches[(house, "average")];
                var floorStart = FloorStarts(h, PilotSkill.Human, Math.Min(runs, 200));
                for (int floor = 1; floor <= lastFloor; floor++)
                {
                    int reached = b.Runs.Count(r => r.Floor >= floor);
                    if (reached == 0) break;
                    int fell = b.Runs.Count(r => r.Floor == floor && !r.Escaped);
                    var fights = b.Runs.SelectMany(r => r.Encounters).Where(e => e.Encounter.Floor == floor).ToList();
                    var commons = fights.Where(e => !e.IsBoss).ToList();
                    var bosses = fights.Where(e => e.IsBoss).ToList();
                    string Avg(IEnumerable<double> v) => v.Any() ? v.Average().ToString("0") : "-";
                    string Avg1(IEnumerable<double> v) => v.Any() ? v.Average().ToString("0.0") : "-";
                    double perExchange = commons.Where(e => e.Won && e.Exchanges > 0).Select(e => e.Encounter.Enemy.MaxHp / (double)e.Exchanges).DefaultIfEmpty(0).Average();
                    floorStart.TryGetValue(floor, out var start);
                    sb.AppendLine($"| {floor} | {reached * 100 / b.Count}% | {fell * 100 / Math.Max(1, reached)}% | {Avg(commons.Select(e => (double)e.Encounter.Enemy.MaxHp))} | " +
                                  $"{Avg1(commons.Select(e => (double)e.Exchanges))}, {Avg(commons.Select(e => (double)e.DamageToHero))} | {perExchange:0} | " +
                                  $"{Avg(bosses.Select(e => (double)e.Encounter.Enemy.MaxHp))} | {Avg1(bosses.Select(e => (double)e.Exchanges))}, {Avg(bosses.Select(e => (double)e.DamageToHero))} | " +
                                  $"{(bosses.Count > 0 ? (bosses.Count(e => e.Won) * 100 / bosses.Count) + "%" : "-")} | " +
                                  $"{(start.Count > 0 ? (start.Hp / start.Count).ToString("0") + " of " + start.MaxHp : "-")} | {(start.Count > 0 ? (start.Potions / start.Count).ToString("0.0") : "-")} |");
                }
            }

            return sb.ToString();
        }

        private static int Heal(HeroProfile p, int depth) =>
            (int)Math.Round(Balance.HealAmount(depth) * DenBalance.PotionHealScale * p.PotionHealScale);

        private struct Start
        {
            public int Count;
            public double Hp;
            public double Potions;
            public int MaxHp;
        }

        /// <summary>Mean HP and potions held as each floor begins (the first fight of the floor), over seeded runs.</summary>
        private static Dictionary<int, Start> FloorStarts(House house, PilotSkill skill, int runs)
        {
            var starts = new Dictionary<int, Start>();
            for (int i = 0; i < runs; i++)
            {
                var setup = house.Setup((ulong)(1000 + i));
                int seen = 0;
                RunSimulator.Simulate(setup, skill, BotPolicy.Greedy(), (ulong)(77 + i), false, (run, duel) =>
                    run.EncounterStarted += e =>
                    {
                        if (e.Floor == seen) return;
                        seen = e.Floor;
                        starts.TryGetValue(e.Floor, out var s);
                        s.Count++;
                        s.Hp += run.Hero.Hp;
                        s.Potions += run.Hero.HealthPotions;
                        s.MaxHp = run.Hero.MaxHp;
                        starts[e.Floor] = s;
                    });
            }

            return starts;
        }
    }
}
