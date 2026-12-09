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
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>Where a pull count to the first Legendary lands, over many seeded shrines.</summary>
    public sealed class PullStats
    {
        internal PullStats(IReadOnlyList<int> counts)
        {
            Counts = counts;
            var sorted = counts.OrderBy(c => c).ToList();
            Mean = sorted.Average();
            Median = sorted[sorted.Count / 2];
            P90 = sorted[(int)(sorted.Count * 0.9)];
            Max = sorted.Last();
        }

        public IReadOnlyList<int> Counts { get; }

        public double Mean { get; }

        public int Median { get; }

        public int P90 { get; }

        public int Max { get; }
    }

    /// <summary>
    /// The gear pass's measurements, shared by the gear band tests and the
    /// "Gear" section of docs/BALANCE.md. Seeds are fixed, like
    /// <see cref="BalanceReport"/>'s.
    /// </summary>
    public static class GearReport
    {
        /// <summary>Share of its income a family sets aside for the shrine in the economy runs (see docs/BALANCE.md).</summary>
        public const double AssumedShrineShare = 0.10;

        // ---------- Power ----------

        private static readonly GearSlot[] Majors = { GearSlot.Weapon, GearSlot.Armor, GearSlot.Charm };

        private static readonly GearSlot[] Minors = { GearSlot.Helm, GearSlot.Boots, GearSlot.Ring };

        /// <summary>
        /// The most any loadout of Legendary +5 items can be worth (best bases of
        /// the three major slots, and for the minor slots the best three bases of
        /// each, perks counted once, caps applied), in PP. With <paramref name="withMinors"/>
        /// false only the three major slots count.
        /// </summary>
        public static double MaxLoadoutPower(bool withMinors = true)
        {
            var best3 = new Dictionary<GearSlot, List<GearItem>>();
            foreach (var slot in Minors)
            {
                best3[slot] = GearCatalog.For(slot).Select(b => new GearItem(b, GearRarity.Legendary, GearTuning.MaxLevel))
                    .OrderByDescending(i => i.Power).Take(3).ToList();
            }

            double best = 0;
            foreach (var w in GearCatalog.For(GearSlot.Weapon))
            {
                foreach (var a in GearCatalog.For(GearSlot.Armor))
                {
                    foreach (var c in GearCatalog.For(GearSlot.Charm))
                    {
                        var majors = new List<GearItem>
                        {
                            new GearItem(w, GearRarity.Legendary, GearTuning.MaxLevel),
                            new GearItem(a, GearRarity.Legendary, GearTuning.MaxLevel),
                            new GearItem(c, GearRarity.Legendary, GearTuning.MaxLevel),
                        };
                        if (!withMinors)
                        {
                            best = Math.Max(best, GearBonus.Of(majors).Power);
                            continue;
                        }

                        foreach (var h in best3[GearSlot.Helm])
                        {
                            foreach (var b in best3[GearSlot.Boots])
                            {
                                foreach (var r in best3[GearSlot.Ring])
                                {
                                    var all = new List<GearItem>(majors) { h, b, r };
                                    best = Math.Max(best, GearBonus.Of(all).Power);
                                }
                            }
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// PP of a loadout of one rarity and level, averaged over every combination
        /// of the major slots' bases (and, with <paramref name="withMinors"/>, the i-th
        /// base of each minor slot alongside).
        /// </summary>
        public static double MeanLoadoutPower(GearRarity rarity, int level, bool withMinors = false)
        {
            double total = 0;
            int count = 0;
            var helms = GearCatalog.For(GearSlot.Helm);
            var boots = GearCatalog.For(GearSlot.Boots);
            var rings = GearCatalog.For(GearSlot.Ring);
            int minorCount = Math.Min(helms.Count, Math.Min(boots.Count, rings.Count));
            foreach (var w in GearCatalog.For(GearSlot.Weapon))
            {
                foreach (var a in GearCatalog.For(GearSlot.Armor))
                {
                    foreach (var c in GearCatalog.For(GearSlot.Charm))
                    {
                        var items = new List<GearItem> { new GearItem(w, rarity, level), new GearItem(a, rarity, level), new GearItem(c, rarity, level) };
                        if (!withMinors)
                        {
                            total += GearBonus.Of(items).Power;
                            count++;
                            continue;
                        }

                        for (int i = 0; i < minorCount; i++)
                        {
                            var all = new List<GearItem>(items) { new GearItem(helms[i], rarity, level), new GearItem(boots[i], rarity, level), new GearItem(rings[i], rarity, level) };
                            total += GearBonus.Of(all).Power;
                            count++;
                        }
                    }
                }
            }

            return total / count;
        }

        // ---------- The shrine ----------

        /// <summary>Single pulls until the first Legendary, one fresh shrine per seed.</summary>
        public static PullStats PullsToFirstLegendary(int trials)
        {
            var counts = new List<int>(trials);
            for (int seed = 1; seed <= trials; seed++)
            {
                var locker = new GearLocker();
                var random = new SeededRandom((ulong)seed * 7919UL);
                int pulls = 0;
                while (true)
                {
                    pulls++;
                    var result = Shrine.Pull(locker, 1, random);
                    if (result.Pulls[0].Rarity == GearRarity.Legendary) break;
                }

                counts.Add(pulls);
            }

            return new PullStats(counts);
        }

        /// <summary>Pulls until the first Epic or better.</summary>
        public static PullStats PullsToFirstEpic(int trials)
        {
            var counts = new List<int>(trials);
            for (int seed = 1; seed <= trials; seed++)
            {
                var locker = new GearLocker();
                var random = new SeededRandom((ulong)seed * 104729UL);
                int pulls = 0;
                while (true)
                {
                    pulls++;
                    if (Shrine.Pull(locker, 1, random).Pulls[0].Rarity >= GearRarity.Epic) break;
                }

                counts.Add(pulls);
            }

            return new PullStats(counts);
        }

        // ---------- Drops ----------

        /// <summary>Gear found per run, by source and rarity, for a batch of simulated runs.</summary>
        public sealed class DropRates
        {
            internal DropRates(RunBatch batch)
            {
                Runs = batch.Count;
                var found = batch.Runs.SelectMany(r => r.Stats.GearFound).ToList();
                FoundPerRun = found.Count / (double)Runs;
                BankedPerRun = batch.Runs.Where(r => r.Escaped).Sum(r => r.Stats.GearFound.Count) / (double)Runs;
                ByRarity = Enumerable.Range(0, GearRarities.Count).Select(i => found.Count(g => (int)g.Rarity == i) / (double)Runs).ToArray();
                RarePlusPerRun = ByRarity.Skip((int)GearRarity.Rare).Sum();
                EpicPlusPerRun = ByRarity.Skip((int)GearRarity.Epic).Sum();
                EscapedShare = batch.Rate(r => r.Escaped);
            }

            public int Runs { get; }

            public double FoundPerRun { get; }

            /// <summary>Found per run that reached the stash (only escapes bank).</summary>
            public double BankedPerRun { get; }

            /// <summary>Found per run, by rarity.</summary>
            public double[] ByRarity { get; }

            public double RarePlusPerRun { get; }

            public double EpicPlusPerRun { get; }

            public double EscapedShare { get; }
        }

        public static DropRates DropsOf(RunBatch batch) => new DropRates(batch);

        // ---------- Economy ----------

        /// <summary>Families played from the founder with a share of income set aside for the shrine.</summary>
        public static IReadOnlyList<FamilySimulation> Families(int families, double shrineShare, int maxRuns = 160) =>
            Enumerable.Range(1, families).Select(f => FamilySimulator.Play((ulong)f, PilotSkill.Human, BotPolicy.Sensible(), maxRuns, true, shrineShare)).ToList();

        // ---------- Markdown ----------

        public static string Markdown(int runs, int families, int pullTrials)
        {
            var text = new StringBuilder();
            double manor = GearTuning.FullManorPower;

            text.AppendLine("### Gear power (PP; the Manor's combat levels are worth " + BalanceReport.Number(manor, "0") + ")").AppendLine();
            double maxPower = MaxLoadoutPower();
            var mid = GearBonus.Of(SimFamilies.MidGear()).Power;
            var late = GearBonus.Of(SimFamilies.LateGear()).Power;
            text.Append(BalanceReport.Table(new[] { "Loadout", "PP", "Share of the full Manor" }, new[]
            {
                new[] { "Common +0, three major slots (mean of all bases)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Common, 0), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Common, 0) / manor) },
                new[] { "Rare +2, three major slots (mean)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Rare, 2), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Rare, 2) / manor) },
                new[] { "Mid-game: Epic weapon, Rare armor, Rare charm, all +2", BalanceReport.Number(mid, "0"), BalanceReport.Percent(mid / manor) },
                new[] { "Late-game: Legendary weapon, Epic armor, Epic charm, all +3", BalanceReport.Number(late, "0"), BalanceReport.Percent(late / manor) },
                new[] { "Epic +5, three major slots (mean)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Epic, 5), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Epic, 5) / manor) },
                new[] { "Legendary +5, three major slots (mean)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Legendary, 5), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Legendary, 5) / manor) },
                new[] { "Rare +2, all six slots (mean)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Rare, 2, true), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Rare, 2, true) / manor) },
                new[] { "Legendary +5, all six slots (mean)", BalanceReport.Number(MeanLoadoutPower(GearRarity.Legendary, 5, true), "0"), BalanceReport.Percent(MeanLoadoutPower(GearRarity.Legendary, 5, true) / manor) },
                new[] { "Legendary +5, the best three major slots", BalanceReport.Number(MaxLoadoutPower(false), "0"), BalanceReport.Percent(MaxLoadoutPower(false) / manor) },
                new[] { "Legendary +5, the best combination of bases in all six slots", BalanceReport.Number(maxPower, "0"), BalanceReport.Percent(maxPower / manor) },
            }));

            text.AppendLine().AppendLine("### Gear in play (human Knight, never leaving: mean floors cleared; Pushing to the target floor: boss wins)").AppendLine();
            var depthRows = new List<(string, HeroProfile)>
            {
                ("New family, no gear", SimFamilies.Profile(HeroClassId.Knight)),
                ("New family, mid gear", SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.NewManor(), null, null, Modes.GameModeId.Bloodline, SimFamilies.MidGear())),
                ("New family, Legendary +5 gear", SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.NewManor(), null, null, Modes.GameModeId.Bloodline, SimFamilies.MaxGear())),
                ("Full manor, no gear", SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor())),
                ("Full manor, Legendary +5 gear", SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor(), null, null, Modes.GameModeId.Bloodline, SimFamilies.MaxGear())),
            };
            var depths = depthRows.Select(r => BalanceReport.Batch(r.Item2, PilotSkill.Human, BotPolicy.Greedy(), runs).MeanDepth).ToList();
            double d0 = depths[0], dManor = depths[3];
            text.Append(BalanceReport.Table(new[] { "Family", "Mean floors cleared", "Share of the full Manor's gain" },
                depthRows.Select((r, i) => new[] { r.Item1, BalanceReport.Number(depths[i]), BalanceReport.Percent((depths[i] - d0) / (dManor - d0)) })));

            text.AppendLine().AppendLine("### Boss bands with and without gear (human)").AppendLine();
            var half = BalanceReport.HumanHalfManor(runs);
            var halfBare = BalanceReport.Batch(BalanceReport.HalfManorKnightNoGear, PilotSkill.Human, BotPolicy.Pushing(6), runs);
            var lateBatch = BalanceReport.HumanLateFamily(runs);
            var lateBare = BalanceReport.Batch(BalanceReport.LateKnightNoGear, PilotSkill.Human, BotPolicy.Pushing(15), runs, BalanceReport.LateStartFloor);
            text.Append(BalanceReport.Table(new[] { "Family", "Target", "No gear", "With gear" }, new[]
            {
                new[] { "Half manor", "beats the Hexmother 40-60%", BalanceReport.Percent(halfBare.Beats(BossId.Hexmother)), BalanceReport.Percent(half.Beats(BossId.Hexmother)) },
                new[] { "Full manor, 3 heirlooms, from floor 10", "beats the Shade Knight 40-60%", BalanceReport.Percent(lateBare.Beats(BossId.ShadeKnight)), BalanceReport.Percent(lateBatch.Beats(BossId.ShadeKnight)) },
                new[] { "Full manor, 3 heirlooms, from floor 10", "beats the First Keeper 15-30%", BalanceReport.Percent(lateBare.Beats(BossId.FirstKeeper)), BalanceReport.Percent(lateBatch.Beats(BossId.FirstKeeper)) },
            }));

            text.AppendLine().AppendLine("### Gear found per run, by family stage (human, as in the bands)").AppendLine();
            var stages = new[]
            {
                ("None: new family", DropsOf(BalanceReport.HumanNewFamily(runs))),
                ("Mid: half manor, mid gear, to floor 6", DropsOf(half)),
                ("Late: full manor, late gear, floors 10 to 15", DropsOf(lateBatch)),
            };
            text.Append(BalanceReport.Table(new[] { "Stage", "Escaped", "Found", "Reaches the stash", "Common", "Uncommon", "Rare", "Epic", "Legendary", "Rare or better" },
                stages.Select(s => new[]
                {
                    s.Item1, BalanceReport.Percent(s.Item2.EscapedShare), BalanceReport.Number(s.Item2.FoundPerRun), BalanceReport.Number(s.Item2.BankedPerRun),
                    BalanceReport.Number(s.Item2.ByRarity[0]), BalanceReport.Number(s.Item2.ByRarity[1]), BalanceReport.Number(s.Item2.ByRarity[2]),
                    BalanceReport.Number(s.Item2.ByRarity[3], "0.000"), BalanceReport.Number(s.Item2.ByRarity[4], "0.000"), BalanceReport.Number(s.Item2.RarePlusPerRun),
                })));

            text.AppendLine().AppendLine("### The shrine").AppendLine();
            var legend = PullsToFirstLegendary(pullTrials);
            var epic = PullsToFirstEpic(pullTrials);
            text.Append(BalanceReport.Table(new[] { "Measure", "Value" }, new[]
            {
                new[] { "Single pull / ten-pull (gold)", $"{ShrineTuning.SinglePullCost} / {ShrineTuning.TenPullCost}" },
                new[] { "Pulls to the first Epic or better: mean, median, 90th percentile, most", $"{BalanceReport.Number(epic.Mean, "0.0")}, {epic.Median}, {epic.P90}, {epic.Max}" },
                new[] { "Pulls to the first Legendary: mean, median, 90th percentile, most", $"{BalanceReport.Number(legend.Mean, "0.0")}, {legend.Median}, {legend.P90}, {legend.Max}" },
                new[] { "Gold to the first Legendary at single pulls (mean)", BalanceReport.Number(legend.Mean * ShrineTuning.SinglePullCost, "0") },
            }));

            text.AppendLine().AppendLine("### Packs").AppendLine();
            text.Append(BalanceReport.Table(new[] { "Pack", "Unlocked by", "Price", "Items", "Guarantee", "Best item: Common / Uncommon / Rare / Epic / Legendary" },
                PackCatalog.All.Select(p => new[]
                {
                    p.Name, p.RequiredBoss.ToString(), p.Price.ToString(CultureInfo.InvariantCulture), p.ItemCount.ToString(CultureInfo.InvariantCulture), p.GuaranteeFloor + " or better",
                    string.Join(" / ", p.BestOdds.Select(o => BalanceReport.Number(o, "0.0") + "%")),
                })));

            text.AppendLine().AppendLine($"### Economy with the shrine (families set aside {BalanceReport.Percent(AssumedShrineShare)} of their income; sensible humans from the founder)").AppendLine();
            var bare = Families(families, 0);
            var shrine = Families(families, AssumedShrineShare);
            text.Append(BalanceReport.Table(new[] { "Family", "Finished the manor", "Runs to finish", "Hours to finish", "Shrine gold per run", "Ten-pulls bought", "Gear power at the end (PP)" },
                new[] { ("Manor only", bare), ($"Manor and shrine ({BalanceReport.Percent(AssumedShrineShare)})", shrine) }.Select(f => EconomyRow(f.Item1, f.Item2))));

            text.AppendLine().AppendLine("### Gear over a family's life (manor and shrine; means over the families that were still playing)").AppendLine();
            var steps = new List<string[]>();
            foreach (int run in new[] { 5, 10, 20, 30, 40, 50, 60, 70, 80 })
            {
                var rows = shrine.Where(s => s.Runs.Count >= run).Select(s => s.Runs[run - 1]).ToList();
                if (rows.Count < Math.Max(1, shrine.Count / 2)) continue;
                steps.Add(new[]
                {
                    run.ToString(CultureInfo.InvariantCulture), BalanceReport.Number(rows.Average(r => r.GearPower), "0"), BalanceReport.Percent(rows.Average(r => r.GearPower) / manor),
                    BalanceReport.Number(rows.Average(r => r.GearRarity), "0.0"), BalanceReport.Number(rows.Average(r => r.GearLevel), "0.0"),
                    BalanceReport.Number(rows.Average(r => r.StashSize), "0"), BalanceReport.Number(rows.Average(r => r.Shards), "0"),
                    BalanceReport.Number(rows.Average(r => r.GearFound), "0.0"),
                    BalanceReport.Number(rows.Average(r => r.RepairGold), "0"), BalanceReport.Number(rows.Average(r => r.SellGold), "0"), BalanceReport.Number(rows.Average(r => r.SalvagedShards), "0"),
                    BalanceReport.Number(rows.Average(r => r.LeftOnBody), "0.00"), BalanceReport.Number(rows.Average(r => r.Recovered), "0.00"),
                });
            }

            text.Append(BalanceReport.Table(new[] { "Run", "Worn gear PP", "Share of the Manor", "Mean rarity (0 Common to 4 Legendary)", "Mean item level", "Items owned", "Shards held", "Gear found that run", "Repair gold", "Sold for gold", "Salvaged shards", "Left on a body", "Recovered from a body" }, steps));
            return text.ToString();
        }

        private static string[] EconomyRow(string name, IReadOnlyList<FamilySimulation> sims)
        {
            var done = sims.Where(s => s.RunsToFinishManor.HasValue).ToList();
            double runs = done.Count > 0 ? done.Average(s => s.RunsToFinishManor.Value) : double.NaN;
            double hours = done.Count > 0 ? done.Average(s => s.HoursToFinishManor.Value) : double.NaN;
            double shrineGold = sims.Sum(s => s.Runs.Sum(r => r.ShrineGold)) / (double)Math.Max(1, sims.Sum(s => s.Runs.Count));
            double tens = sims.Sum(s => s.Runs.Sum(r => r.ShrineGold)) / (double)ShrineTuning.TenPullCost / sims.Count;
            double power = sims.Average(s => s.Runs.Last().GearPower);
            return new[]
            {
                name, $"{done.Count} of {sims.Count}", BalanceReport.Number(runs, "0.0"), BalanceReport.Number(hours, "0.0"),
                BalanceReport.Number(shrineGold, "0"), BalanceReport.Number(tens, "0.0"), BalanceReport.Number(power, "0"),
            };
        }
    }
}
