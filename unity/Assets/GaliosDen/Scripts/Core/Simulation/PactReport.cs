using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>One Blight level's income, measured on whole simulated families.</summary>
    public sealed class PactIncome
    {
        public int Blight { get; internal set; }

        public int Runs { get; internal set; }

        /// <summary>Gold per run that reached the wallet from the den (banked, vault, shades), feats left out.</summary>
        public double RunGold { get; internal set; }

        /// <summary>Bounty gold per run (one-time prizes spread over the runs measured).</summary>
        public double BountyGold { get; internal set; }

        /// <summary>Banked gear per run, valued at its sale price (a stand-in for what it is worth).</summary>
        public double GearValue { get; internal set; }

        /// <summary>Bounty shards per run.</summary>
        public double BountyShards { get; internal set; }

        public double EscapeRate { get; internal set; }

        /// <summary>Gold, bounty gold and gear value per run: the number the income cap is written in.</summary>
        public double Total => RunGold + BountyGold + GearValue;
    }

    /// <summary>
    /// The Pact of Damnation's measurements, for its band tests and the tables
    /// in unity/DESIGN.md and docs/BALANCE.md. Every pact here is
    /// <see cref="PactRules.Standard"/>'s pact for the Blight level.
    /// </summary>
    public static class PactReport
    {
        /// <summary>The Blight levels the tables use.</summary>
        public static readonly int[] Levels = { 0, 4, 8, 10, 12, 16, 20, 30, 40, 50 };

        /// <summary>
        /// The family the pact is balanced for: it has felled the First Keeper
        /// (all five heirlooms), finished the manor and wears its best gear
        /// (Legendary +5 in the three major slots), under the standard pact
        /// for <paramref name="blight"/>.
        /// </summary>
        public static HeroProfile LateKnight(int blight) => Endgame(PactRules.Standard(blight));

        public static HeroProfile Endgame(Pact pact) =>
            SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FiveLevelManor(), AllHeirlooms, null, GameModeId.Bloodline, SimFamilies.MaxGear(), pact);

        public static IReadOnlyList<HeirloomId> AllHeirlooms => new[] { HeirloomId.Gatekey, HeirloomId.HexThread, HeirloomId.ColossusMarrow, HeirloomId.ShadeCloak, HeirloomId.KeepersLantern };

        /// <summary>The late family's First Keeper band: start at floor 10, push to 15.</summary>
        public static RunBatch Late(int blight, PilotSkill skill, int runs) =>
            BalanceReport.Batch(LateKnight(blight), skill, BotPolicy.Pushing(15), runs, BalanceReport.LateStartFloor);

        /// <summary>One condition alone at a rank, on the late family: for the "no free points" checks.</summary>
        public static RunBatch Alone(PactConditionId id, int rank, int runs, int startFloor = 1, BotPolicy policy = null)
        {
            var pact = new Pact().With(id, rank);
            var profile = SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.HalfManor(), SimFamilies.ThreeHeirlooms, null, GameModeId.Bloodline, SimFamilies.MidGear(), pact);
            return BalanceReport.Batch(profile, PilotSkill.Human, policy ?? BotPolicy.Greedy(), runs, startFloor);
        }

        /// <summary>
        /// Plays <paramref name="families"/> families of a pilot from their
        /// founders for <paramref name="runs"/> runs, swearing the standard pact
        /// for <paramref name="blight"/> (capped by what they have unlocked)
        /// from the moment the pact opens, and averages their income per run
        /// over the last <paramref name="measured"/> runs.
        /// </summary>
        public static PactIncome Income(int blight, PilotSkill skill, int families, int runs, int measured)
        {
            double gold = 0, bounty = 0, gear = 0, shards = 0, escapes = 0;
            int counted = 0;
            for (int f = 0; f < families; f++)
            {
                var log = FamilyIncome((ulong)(4000 + f), skill, blight, runs);
                foreach (var row in log.Skip(Math.Max(0, runs - measured)))
                {
                    gold += row.RunGold;
                    bounty += row.BountyGold;
                    gear += row.GearValue;
                    shards += row.BountyShards;
                    escapes += row.Escaped ? 1 : 0;
                    counted++;
                }
            }

            return new PactIncome
            {
                Blight = blight,
                Runs = counted,
                RunGold = gold / counted,
                BountyGold = bounty / counted,
                GearValue = gear / counted,
                BountyShards = shards / counted,
                EscapeRate = escapes / counted,
            };
        }

        private sealed class Row
        {
            public double RunGold;
            public double BountyGold;
            public double GearValue;
            public double BountyShards;
            public bool Escaped;
        }

        /// <summary>A sensible family's runs with the pact: what each run earned.</summary>
        private static List<Row> FamilyIncome(ulong seed, PilotSkill skill, int blight, int runs)
        {
            var rows = new List<Row>();
            var family = new Randomness.SeededRandom(seed);
            var progression = Progression.NewGame(family);
            for (int i = 0; i < runs; i++)
            {
                if (progression.NeedsHeir)
                {
                    progression.OfferChildren(family);
                    progression.ChooseHeir(0);
                }

                if (progression.PactOpen) progression.Swear(PactRules.Standard(blight, id => progression.IsPactUnlocked(id) && !TaxesGold(id)));
                int start = 1;
                foreach (int floor in progression.StartFloors)
                {
                    if (floor > start && floor <= progression.DeepestFloor + 1) start = floor;
                }

                var setup = RunSetup.ForFamily(progression, GameModeId.Bloodline, seed * 7919UL + (ulong)i, start);
                var run = RunSimulator.Simulate(setup, skill, BotPolicy.Sensible(), seed * 104729UL + (ulong)i);
                int before = progression.Wallet;
                var summary = progression.Record(run.Report);
                int bountyGold = summary.Bounties.Sum(b => b.Gold);
                rows.Add(new Row
                {
                    RunGold = progression.Wallet - before - summary.FeatGold - bountyGold,
                    BountyGold = bountyGold,
                    BountyShards = summary.Bounties.Sum(b => b.Shards),
                    GearValue = summary.GearBanked.Where(g => g.IsNew).Sum(g => GearTuning.SellValue(g.Item.Rarity, g.Item.Level, 1)),
                    Escaped = run.Escaped,
                });

                progression.EquipBest();
                SpendOnManor(progression);
            }

            return rows;
        }

        private static void SpendOnManor(Progression progression)
        {
            bool bought = true;
            while (bought)
            {
                bought = false;
                int best = int.MaxValue;
                BuildingId? building = null;
                HeroClassId? heroClass = null;
                foreach (var info in ManorCatalog.All)
                {
                    if (info.Id == BuildingId.Barracks || progression.CheckBuild(info.Id) != BuildCheck.Ok) continue;
                    int cost = progression.Manor.NextCost(info.Id).Value;
                    if (cost < best)
                    {
                        best = cost;
                        building = info.Id;
                        heroClass = null;
                    }
                }

                foreach (var info in HeroClassCatalog.All)
                {
                    if (progression.CheckUnlock(info.Id) != BuildCheck.Ok) continue;
                    int cost = progression.Manor.NextCost(info.Id).Value;
                    if (cost < best)
                    {
                        best = cost;
                        heroClass = info.Id;
                        building = null;
                    }
                }

                if (building.HasValue) bought = progression.TryBuild(building.Value);
                else if (heroClass.HasValue) bought = progression.TryUnlock(heroClass.Value);
            }
        }

        /// <summary>Each condition alone at each rank on the late family's band, against no pact.</summary>
        public static string Conditions(int runs)
        {
            var rows = new List<IEnumerable<string>>();
            var none = Late(new Pact(), PilotSkill.Human, runs);
            rows.Add(new[] { "none", "0", BalanceReport.Percent(none.Beats(BossId.ShadeKnight)), BalanceReport.Percent(none.Beats(BossId.FirstKeeper)), BalanceReport.Number(none.MeanDepth, "0.00"), BalanceReport.Number(none.MeanGold, "0"), FloorSeconds(none) });
            foreach (var condition in PactCatalog.All)
            {
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    var batch = Late(new Pact().With(condition.Id, rank), PilotSkill.Human, runs);
                    rows.Add(new[] { condition.Name, rank.ToString(), BalanceReport.Percent(batch.Beats(BossId.ShadeKnight)), BalanceReport.Percent(batch.Beats(BossId.FirstKeeper)), BalanceReport.Number(batch.MeanDepth, "0.00"), BalanceReport.Number(batch.MeanGold, "0"), FloorSeconds(batch) });
                }
            }

            return BalanceReport.Table(new[] { "Condition", "Rank", "Beats Shade Knight", "Beats First Keeper", "Mean floor", "Gold banked", "Seconds a floor" }, rows);
        }

        /// <summary>Each condition alone at each rank on the half-built manor family, greedy: mean floor cleared.</summary>
        public static string Depths(int runs)
        {
            var rows = new List<IEnumerable<string>>();
            rows.Add(new[] { "none", "0", BalanceReport.Number(Alone(PactConditionId.WhettedFangs, 0, runs).MeanDepth, "0.00") });
            foreach (var condition in PactCatalog.All)
            {
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    rows.Add(new[] { condition.Name, rank.ToString(), BalanceReport.Number(Alone(condition.Id, rank, runs).MeanDepth, "0.00") });
                }
            }

            return BalanceReport.Table(new[] { "Condition", "Rank", "Mean floor" }, rows);
        }

        /// <summary>The conditions that tax gold directly; a family swearing for income leaves them out.</summary>
        public static bool TaxesGold(PactConditionId id) => id == PactConditionId.GateToll || id == PactConditionId.SealedGate;

        private static string FloorSeconds(RunBatch batch)
        {
            var perFloor = batch.Runs.Select(r => r.Stats.Seconds / Math.Max(1, r.Floor - r.StartFloor + 1)).OrderBy(x => x).ToList();
            return BalanceReport.Number(perFloor.Average(), "0") + " (p75 " + BalanceReport.Number(perFloor[perFloor.Count * 3 / 4], "0") + ")";
        }

        public static RunBatch Late(Pact pact, PilotSkill skill, int runs) =>
            BalanceReport.Batch(Endgame(pact), skill, BotPolicy.Pushing(15), runs, BalanceReport.LateStartFloor);

        /// <summary>The pact's tables as markdown: the late family's bands by Blight, the perfect pilot, and the income curve.</summary>
        public static string Markdown(int runs, int families, int familyRuns, int measured)
        {
            var text = new StringBuilder();
            text.AppendLine("### Blight bands (late family, floor 10 to 15)").AppendLine();
            var rows = new List<IEnumerable<string>>();
            foreach (int blight in Levels)
            {
                var human = Late(blight, PilotSkill.Human, runs);
                var perfect = Late(blight, PilotSkill.Perfect, Math.Max(20, runs / 4));
                rows.Add(new[]
                {
                    blight.ToString(),
                    BalanceReport.Percent(human.Beats(BossId.ShadeKnight)),
                    BalanceReport.Percent(human.Beats(BossId.FirstKeeper)),
                    BalanceReport.Number(human.MeanDepth, "0.0"),
                    BalanceReport.Percent(perfect.Beats(BossId.FirstKeeper)),
                });
            }

            text.AppendLine(BalanceReport.Table(new[] { "Blight", "Human beats Shade Knight", "Human beats First Keeper", "Human mean floor", "Perfect beats First Keeper" }, rows));
            text.AppendLine("### Income by Blight (sensible families from the founder)").AppendLine();
            var income = new List<PactIncome>();
            foreach (int blight in new[] { 0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 16, 20 }) income.Add(Income(blight, PilotSkill.Human, families, familyRuns, measured));
            double baseline = income[0].Total;
            text.AppendLine(BalanceReport.Table(new[] { "Blight", "Run gold", "Bounty gold", "Gear value", "Bounty shards", "Escapes", "Total", "vs Blight 0" },
                income.Select(i => (IEnumerable<string>)new[]
                {
                    i.Blight.ToString(), BalanceReport.Number(i.RunGold, "0"), BalanceReport.Number(i.BountyGold, "0.0"), BalanceReport.Number(i.GearValue, "0.0"),
                    BalanceReport.Number(i.BountyShards, "0.0"), BalanceReport.Percent(i.EscapeRate), BalanceReport.Number(i.Total, "0"), BalanceReport.Delta(i.Total, baseline),
                })));
            return text.ToString();
        }
    }
}
