using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// The living family's measurements for docs/BALANCE.md: the boss bands
    /// at each step of might up to its cap, and whole families played from
    /// the founder by <see cref="FamilyBot"/> (income, dowries, how big the
    /// family grows, how strong its heirs get).
    /// </summary>
    public static class FamilyReport
    {
        /// <summary>The steps of might the band table measures, from none to the cap.</summary>
        public static readonly IReadOnlyList<int> MightSteps = new[] { 0, 2, 4, 6, FamilyTuning.MightCap };

        /// <summary>A half-manor Knight with gear and <paramref name="might"/>, pushing to floor 6.</summary>
        public static RunBatch HalfManor(int might, int runs) =>
            BalanceReport.Batch(SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.HalfManor(), null, null, Modes.GameModeId.Bloodline, SimFamilies.MidGear(), might: might),
                PilotSkill.Human, BotPolicy.Pushing(6), runs);

        /// <summary>A late Knight (the five-level Manor, three heirlooms, late gear) with <paramref name="might"/>, from floor 10.</summary>
        public static RunBatch Late(int might, int runs) =>
            BalanceReport.Batch(SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FiveLevelManor(), SimFamilies.ThreeHeirlooms, null, Modes.GameModeId.Bloodline, SimFamilies.LateGear(), might: might),
                PilotSkill.Human, BotPolicy.Pushing(15), runs, BalanceReport.LateStartFloor);

        /// <summary>A new family's Knight with <paramref name="might"/>, playing sensibly from floor 1.</summary>
        public static RunBatch Fresh(int might, int runs) =>
            BalanceReport.Batch(SimFamilies.Profile(HeroClassId.Knight, null, null, null, null, Modes.GameModeId.Bloodline, null, might: might),
                PilotSkill.Human, BotPolicy.Sensible(), runs);

        /// <summary>Families played for <paramref name="runs"/> runs without stopping when the manor is done.</summary>
        public static IReadOnlyList<FamilySimulation> Families(int families, int runs) =>
            Enumerable.Range(1, families).Select(f => FamilySimulator.Play((ulong)f, PilotSkill.Human, BotPolicy.Sensible(), runs)).ToList();

        public static string Markdown(int runs, int families, int familyRuns)
        {
            var text = new StringBuilder();
            text.AppendLine($"Boss bands by might (Human pilot, {runs} runs per cell). Might scales max HP and damage dealt by 1 + might/100.");
            text.AppendLine();
            var rows = new List<IEnumerable<string>>();
            foreach (int might in MightSteps)
            {
                var fresh = Fresh(might, runs);
                var half = HalfManor(might, runs);
                var late = Late(might, runs);
                rows.Add(new[]
                {
                    "+" + might + "%",
                    BalanceReport.Percent(fresh.Beats(BossId.Galio)),
                    BalanceReport.Number(fresh.MeanGold, "0"),
                    BalanceReport.Percent(half.Beats(BossId.Hexmother)),
                    BalanceReport.Number(half.MeanGold, "0"),
                    BalanceReport.Percent(late.Beats(BossId.ShadeKnight)),
                    BalanceReport.Percent(late.Beats(BossId.FirstKeeper)),
                    BalanceReport.Number(late.MeanGold, "0"),
                });
            }

            text.AppendLine(BalanceReport.Table(
                new[] { "Might", "New family: Gabalio", "New family gold", "Half manor: Hexmother", "Half manor gold", "Late: Shade Knight", "Late: First Keeper", "Late gold" },
                rows));
            text.AppendLine();

            var sims = Families(families, familyRuns);
            text.AppendLine($"Living families ({families} families, {familyRuns} runs each, Human pilot, FamilyBot: strongest adult down, best affordable match):");
            text.AppendLine();
            var familyRows = new List<IEnumerable<string>>();
            foreach (int at in new[] { 10, 30, 60, 90, familyRuns })
            {
                if (at > familyRuns) continue;
                var logs = sims.Select(s => s.Runs[at - 1]).ToList();
                familyRows.Add(new[]
                {
                    at.ToString(CultureInfo.InvariantCulture),
                    BalanceReport.Number(logs.Average(l => l.Year), "0"),
                    BalanceReport.Number(logs.Average(l => l.People), "0"),
                    BalanceReport.Number(logs.Average(l => l.Living), "0.0"),
                    BalanceReport.Number(sims.Average(s => s.Runs.Take(at).Average(r => r.Might)), "0.0") + "%",
                    BalanceReport.Number(logs.Max(l => l.Might), "0") + "%",
                    BalanceReport.Number(sims.Average(s => s.Runs.Take(at).Average(r => r.RunGold)), "0"),
                    BalanceReport.Number(logs.Average(l => l.Dowries), "0"),
                });
            }

            text.AppendLine(BalanceReport.Table(
                new[] { "After run", "Year", "People in the tree", "Living", "Mean might of the heirs so far", "Highest might", "Gold per run so far", "Dowries paid so far" },
                familyRows));
            text.AppendLine();
            var ends = sims.Select(s => s.Progression.Bloodline).ToList();
            text.AppendLine($"At run {familyRuns}: {BalanceReport.Number(ends.Average(b => b.All.Count(p => p.IsBlood)), "0")} of the blood and "
                + $"{BalanceReport.Number(ends.Average(b => b.All.Count(p => !p.IsBlood)), "0")} married in per family; "
                + $"{BalanceReport.Number(ends.Average(b => b.All.Count(p => p.Fate == HeirFate.Fell)), "0")} fell, "
                + $"{BalanceReport.Number(ends.Average(b => b.All.Count(p => p.DiedOfAge)), "0")} died of old age, "
                + $"{BalanceReport.Number(ends.Average(b => b.All.Count(p => p.Kin == Kin.Cadet)), "0.0")} cadets summoned; "
                + $"manor finished after {BalanceReport.Number(sims.Where(s => s.RunsToFinishManor.HasValue).Average(s => s.RunsToFinishManor.Value), "0.0")} runs "
                + $"({sims.Count(s => s.RunsToFinishManor.HasValue)} of {families} families).");
            return text.ToString();
        }
    }
}
