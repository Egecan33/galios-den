using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>A kind of player the economy ledger follows from a family's founding.</summary>
    public sealed class LedgerPlayer
    {
        public LedgerPlayer(string name, PilotSkill skill)
        {
            Name = name;
            Skill = skill;
        }

        public string Name { get; }

        public PilotSkill Skill { get; }

        /// <summary>A new player: the Novice's hands, dies on floors 1 to 3 most runs.</summary>
        public static LedgerPlayer Weak => new LedgerPlayer("Weak (Novice)", PilotSkill.Novice);

        /// <summary>The design's average human.</summary>
        public static LedgerPlayer Average => new LedgerPlayer("Average (Human)", PilotSkill.Human);

        /// <summary>A strong player: the Daily Den's "sharp" rival's hands.</summary>
        public static LedgerPlayer Strong => new LedgerPlayer("Strong (sharp)", new PilotSkill(0.025, 0.035, 7.5));

        public static IReadOnlyList<LedgerPlayer> All => new[] { Weak, Average, Strong };
    }

    /// <summary>
    /// The economy as a player lives it: families played from the founder by
    /// <see cref="FamilySimulator"/> (sensible bot, the shrine share of
    /// <see cref="GearReport.AssumedShrineShare"/>), read descent by descent.
    /// The economy tests and the "Economy ledger" of docs/BALANCE.md share it.
    /// </summary>
    public sealed class EconomyLedger
    {
        /// <summary>Descents the "new family" part of the ledger follows.</summary>
        public const int EarlyDescents = 30;

        /// <summary>Share of income a family with a finished Manor sets aside for the shrine (the Manor no longer competes for it).</summary>
        public const double MatureShrineShare = 0.5;

        /// <summary>Descents a family is followed past the finished Manor ("mature").</summary>
        public const int MatureDescents = 30;

        private EconomyLedger(LedgerPlayer player, IReadOnlyList<FamilySimulation> families)
        {
            Player = player;
            Families = families;
        }

        public LedgerPlayer Player { get; }

        public IReadOnlyList<FamilySimulation> Families { get; }

        /// <summary>Plays <paramref name="families"/> seeded families for up to <paramref name="maxRuns"/> descents.</summary>
        public static EconomyLedger Play(LedgerPlayer player, int families, int maxRuns, ulong firstSeed = 1)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            var sims = new List<FamilySimulation>();
            for (int f = 0; f < families; f++)
            {
                sims.Add(FamilySimulator.Play(firstSeed + (ulong)f, player.Skill, BotPolicy.Sensible(), maxRuns, null, false, GearReport.AssumedShrineShare, null, null, MatureShrineShare));
            }

            return new EconomyLedger(player, sims);
        }

        // ---------- Measures ----------

        /// <summary>The descent-th run (1-based) of every family that played that far.</summary>
        public IEnumerable<FamilyRunLog> At(int descent) => Families.Where(f => f.Runs.Count >= descent).Select(f => f.Runs[descent - 1]);

        /// <summary>Share of first descents that banked at least one item.</summary>
        public double FirstDescentItemShare => Families.Count(f => f.Runs[0].GearBanked > 0) / (double)Families.Count;

        /// <summary>Share of families owning an item after <paramref name="descents"/> descents.</summary>
        public double OwnsItemBy(int descents) => Families.Count(f => f.Runs.Take(descents).Any(r => r.GearBanked > 0 || r.Recovered > 0)) / (double)Families.Count;

        /// <summary>The descent (1-based) a family first banked an item of at least this rarity; null if not within <paramref name="limit"/>.</summary>
        public static int? FirstOf(FamilySimulation family, GearRarity rarity, int limit)
        {
            for (int i = 0; i < Math.Min(limit, family.Runs.Count); i++)
            {
                if (family.Runs[i].BankedRarities.Any(r => r >= rarity)) return i + 1;
            }

            return null;
        }

        /// <summary>The median descent of the first item of at least this rarity (families that never got one count as past the limit).</summary>
        /// <summary>The median descent after which the pact is open (limit + 1 for a family that never opened it).</summary>
        public double MedianPactOpen(int limit) => Median(Families.Select(f => (double)(f.Runs.Take(limit).FirstOrDefault(r => r.PactOpen)?.Index ?? limit + 1)));

        /// <summary>The median descent of the family's first shiny item (limit + 1 for none).</summary>
        public double MedianFirstShiny(int limit) => Median(Families.Select(f => (double)(f.Runs.Take(limit).FirstOrDefault(r => r.ShinyHeld > 0)?.Index ?? limit + 1)));

        /// <summary>Share of families holding a shiny by <paramref name="descent"/>.</summary>
        public double ShinyBy(int descent) => Families.Count == 0 ? 0 : Families.Count(f => f.Runs.Take(descent).Any(r => r.ShinyHeld > 0)) / (double)Families.Count;

        public double MedianFirst(GearRarity rarity, int limit) => Median(Families.Select(f => (double)(FirstOf(f, rarity, limit) ?? limit + 1)));

        /// <summary>Share of families that banked an item of at least this rarity within <paramref name="limit"/> descents.</summary>
        public double ShareWith(GearRarity rarity, int limit) => Families.Count(f => FirstOf(f, rarity, limit).HasValue) / (double)Families.Count;

        /// <summary>
        /// The longest stretch of returns to the Hall, within the first <paramref name="limit"/>,
        /// on which the family bought nothing that moves it on: no Manor step, no
        /// shrine ten-pull and no item level. The mean over families of each family's longest.
        /// </summary>
        public double LongestDeadStretch(int limit) => Families.Average(f => DeadStretch(f, limit));

        public int WorstDeadStretch(int limit) => Families.Max(f => DeadStretch(f, limit));

        public static int DeadStretch(FamilySimulation family, int limit)
        {
            int longest = 0, current = 0;
            for (int i = 0; i < Math.Min(limit, family.Runs.Count); i++)
            {
                var r = family.Runs[i];
                bool bought = r.ManorBought.Count > 0 || r.ShrineGold > 0 || r.LevelsGained > 0;
                current = bought ? 0 : current + 1;
                longest = Math.Max(longest, current);
            }

            return longest;
        }

        /// <summary>Descents of saving the dearest Manor step bought needed: its price over the mean run gold so far.</summary>
        public double MeanRunGold(int from, int to) => Families.SelectMany(f => f.Runs.Skip(from - 1).Take(to - from + 1)).DefaultIfEmpty().Average(r => r == null ? 0 : (double)r.GoldGained);

        /// <summary>Runs of the mature part: the <see cref="MatureDescents"/> after the Manor was finished.</summary>
        public IEnumerable<FamilyRunLog> Mature => Families.Where(f => f.RunsToFinishManor.HasValue).SelectMany(f => f.Runs.Skip(f.RunsToFinishManor.Value).Take(MatureDescents));

        public static double Median(IEnumerable<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            if (sorted.Count == 0) return double.NaN;
            return sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
        }

        // ---------- Floor yield and the in-den scale ----------

        /// <summary>
        /// What one floor pays a human Knight of a new family pushing on (kills, rooms and events, before any scale the
        /// family adds), by floor, measured from <paramref name="runs"/> runs that never leave.
        /// </summary>
        public static double[] FloorYield(int runs, int floors = 15)
        {
            var total = new double[floors + 1];
            var count = new int[floors + 1];
            var profile = SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor(), SimFamilies.ThreeHeirlooms, null, Modes.GameModeId.Bloodline, SimFamilies.LateGear());
            for (int i = 0; i < runs; i++)
            {
                int last = 0;
                var setup = new Runs.RunSetup(profile, 9001UL + (ulong)i);
                RunSimulator.Simulate(setup, PilotSkill.Human, BotPolicy.Pushing(floors), 77UL + (ulong)i, false, (run, duel) =>
                {
                    run.FloorCleared += floor =>
                    {
                        if (floor <= floors)
                        {
                            total[floor] += run.Gold - last;
                            count[floor]++;
                        }

                        last = run.Gold;
                    };
                });
            }

            var mean = new double[floors + 1];
            for (int f = 1; f <= floors; f++) mean[f] = count[f] == 0 ? double.NaN : total[f] / count[f];
            return mean;
        }

        // ---------- Markdown ----------

        private static string N(double v, string f = "0") => double.IsNaN(v) ? "-" : v.ToString(f, CultureInfo.InvariantCulture);

        private static string P(double v) => double.IsNaN(v) ? "-" : (v * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

        /// <summary>The ledger of one kind of player: the first descents, firsts, sinks and the mature family.</summary>
        public string Markdown()
        {
            var t = new StringBuilder();
            t.AppendLine($"#### {Player.Name}: {Families.Count} families").AppendLine();

            var checkpoints = new[] { 1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 30 };
            var rows = new List<string[]>();
            foreach (int d in checkpoints)
            {
                var at = At(d).ToList();
                if (at.Count == 0) continue;
                var upTo = Families.Where(f => f.Runs.Count >= d).Select(f => f.Runs.Take(d).ToList()).ToList();
                rows.Add(new[]
                {
                    d.ToString(CultureInfo.InvariantCulture),
                    N(at.Average(r => r.Floor), "0.0"), P(at.Average(r => r.Escaped ? 1.0 : 0)),
                    N(at.Average(r => r.KillGold)), N(at.Average(r => r.RoomGold)), N(at.Average(r => r.EventGold)),
                    N(at.Average(r => r.Carried)), N(at.Average(r => r.Escaped ? r.Carried : 0)), N(at.Average(r => r.VaultKept)),
                    N(at.Average(r => r.ShadeGold)), N(at.Average(r => r.FeatGold)), N(at.Average(r => r.GoldGained)),
                    N(at.Average(r => r.WalletAtReturn)), N(at.Average(r => r.ManorBought.Count), "0.0"), N(at.Average(r => r.RepairGold)),
                    N(at.Average(r => r.GearFound), "0.0"), N(at.Average(r => r.GearBanked), "0.0"),
                    P(upTo.Average(l => l.Any(r => r.GearBanked > 0 || r.Recovered > 0) ? 1.0 : 0)),
                    N(at.Average(r => r.SlotsFilled), "0.0"), N(at.Average(r => r.GearRarity), "0.0"),
                    N(at.Average(r => r.LevelsGained), "0.0"), N(at.Average(r => r.Shards)),
                    N(at.Average(r => r.PotionsFound), "0.0"), N(at.Average(r => r.PotionsDrunk), "0.0"),
                });
            }

            t.Append(BalanceReport.Table(new[]
            {
                "Descent", "Floor", "Escaped", "Kill gold", "Room gold", "Event gold", "Carried", "Banked (escape)", "Vault (fall)",
                "Shade gold", "Feat gold", "Wallet gained", "Wallet at return", "Manor steps bought", "Repairs paid",
                "Gear found", "Gear banked", "Owns an item", "Slots filled", "Worn rarity", "Levels bought", "Shards held", "Potions found", "Potions drunk",
            }, rows));

            t.AppendLine();
            var all30 = Families.SelectMany(f => f.Runs.Take(EarlyDescents)).ToList();
            int banked = all30.Sum(r => r.GearBanked);
            t.Append(BalanceReport.Table(new[] { "Measure (first " + EarlyDescents + " descents)", "Value" }, new[]
            {
                new[] { "First descents that bank an item", P(FirstDescentItemShare) },
                new[] { "Families owning an item after descent 1 / 2 / 3", P(OwnsItemBy(1)) + " / " + P(OwnsItemBy(2)) + " / " + P(OwnsItemBy(3)) },
                new[] { "Median descent of the first shiny; families with one by descent 10 / 20 / 30", (MedianFirstShiny(200) > 200 ? ">200" : N(MedianFirstShiny(200))) + "; " + string.Join(" / ", new[] { 10, 20, 30 }.Select(d => P(ShinyBy(d)))) },
                new[] { "Median descent the pact opens (the Bone Colossus falls)", MedianPactOpen(200) > 200 ? ">200" : N(MedianPactOpen(200)) },
                new[] { "Median descent of the first Uncommon / Rare / Epic / Legendary", string.Join(" / ", new[] { GearRarity.Uncommon, GearRarity.Rare, GearRarity.Epic, GearRarity.Legendary }.Select(r => MedianFirst(r, 200) > 200 ? ">200" : N(MedianFirst(r, 200)))) },
                new[] { "Families with a Rare / Epic / Legendary by descent 30", P(ShareWith(GearRarity.Rare, 30)) + " / " + P(ShareWith(GearRarity.Epic, 30)) + " / " + P(ShareWith(GearRarity.Legendary, 30)) },
                new[] { "Items banked per descent (mean)", N(banked / (double)all30.Count, "0.00") },
                new[] { "Share of banked items that were duplicates", P(all30.Sum(r => r.Duplicates) / (double)Math.Max(1, banked)) },
                new[] { "Items broken per descent", N(all30.Average(r => r.Broken), "0.00") },
                new[] { "Repairs paid / repair bill / run gold per descent", N(all30.Average(r => r.RepairGold)) + " / " + N(all30.Average(r => r.RepairBill)) + " / " + N(all30.Average(r => r.RunGold)) },
                new[] { "Sold gold / salvaged shards per descent", N(all30.Average(r => r.SellGold), "0.0") + " / " + N(all30.Average(r => r.SalvagedShards), "0.0") },
                new[] { "Shards earned (duplicates + salvage) / spent per descent", N(all30.Average(r => r.GearShards + r.SalvagedShards), "0.0") + " / " + N(all30.Average(r => r.ShardsSpent), "0.0") },
                new[] { "Item levels bought per descent", N(all30.Average(r => r.LevelsGained), "0.00") },
                new[] { "Longest stretch of returns with nothing bought (mean / worst family)", N(LongestDeadStretch(EarlyDescents), "0.0") + " / " + WorstDeadStretch(EarlyDescents) },
                new[] { "Shrine gold per descent", N(all30.Average(r => r.ShrineGold)) },
                new[] { "Dowries paid by descent 30", N(Families.Average(f => f.Runs[Math.Min(EarlyDescents, f.Runs.Count) - 1].Dowries)) },
                new[] { "Manor gold spent by descent 30 (of " + FamilySimulator.ManorTotal + ")", N(Families.Average(f => f.Runs[Math.Min(EarlyDescents, f.Runs.Count) - 1].ManorSpent)) },
            }));

            t.AppendLine();
            var done = Families.Where(f => f.RunsToFinishManor.HasValue).ToList();
            var mature = Mature.ToList();
            t.Append(BalanceReport.Table(new[] { "Mature family (the " + MatureDescents + " descents after the Manor)", "Value" }, new[]
            {
                new[] { "Worn gear PP when half the Manor's gold is spent / the half-manor band's gear (" + N(GearBonus.Of(SimFamilies.MidGear()).Power) + ")", N(PowerWhenManorSpent(0.5)) },
                new[] { "Worn gear PP when the Manor is finished / the late band's gear (" + N(GearBonus.Of(SimFamilies.LateGear()).Power) + ")", N(PowerWhenManorSpent(1.0)) },
                new[] { "Families that finished the Manor / median descents to finish", done.Count + " of " + Families.Count + " / " + (done.Count == 0 ? "-" : N(Median(done.Select(f => (double)f.RunsToFinishManor.Value)))) },
                new[] { "Run gold per descent", mature.Count == 0 ? "-" : N(mature.Average(r => r.GoldGained)) },
                new[] { "Spent per descent: repairs / shrine / dowries", mature.Count == 0 ? "-" : N(mature.Average(r => r.RepairGold)) + " / " + N(mature.Average(r => r.ShrineGold)) + " / " + N(MatureDowries()) },
                new[] { "Wallet growth per descent (gold left unspent)", mature.Count == 0 ? "-" : N(MatureWalletGrowth()) },
                new[] { "Wallet after the last mature descent", mature.Count == 0 ? "-" : N(done.Average(f => f.Runs[Math.Min(f.Runs.Count, f.RunsToFinishManor.Value + MatureDescents) - 1].WalletAfter)) },
                new[] { "Shards earned / spent per descent", mature.Count == 0 ? "-" : N(mature.Average(r => r.GearShards + r.SalvagedShards), "0.0") + " / " + N(mature.Average(r => r.ShardsSpent), "0.0") },
                new[] { "Worn rarity / level at the end", mature.Count == 0 ? "-" : N(done.Average(f => f.Runs[Math.Min(f.Runs.Count, f.RunsToFinishManor.Value + MatureDescents) - 1].GearRarity), "0.0") + " / " + N(done.Average(f => f.Runs[Math.Min(f.Runs.Count, f.RunsToFinishManor.Value + MatureDescents) - 1].GearLevel), "0.0") },
            }));
            return t.ToString();
        }

        /// <summary>Mean worn gear power at the first descent the family had spent this share of the Manor's gold (families that got there).</summary>
        public double PowerWhenManorSpent(double share)
        {
            var values = new List<double>();
            foreach (var f in Families)
            {
                var r = f.Runs.FirstOrDefault(x => x.ManorSpent >= share * FamilySimulator.ManorTotal - 0.5);
                if (r != null) values.Add(r.GearPower);
            }

            return values.Count == 0 ? double.NaN : values.Average();
        }

        /// <summary>Dowries paid per mature descent.</summary>
        public double MatureDowries()
        {
            var per = new List<double>();
            foreach (var f in Families.Where(f => f.RunsToFinishManor.HasValue))
            {
                int start = f.RunsToFinishManor.Value - 1;
                int end = Math.Min(f.Runs.Count, start + 1 + MatureDescents) - 1;
                if (end > start) per.Add((f.Runs[end].Dowries - f.Runs[start].Dowries) / (double)(end - start));
            }

            return per.Count == 0 ? double.NaN : per.Average();
        }

        /// <summary>Mean wallet growth per mature descent: gold that found nothing to buy.</summary>
        public double MatureWalletGrowth()
        {
            var growth = new List<double>();
            foreach (var f in Families.Where(f => f.RunsToFinishManor.HasValue))
            {
                int start = f.RunsToFinishManor.Value - 1;
                int end = Math.Min(f.Runs.Count, start + 1 + MatureDescents) - 1;
                if (end <= start) continue;
                growth.Add((f.Runs[end].WalletAfter - f.Runs[start].WalletAfter) / (double)(end - start));
            }

            return growth.Count == 0 ? double.NaN : growth.Average();
        }

        /// <summary>Every gold sink with its price and the median descent a family's wallet first covered it (on return, before spending).</summary>
        public string SinksMarkdown()
        {
            var sinks = new List<(string Name, int Price)>();
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                for (int i = 0; i < info.Costs.Count; i++) sinks.Add((info.Name + " " + (i + 1), info.Costs[i]));
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (info.UnlockCost > 0) sinks.Add((info.Name + " (Barracks)", info.UnlockCost));
            }

            sinks.Add(("Shrine, one pull", ShrineTuning.SinglePullCost));
            sinks.Add(("Shrine, ten pulls", ShrineTuning.TenPullCost));
            foreach (var pack in PackCatalog.All) sinks.Add((pack.Name + " (pack)", pack.Price));
            sinks = sinks.OrderBy(s => s.Price).ToList();

            var rows = sinks.Select(s =>
            {
                var firsts = Families.Select(f =>
                {
                    for (int i = 0; i < f.Runs.Count; i++) if (f.Runs[i].WalletAtReturn >= s.Price) return (double)(i + 1);
                    return double.NaN;
                }).ToList();
                var reached = firsts.Where(x => !double.IsNaN(x)).ToList();
                double early = MeanRunGold(1, EarlyDescents);
                return new[] { s.Name, s.Price.ToString(CultureInfo.InvariantCulture), reached.Count == 0 ? "never" : N(Median(reached)), reached.Count + "/" + firsts.Count, N(s.Price / Math.Max(1, early), "0.0") };
            });
            return BalanceReport.Table(new[] { "Sink", "Price", "Median descent the wallet first covers it", "Families", "Descents of early income (1-30)" }, rows);
        }
    }
}
