using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Simulation
{
    /// <summary>One run of a simulated family, as the economy tables see it.</summary>
    public sealed class FamilyRunLog
    {
        public int Index { get; internal set; }

        public HeroClassId HeroClass { get; internal set; }

        public int StartFloor { get; internal set; }

        public int Floor { get; internal set; }

        public bool Escaped { get; internal set; }

        /// <summary>What the wallet gained from the run: banked or vault gold, shade gold and feat gold.</summary>
        public int GoldGained { get; internal set; }

        /// <summary>The part of <see cref="GoldGained"/> paid by feats finished on this run.</summary>
        public int FeatGold { get; internal set; }

        /// <summary>Gold the run itself brought home: banked or vault gold and shade gold.</summary>
        public int RunGold => GoldGained - FeatGold;

        public double Seconds { get; internal set; }

        /// <summary>Play time from the family's first run to the end of this one, time between runs included.</summary>
        public double TotalSeconds { get; internal set; }

        /// <summary>Gold spent on the manor so far.</summary>
        public int ManorSpent { get; internal set; }
    }

    /// <summary>A family played from its founder: every run, and when the manor was finished.</summary>
    public sealed class FamilySimulation
    {
        internal FamilySimulation(Progression progression, List<FamilyRunLog> runs, int? runsToFinish)
        {
            Progression = progression;
            Runs = runs;
            RunsToFinishManor = runsToFinish;
        }

        public Progression Progression { get; }

        public IReadOnlyList<FamilyRunLog> Runs { get; }

        /// <summary>Runs played when the last building level and class were bought; null if never.</summary>
        public int? RunsToFinishManor { get; }

        /// <summary>Hours played when the manor was finished; null if never.</summary>
        public double? HoursToFinishManor => RunsToFinishManor.HasValue ? Runs[RunsToFinishManor.Value - 1].TotalSeconds / 3600 : (double?)null;
    }

    /// <summary>
    /// Plays a whole family through <see cref="Progression"/>: each heir runs
    /// the Bloodline den with a pilot and a <see cref="BotPolicy"/>, the report
    /// is recorded, the first child offered is chosen, and the wallet is spent
    /// greedily on the cheapest building level or class it can afford. With
    /// the Map Room built, a run starts at the deepest opened floor the
    /// family has already walked up to.
    /// </summary>
    public static class FamilySimulator
    {
        public static FamilySimulation Play(ulong seed, PilotSkill skill, BotPolicy policy, int maxRuns, bool stopWhenManorDone = false)
        {
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (maxRuns < 1) throw new ArgumentOutOfRangeException(nameof(maxRuns));

            var family = new SeededRandom(seed);
            var progression = Progression.NewGame(family);
            var runs = new List<FamilyRunLog>();
            int spent = 0;
            int? finished = null;
            double clock = 0;
            for (int i = 0; i < maxRuns; i++)
            {
                if (progression.NeedsHeir)
                {
                    progression.OfferChildren(family);
                    progression.ChooseHeir(0);
                }

                int start = StartFloor(progression);
                var setup = RunSetup.ForFamily(progression, GameModeId.Bloodline, seed * 7919UL + (ulong)i, start);
                var run = RunSimulator.Simulate(setup, skill, policy, seed * 104729UL + (ulong)i);
                var heroClass = progression.Bloodline.Current.Class;
                int before = progression.Wallet;
                var summary = progression.Record(run.Report);
                int gained = progression.Wallet - before;
                spent += SpendGreedily(progression);
                clock += run.Seconds + BetweenRunsSeconds;
                runs.Add(new FamilyRunLog
                {
                    Index = i + 1,
                    HeroClass = heroClass,
                    StartFloor = start,
                    Floor = run.Floor,
                    Escaped = run.Escaped,
                    GoldGained = gained,
                    FeatGold = summary.FeatGold,
                    Seconds = run.Seconds,
                    TotalSeconds = clock,
                    ManorSpent = spent,
                });

                if (!finished.HasValue && IsManorDone(progression.Manor))
                {
                    finished = i + 1;
                    if (stopWhenManorDone) break;
                }
            }

            return new FamilySimulation(progression, runs, finished);
        }

        /// <summary>Time between two runs: the story card, the family tree, choosing a child, the manor.</summary>
        public const double BetweenRunsSeconds = 45;

        /// <summary>Total gold of every building level and class unlock.</summary>
        public static int ManorTotal => ManorCatalog.TotalCost();

        /// <summary>The deepest floor the Map Room opens that the family has already walked up to.</summary>
        private static int StartFloor(Progression progression)
        {
            int best = 1;
            foreach (int floor in progression.StartFloors)
            {
                if (floor > best && floor <= progression.DeepestFloor + 1) best = floor;
            }

            return best;
        }

        /// <summary>Buys the cheapest affordable building level or class until nothing fits. Returns gold spent.</summary>
        private static int SpendGreedily(Progression progression)
        {
            int spent = 0;
            while (true)
            {
                int bestCost = int.MaxValue;
                BuildingId? building = null;
                HeroClassId? heroClass = null;
                foreach (var info in ManorCatalog.All)
                {
                    if (info.Id == BuildingId.Barracks || progression.CheckBuild(info.Id) != BuildCheck.Ok) continue;
                    int cost = progression.Manor.NextCost(info.Id).Value;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        building = info.Id;
                        heroClass = null;
                    }
                }

                foreach (var info in HeroClassCatalog.All)
                {
                    if (progression.CheckUnlock(info.Id) != BuildCheck.Ok) continue;
                    int cost = progression.Manor.NextCost(info.Id).Value;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        heroClass = info.Id;
                        building = null;
                    }
                }

                if (building.HasValue && progression.TryBuild(building.Value)) spent += bestCost;
                else if (heroClass.HasValue && progression.TryUnlock(heroClass.Value)) spent += bestCost;
                else return spent;
            }
        }

        private static bool IsManorDone(Manor manor)
        {
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id != BuildingId.Barracks && !manor.IsMaxed(info.Id)) return false;
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (!manor.IsUnlocked(info.Id)) return false;
            }

            return true;
        }
    }
}
