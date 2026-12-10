using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>A batch of simulated runs and the numbers DESIGN's balance targets are written in.</summary>
    public sealed class RunBatch
    {
        public RunBatch(IReadOnlyList<SimulatedRun> runs)
        {
            Runs = runs ?? throw new ArgumentNullException(nameof(runs));
            if (runs.Count == 0) throw new ArgumentException("A batch needs runs.", nameof(runs));
        }

        public IReadOnlyList<SimulatedRun> Runs { get; }

        public int Count => Runs.Count;

        public double Rate(Func<SimulatedRun, bool> predicate) => Runs.Count(predicate) / (double)Count;

        public double Mean(Func<SimulatedRun, double> value) => Runs.Average(value);

        /// <summary>Share of runs that cleared their start floor (the first floor of a new family).</summary>
        public double ClearsFirstFloor => Rate(r => r.DeepestCleared >= r.StartFloor);

        public double Beats(BossId boss) => Rate(r => r.Beat(boss));

        /// <summary>Mean deepest floor cleared.</summary>
        public double MeanDepth => Mean(r => r.DeepestCleared);

        /// <summary>Mean gold reaching the wallet (vault aside).</summary>
        public double MeanGold => Mean(r => r.GoldBanked);

        public double MeanMinutes => Mean(r => r.Seconds) / 60;

        public double ParryRate => Share(s => s.Parries);

        public double DodgeRate => Share(s => s.Dodges);

        public double HitRate => Share(s => s.HitsTaken);

        private double Share(Func<RunStats, int> part)
        {
            double answers = Runs.Sum(r => r.Stats.Parries + r.Stats.Dodges + r.Stats.HitsTaken);
            return answers > 0 ? Runs.Sum(r => part(r.Stats)) / answers : 0;
        }

        /// <summary>Encounters won (enemy fell), for exchanges-to-kill.</summary>
        public IEnumerable<EncounterLog> Won => Runs.Where(r => r.Encounters != null).SelectMany(r => r.Encounters).Where(e => e.Won);

        public IEnumerable<EncounterLog> Met => Runs.Where(r => r.Encounters != null).SelectMany(r => r.Encounters);

        /// <summary>Who ended the falls, most first.</summary>
        public IEnumerable<KeyValuePair<string, int>> Killers =>
            Runs.Where(r => r.KillerId != null).GroupBy(r => r.KillerId).Select(g => new KeyValuePair<string, int>(g.Key, g.Count())).OrderByDescending(p => p.Value);
    }

    /// <summary>
    /// The balance pass's measurements, shared by the band tests and the
    /// report behind docs/BALANCE.md. Seeds are fixed: run <c>i</c> of a batch
    /// uses den seed <c>1000 + i</c> and pilot seed <c>77 + i</c>.
    /// </summary>
    public static class BalanceReport
    {
        public static RunBatch Batch(HeroProfile profile, PilotSkill skill, BotPolicy policy, int runs, int startFloor = 1, bool log = false)
        {
            var list = new List<SimulatedRun>(runs);
            for (int i = 0; i < runs; i++)
            {
                var setup = new RunSetup(profile, (ulong)(1000 + i)) { StartFloor = startFloor };
                list.Add(RunSimulator.Simulate(setup, skill, policy, (ulong)(77 + i), log));
            }

            return new RunBatch(list);
        }

        public static HeroProfile NewKnight => SimFamilies.Profile(HeroClassId.Knight);

        /// <summary>The half-built manor family wears its mid-game gear.</summary>
        public static HeroProfile HalfManorKnight => SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.HalfManor(), null, null, GaliosDen.Core.Modes.GameModeId.Bloodline, SimFamilies.MidGear());

        /// <summary>The family that finished the five-level Manor (<see cref="SimFamilies.FiveLevelManor"/>) wears its late-game gear.</summary>
        public static HeroProfile LateKnight => SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FiveLevelManor(), SimFamilies.ThreeHeirlooms, null, GaliosDen.Core.Modes.GameModeId.Bloodline, SimFamilies.LateGear());

        /// <summary>The half manor without gear: what the band was before gear existed.</summary>
        public static HeroProfile HalfManorKnightNoGear => SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.HalfManor());

        /// <summary>The five-level Manor and heirlooms without gear.</summary>
        public static HeroProfile LateKnightNoGear => SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FiveLevelManor(), SimFamilies.ThreeHeirlooms);

        /// <summary>The late family starts at the Map Room's deepest floor, as a player with the full manor would.</summary>
        public const int LateStartFloor = 10;

        // ---------- The DESIGN bands ----------

        public static RunBatch NoviceNewFamily(int runs, bool log = false) => Batch(NewKnight, PilotSkill.Novice, BotPolicy.Sensible(), runs, 1, log);

        public static RunBatch HumanNewFamily(int runs, bool log = false) => Batch(NewKnight, PilotSkill.Human, BotPolicy.Sensible(), runs, 1, log);

        /// <summary>The half-built manor pushes for the Hexmother, leaving early only when hurt.</summary>
        public static RunBatch HumanHalfManor(int runs, bool log = false) => Batch(HalfManorKnight, PilotSkill.Human, BotPolicy.Pushing(6), runs, 1, log);

        /// <summary>The full manor with three heirlooms starts at floor 10 and pushes for the First Keeper.</summary>
        public static RunBatch HumanLateFamily(int runs, bool log = false) => Batch(LateKnight, PilotSkill.Human, BotPolicy.Pushing(15), runs, LateStartFloor, log);

        public static RunBatch PerfectNewFamily(int runs, bool log = false) => Batch(NewKnight, PilotSkill.Perfect, BotPolicy.Pushing(15), runs, 1, log);

        // ---------- Parity ----------

        /// <summary>Mean depth (Greedy: never leaves) and gold (Sensible) of each class at one manor level.</summary>
        public static IReadOnlyList<(HeroClassId Class, double Depth, double Gold)> Classes(Func<Manor> manor, int runs, Func<IEnumerable<GearItem>> gear = null)
        {
            var rows = new List<(HeroClassId, double, double)>();
            foreach (var info in HeroClassCatalog.All)
            {
                var profile = SimFamilies.Profile(info.Id, null, manor(), null, null, GaliosDen.Core.Modes.GameModeId.Bloodline, gear?.Invoke());
                rows.Add((info.Id, Batch(profile, PilotSkill.Human, BotPolicy.Greedy(), runs).MeanDepth,
                    Batch(profile, PilotSkill.Human, BotPolicy.Sensible(), runs).MeanGold));
            }

            return rows;
        }

        /// <summary>A gene set's mean depth (Greedy) and gold per run (Sensible) on a half-built manor's Knight.</summary>
        public static (double Depth, double Gold) Genes(IEnumerable<GeneId> genes, int runs)
        {
            var profile = SimFamilies.Profile(HeroClassId.Knight, genes, SimFamilies.HalfManor(), null, null, GaliosDen.Core.Modes.GameModeId.Bloodline, SimFamilies.EarlyGear());
            return (Batch(profile, PilotSkill.Human, BotPolicy.Greedy(), runs).MeanDepth,
                Batch(profile, PilotSkill.Human, BotPolicy.Sensible(), runs).MeanGold);
        }

        // ---------- Enemies ----------

        /// <summary>Per enemy of a biome: fights won, mean exchanges-to-kill, mean damage to the hero.</summary>
        public static IReadOnlyList<(string Id, int Fights, double Exchanges, double Damage)> Enemies(RunBatch batch, BiomeId biome, bool elites)
        {
            return batch.Won
                .Where(e => !e.IsBoss && e.Biome == biome && e.IsElite == elites && e.Kind != EnemyKind.Monk && e.Kind != EnemyKind.Servant && e.Kind != EnemyKind.FallenKin)
                .GroupBy(e => e.EnemyId)
                .Select(g => (g.Key, g.Count(), g.Average(e => (double)e.Exchanges), g.Average(e => (double)e.DamageToHero)))
                .OrderBy(r => r.Key, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>A human on a half-built manor walking each biome from its first floor (Map Room starts), for the enemy tables.</summary>
        public static RunBatch BiomeWalk(int startFloor, int runs) =>
            Batch(SimFamilies.Profile(HeroClassId.Knight, null, startFloor >= 10 ? SimFamilies.FullManor() : SimFamilies.HalfManor(), null, null, GaliosDen.Core.Modes.GameModeId.Bloodline, startFloor >= 10 ? SimFamilies.LateGear() : SimFamilies.MidGear()),
                PilotSkill.Human, BotPolicy.Pushing(startFloor + 2), runs, startFloor, true);

        // ---------- The report ----------

        /// <summary>
        /// Every table of docs/BALANCE.md. <paramref name="runs"/> runs per
        /// cell (genes and classes use half), <paramref name="families"/>
        /// families for the economy. Takes a few minutes at 1000 runs.
        /// </summary>
        public static string Markdown(int runs, int families)
        {
            var text = new StringBuilder();
            var novice = NoviceNewFamily(runs, true);
            var human = HumanNewFamily(runs, true);
            var half = HumanHalfManor(runs, true);
            var late = HumanLateFamily(runs, true);
            var perfect = PerfectNewFamily(runs, true);

            text.AppendLine("### Bands").AppendLine();
            text.Append(Table(new[] { "Who", "Family", "Target", "Result" }, new[]
            {
                new[] { "Novice", "new, Knight", "clears floor 1 >= 75%", Percent(novice.ClearsFirstFloor) },
                new[] { "Novice", "new, Knight", "beats Galio <= 25%", Percent(novice.Beats(BossId.Galio)) },
                new[] { "Human", "new, Knight", "clears floor 1 >= 95%", Percent(human.ClearsFirstFloor) },
                new[] { "Human", "new, Knight", "beats Galio 45-65%", Percent(human.Beats(BossId.Galio)) },
                new[] { "Human", "half manor", "beats the Hexmother 40-60%", Percent(half.Beats(BossId.Hexmother)) },
                new[] { "Human", "full manor, 3 heirlooms, from floor 10", "beats the Shade Knight 40-60%", Percent(late.Beats(BossId.ShadeKnight)) },
                new[] { "Human", "full manor, 3 heirlooms, from floor 10", "beats the First Keeper 15-30%", Percent(late.Beats(BossId.FirstKeeper)) },
                new[] { "Perfect", "new, Knight, to floor 15", "beats every boss >= 95%",
                    string.Join(", ", new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight, BossId.FirstKeeper }.Select(b => Percent(perfect.Beats(b)))) },
            }));

            text.AppendLine().AppendLine("### Runs").AppendLine();
            text.Append(Table(new[] { "Batch", "Mean floors cleared", "Gold banked", "Minutes", "Parry", "Dodge", "Hit", "Common exchanges", "Boss exchanges" },
                new[] { ("Novice, new", novice), ("Human, new", human), ("Human, half manor, to 6", half), ("Human, late, 10 to 15", late), ("Perfect, new, to 15", perfect) }
                    .Select(b => new[]
                    {
                        b.Item1, Number(b.Item2.MeanDepth), Number(b.Item2.MeanGold, "0"), Number(b.Item2.MeanMinutes, "0.0"),
                        Percent(b.Item2.ParryRate), Percent(b.Item2.DodgeRate), Percent(b.Item2.HitRate),
                        Number(Avg(b.Item2.Won.Where(e => !e.IsBoss), e => e.Exchanges)), Number(Avg(b.Item2.Won.Where(e => e.IsBoss), e => e.Exchanges)),
                    })));

            text.AppendLine().AppendLine("### Biomes (human, Map Room start, pushing to the biome's boss)").AppendLine();
            var walks = new List<(BiomeId, RunBatch, int)>();
            foreach (int start in new[] { 1, 4, 7, 10 }) walks.Add((BiomeCatalog.BiomeFor(start), BiomeWalk(start, runs), start));
            text.Append(Table(new[] { "Biome", "Manor", "Floor 1 / 2 / 3 cleared", "Boss beaten", "Common exchanges", "Damage per common", "Boss exchanges", "Deadliest" },
                walks.Select(w =>
                {
                    int first = w.Item3;
                    var batch = w.Item2;
                    var commons = batch.Won.Where(e => !e.IsBoss).ToList();
                    return new[]
                    {
                        w.Item1.ToString(), first >= 10 ? "full" : "half",
                        string.Join(" / ", Enumerable.Range(0, 3).Select(k => Percent(batch.Rate(r => r.DeepestCleared >= first + k)))),
                        Percent(batch.Rate(r => r.Stats.BossesDefeated.Count > 0)),
                        Number(Avg(commons, e => e.Exchanges)), Number(Avg(commons, e => e.DamageToHero), "0.0"),
                        Number(Avg(batch.Won.Where(e => e.IsBoss), e => e.Exchanges)),
                        string.Join(", ", batch.Killers.Take(3).Select(k => $"{k.Key} {k.Value}")),
                    };
                })));

            text.AppendLine().AppendLine("### Enemies within each biome (exchanges to kill, damage to the human; target within 30% of the biome mean)").AppendLine();
            var enemyRows = new List<string[]>();
            foreach (var w in walks)
            {
                var rows = Enemies(w.Item2, w.Item1, false).Where(r => r.Fights >= 20).ToList();
                if (rows.Count == 0) continue;
                double exch = rows.Average(r => r.Exchanges), dmg = rows.Average(r => r.Damage);
                foreach (var r in rows)
                {
                    enemyRows.Add(new[] { w.Item1.ToString(), r.Id, r.Fights.ToString(CultureInfo.InvariantCulture), Number(r.Exchanges), Delta(r.Exchanges, exch), Number(r.Damage, "0.0"), Delta(r.Damage, dmg) });
                }

                var elites = Enemies(w.Item2, w.Item1, true);
                if (elites.Count > 0)
                {
                    double eExch = elites.Sum(r => r.Exchanges * r.Fights) / elites.Sum(r => r.Fights);
                    double eDmg = elites.Sum(r => r.Damage * r.Fights) / elites.Sum(r => r.Fights);
                    enemyRows.Add(new[] { w.Item1.ToString(), "*elites*", elites.Sum(r => r.Fights).ToString(CultureInfo.InvariantCulture), Number(eExch), "x" + Number(eExch / exch), Number(eDmg, "0.0"), "x" + Number(eDmg / Math.Max(1e-9, dmg)) });
                }
            }

            text.Append(Table(new[] { "Biome", "Enemy", "Fights", "Exchanges", "vs biome", "Damage", "vs biome" }, enemyRows));

            text.AppendLine().AppendLine("### Classes (human, with the family's gear; mean floors cleared never leaving, gold banked leaving sensibly)").AppendLine();
            var classRows = new List<string[]>();
            foreach (var manor in new[] { ("new", (Func<Manor>)SimFamilies.NewManor, (Func<IEnumerable<GearItem>>)null), ("half", SimFamilies.HalfManor, SimFamilies.MidGear), ("full", SimFamilies.FullManor, SimFamilies.LateGear) })
            {
                var rows = Classes(manor.Item2, runs / 2, manor.Item3);
                double knight = rows.First(r => r.Class == HeroClassId.Knight).Depth;
                classRows.Add(new[] { manor.Item1 }.Concat(rows.Select(r => $"{Number(r.Depth)} ({Delta(r.Depth, knight)}), {Number(r.Gold, "0")} g")).ToArray());
            }

            text.Append(Table(new[] { "Manor" }.Concat(HeroClassCatalog.All.Select(c => c.Name)), classRows));

            text.AppendLine().AppendLine("### Genes (human Knight, half manor and three Rare +0 items; depth never leaving, gold leaving sensibly; vs a gene-free heir)").AppendLine();
            var baseline = Genes(Array.Empty<GeneId>(), runs / 2);
            var geneRows = new List<string[]>();
            foreach (var gene in GeneCatalog.All)
            {
                var g = Genes(new[] { gene.Id }, runs / 2);
                geneRows.Add(new[] { gene.Kind + (gene.IsViewOnly ? " (view)" : ""), gene.Name, Delta(g.Depth, baseline.Depth), Delta(g.Gold, baseline.Gold), GeneVerdict(gene, g, baseline) });
            }

            foreach (var combo in GeneComboCatalog.All)
            {
                var g = Genes(new[] { combo.Genes.First, combo.Genes.Second }, runs / 2);
                bool ok = g.Depth <= baseline.Depth * 1.20;
                geneRows.Add(new[] { "Combo", combo.Name, Delta(g.Depth, baseline.Depth), Delta(g.Gold, baseline.Gold), ok ? "ok" : "over +20%" });
            }

            text.Append($"Baseline: {Number(baseline.Depth)} floors, {Number(baseline.Gold, "0")} gold.").AppendLine().AppendLine();
            text.Append(Table(new[] { "Kind", "Gene", "Depth", "Gold", "Target" }, geneRows));

            text.AppendLine().Append(EconomyMarkdown(families));
            return text.ToString();
        }

        /// <summary>The "Economy" table of the report: sensible human families from the founder, hour by hour.</summary>
        public static string EconomyMarkdown(int families)
        {
            var text = new StringBuilder();
            text.AppendLine("### Economy (sensible human families from the founder, greedy manor building)").AppendLine();
            var sims = Enumerable.Range(1, families).Select(f => FamilySimulator.Play((ulong)f, PilotSkill.Human, BotPolicy.Sensible(), 160, true)).ToList();
            var hourRows = new List<string[]>();
            for (int hour = 1; hour <= 10; hour++)
            {
                var inHour = sims.SelectMany(s => s.Runs).Where(r => r.TotalSeconds > (hour - 1) * 3600 && r.TotalSeconds <= hour * 3600).ToList();
                if (inHour.Count == 0) continue;
                hourRows.Add(new[]
                {
                    hour.ToString(CultureInfo.InvariantCulture), Number(inHour.Count / (double)families, "0.0"), Number(inHour.Average(r => r.RunGold), "0"),
                    Number(inHour.Average(r => r.FeatGold), "0"),
                    Number(inHour.Average(r => r.Seconds) / 60, "0.0"), Percent(inHour.Count(r => r.Escaped) / (double)inHour.Count),
                    Number(sims.Average(s => s.Runs.Where(r => r.TotalSeconds <= hour * 3600).Select(r => r.ManorSpent).DefaultIfEmpty(0).Max()), "0"),
                });
            }

            text.Append(Table(new[] { "Hour", "Runs", "Run gold per run", "Feat gold per run", "Minutes per run", "Escaped", "Manor bought by then" }, hourRows));
            var done = sims.Where(s => s.RunsToFinishManor.HasValue).ToList();
            text.AppendLine().Append($"Manor total {FamilySimulator.ManorTotal} gold. Finished by {done.Count} of {families} families")
                .Append(done.Count > 0 ? $": after {Number(done.Average(s => s.RunsToFinishManor.Value), "0")} runs, {Number(done.Average(s => s.HoursToFinishManor.Value), "0.0")} hours on average." : ".")
                .AppendLine();
            return text.ToString();
        }

        private static string GeneVerdict(GeneInfo gene, (double Depth, double Gold) g, (double Depth, double Gold) baseline)
        {
            double depth = g.Depth / baseline.Depth - 1, gold = g.Gold / baseline.Gold - 1;
            if (gene.IsViewOnly) return "view: gold only";
            switch (gene.Kind)
            {
                case GeneKind.Burden: return gold >= 0 && depth >= -0.25 ? "ok" : "off (gold >= 0, depth >= -25%)";
                case GeneKind.Quirk: return Math.Abs(gold) <= 0.15 && Math.Abs(depth) <= 0.15 ? "ok" : "off (gold and depth within 15%)";
                default: return depth >= 0.03 && depth <= 0.15 ? "ok" : "off (depth +3 to +15%)";
            }
        }

        private static double Avg(IEnumerable<EncounterLog> logs, Func<EncounterLog, double> value)
        {
            var list = logs.ToList();
            return list.Count > 0 ? list.Average(value) : 0;
        }

        // ---------- Formatting ----------

        public static string Percent(double share) => (share * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

        public static string Number(double value, string format = "0.00") => value.ToString(format, CultureInfo.InvariantCulture);

        /// <summary>Signed percent change of <paramref name="value"/> against <paramref name="baseline"/>.</summary>
        public static string Delta(double value, double baseline) =>
            baseline == 0 ? "n/a" : ((value / baseline - 1) * 100).ToString("+0;-0;0", CultureInfo.InvariantCulture) + "%";

        public static string Table(IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows)
        {
            var text = new StringBuilder();
            var head = header.ToList();
            text.Append("| ").Append(string.Join(" | ", head)).AppendLine(" |");
            text.Append("|").Append(string.Concat(head.Select(_ => " --- |"))).AppendLine();
            foreach (var row in rows) text.Append("| ").Append(string.Join(" | ", row)).AppendLine(" |");
            return text.ToString();
        }
    }
}
