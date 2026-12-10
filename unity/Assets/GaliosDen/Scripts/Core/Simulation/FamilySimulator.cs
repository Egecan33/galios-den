using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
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

        /// <summary>Gold spent at the shrine after this run (0 when the family does not use it).</summary>
        public int ShrineGold { get; internal set; }

        /// <summary>Dowries paid for arranged matches so far.</summary>
        public int Dowries { get; internal set; }

        /// <summary>People alive after the run's years passed (blood and married in).</summary>
        public int Living { get; internal set; }

        /// <summary>Everyone in the tree after the run.</summary>
        public int People { get; internal set; }

        /// <summary>The house's calendar after the run.</summary>
        public int Year { get; internal set; }

        /// <summary>Might of the heir who ran, in percent, after the run (veteran seasons included).</summary>
        public int Might { get; internal set; }

        /// <summary>Gold spent repairing worn gear after this run.</summary>
        public int RepairGold { get; internal set; }

        /// <summary>Gold from selling spare gear after this run.</summary>
        public int SellGold { get; internal set; }

        /// <summary>Shards from salvaging spare gear after this run.</summary>
        public int SalvagedShards { get; internal set; }

        /// <summary>Items a fall left on the heir's body (carried loot and worn items).</summary>
        public int LeftOnBody { get; internal set; }

        /// <summary>Items a shade laid to rest gave back on this run.</summary>
        public int Recovered { get; internal set; }

        /// <summary>Worn items that broke on this run.</summary>
        public int Broken { get; internal set; }

        /// <summary>Pieces of gear the run found, banked or not.</summary>
        public int GearFound { get; internal set; }

        /// <summary>Pieces of gear that reached the stash (new or duplicate); 0 on a fall.</summary>
        public int GearBanked { get; internal set; }

        /// <summary>Power points of the equipped loadout after this run's spending.</summary>
        public double GearPower { get; internal set; }

        /// <summary>Mean item level of the worn gear (0 to 5), 0 with nothing worn.</summary>
        public double GearLevel { get; internal set; }

        /// <summary>Mean rarity of the worn gear (0 Common to 4 Legendary).</summary>
        public double GearRarity { get; internal set; }

        /// <summary>Shards held after this run's spending.</summary>
        public int Shards { get; internal set; }

        /// <summary>Items owned after this run.</summary>
        public int StashSize { get; internal set; }

        /// <summary>Shards from the duplicates this run banked.</summary>
        public int GearShards { get; internal set; }

        // ---------- The economy ledger's detail ----------

        /// <summary>Gold kills paid inside the den (before a fall took it).</summary>
        public int KillGold { get; internal set; }

        /// <summary>Gold event rooms paid inside the den.</summary>
        public int RoomGold { get; internal set; }

        /// <summary>Gold den events paid inside the den, less what they took.</summary>
        public int EventGold { get; internal set; }

        /// <summary>Gold on the heir when the run ended.</summary>
        public int Carried { get; internal set; }

        /// <summary>The Family Vault's share of a fall.</summary>
        public int VaultKept { get; internal set; }

        /// <summary>Gold the laid shades returned.</summary>
        public int ShadeGold { get; internal set; }

        /// <summary>The wallet as the family walked back into the Hall (before any spending).</summary>
        public int WalletAtReturn { get; internal set; }

        /// <summary>The wallet after this return's spending.</summary>
        public int WalletAfter { get; internal set; }

        /// <summary>Manor levels and classes bought on this return, by price.</summary>
        public List<int> ManorBought { get; } = new List<int>();

        /// <summary>The cheapest Manor step still open after this return's spending (building or class); 0 when the Manor is done.</summary>
        public int CheapestManorLeft { get; internal set; }

        /// <summary>The Pact of Damnation is open after this run (the Bone Colossus has fallen in Bloodline).</summary>
        public bool PactOpen { get; internal set; }

        /// <summary>Different shiny items the family has held by the end of this run (drops, the shrine, packs).</summary>
        public int ShinyHeld { get; internal set; }

        /// <summary>Rarities of the items that reached the stash this run (duplicates included).</summary>
        public List<GearRarity> BankedRarities { get; } = new List<GearRarity>();

        /// <summary>Banked items that were copies of an owned item and became shards.</summary>
        public int Duplicates { get; internal set; }

        /// <summary>Item levels bought with shards after this run.</summary>
        public int LevelsGained { get; internal set; }

        /// <summary>Shards spent on levels after this run.</summary>
        public int ShardsSpent { get; internal set; }

        /// <summary>Slots wearing something after this return.</summary>
        public int SlotsFilled { get; internal set; }

        /// <summary>Potions found and drunk in the den.</summary>
        public int PotionsFound { get; internal set; }

        public int PotionsDrunk { get; internal set; }

        /// <summary>Gold every repair of the worn gear would have cost at this return (paid or not).</summary>
        public int RepairBill { get; internal set; }

        /// <summary>Legacy boon steps the family owns after this run's shopping.</summary>
        public int LegacySteps { get; internal set; }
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
        /// <summary>The descent after which every legacy boon was maxed; null when it never was.</summary>
        public int? RunsToFinishLegacy => Runs.FirstOrDefault(r => r.LegacySteps >= LegacyCatalog.All.Sum(b => b.MaxSteps))?.Index;

        public double? HoursToFinishManor => RunsToFinishManor.HasValue ? Runs[RunsToFinishManor.Value - 1].TotalSeconds / 3600 : (double?)null;
    }

    /// <summary>
    /// Plays a whole family through <see cref="Progression"/>: each heir runs
    /// the Bloodline den with a pilot and a <see cref="BotPolicy"/>, the report
    /// is recorded, <see cref="FamilyBot"/> sends the strongest living adult
    /// down and arranges matches, and the wallet is spent
    /// greedily on the cheapest building level or class it can afford. With
    /// the Map Room built, a run starts at the deepest opened floor the
    /// family has already walked up to.
    /// <para>
    /// The shrine competes with the manor for gold: a family with a
    /// <c>shrineShare</c> sets that share of every run's income aside, buys a
    /// ten-pull whenever the set-aside gold covers one, wears the best gear
    /// it owns and levels the worn items with its shards. The manor never
    /// touches the set-aside gold.
    /// </para>
    /// </summary>
    public static class FamilySimulator
    {
        /// <param name="afterRecord">Called after each run is recorded, before the family spends: the live economy uses it to claim deeds and gifts.</param>
        /// <param name="matureShrineShare">With a value of 0 or more, the share of income set aside for the shrine once the Manor is finished (nothing else is left to buy).</param>
        public static FamilySimulation Play(ulong seed, PilotSkill skill, BotPolicy policy, int maxRuns, bool stopWhenManorDone = false, double shrineShare = 0,
            Action<Progression, int, RunSummary> afterRecord = null, Action<Progression> founded = null)
            => Play(seed, skill, policy, maxRuns, null, stopWhenManorDone, shrineShare, afterRecord, founded);

        /// <summary>
        /// As above, and before every run the family swears the pact
        /// <paramref name="pactFor"/> picks (null swears none), so the
        /// economy tables can measure Blight.
        /// </summary>
        public static FamilySimulation Play(ulong seed, PilotSkill skill, BotPolicy policy, int maxRuns, Func<Progression, Pact> pactFor, bool stopWhenManorDone = false, double shrineShare = 0,
            Action<Progression, int, RunSummary> afterRecord = null, Action<Progression> founded = null, double matureShrineShare = -1)
        {
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (maxRuns < 1) throw new ArgumentOutOfRangeException(nameof(maxRuns));

            var family = new SeededRandom(seed);
            var progression = Progression.NewGame(family);
            founded?.Invoke(progression);
            var runs = new List<FamilyRunLog>();
            int spent = 0;
            double budget = 0;
            var shrineRandom = new SeededRandom(seed * 31UL + 5);
            int? finished = null;
            double clock = 0;
            int dowries = 0;
            for (int i = 0; i < maxRuns; i++)
            {
                if (progression.NeedsHeir) FamilyBot.SendStrongest(progression);
                dowries += FamilyBot.ArrangeMatches(progression, (int)Math.Ceiling(budget));

                if (pactFor != null) progression.Swear(pactFor(progression));
                int start = StartFloor(progression);
                var setup = RunSetup.ForFamily(progression, GameModeId.Bloodline, seed * 7919UL + (ulong)i, start);
                var run = RunSimulator.Simulate(setup, skill, policy, seed * 104729UL + (ulong)i);
                var heroClass = progression.Bloodline.Current.Class;
                int before = progression.Wallet;
                var summary = progression.Record(run.Report);
                int gained = progression.Wallet - before;
                afterRecord?.Invoke(progression, i, summary);
                budget += (finished.HasValue && matureShrineShare >= 0 ? matureShrineShare : shrineShare) * gained;
                int shrineGold = 0;
                while (budget >= ShrineTuning.TenPullCost && progression.PullShrine(ShrineTuning.TenPulls, shrineRandom) != null)
                {
                    budget -= ShrineTuning.TenPullCost;
                    shrineGold += ShrineTuning.TenPullCost;
                }

                int walletAtReturn = progression.Wallet;
                int repairBill = progression.RepairAllCost;
                var care = DressUp(progression, (int)Math.Ceiling(budget));
                var bought = new List<int>();
                spent += SpendGreedily(progression, (int)Math.Ceiling(budget), bought);
                BuyLegacy(progression);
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
                    ShrineGold = shrineGold,
                    Dowries = dowries,
                    Living = progression.Bloodline.Living.Count,
                    People = progression.Bloodline.All.Count,
                    Year = progression.Year,
                    Might = progression.Might(progression.Bloodline.Current),
                    RepairGold = care.Repair,
                    SellGold = care.Sold,
                    SalvagedShards = care.Salvaged,
                    Broken = summary.GearBroke.Count,
                    LeftOnBody = summary.GearBody == null ? 0 : summary.GearBody.Count,
                    Recovered = summary.GearRecovered.Sum(r => r.Items.Count),
                    GearFound = run.Report.GearFound.Count,
                    GearBanked = summary.GearBanked.Count,
                    GearPower = progression.BuildProfile().Gear.Power,
                    GearLevel = Mean(progression.Gear.Loadout, item => item.Level),
                    GearRarity = Mean(progression.Gear.Loadout, item => (int)item.Rarity),
                    Shards = progression.Gear.Shards,
                    StashSize = progression.Gear.Stash.Count,
                    GearShards = summary.GearShards,
                    KillGold = run.Stats.KillGold,
                    RoomGold = run.Stats.RoomGold,
                    EventGold = run.EventGold,
                    Carried = summary.GoldCarried,
                    VaultKept = summary.VaultKept,
                    ShadeGold = summary.ShadeGold,
                    WalletAtReturn = walletAtReturn,
                    WalletAfter = progression.Wallet,
                    PactOpen = progression.PactOpen,
                    ShinyHeld = progression.Codex.ShinyFound,
                    CheapestManorLeft = CheapestManorStep(progression),
                    Duplicates = summary.GearBanked.Count(g => g.IsDuplicate),
                    LevelsGained = care.Levels,
                    ShardsSpent = care.ShardsSpent,
                    SlotsFilled = progression.Gear.Loadout.Count,
                    PotionsFound = run.Stats.PotionsFound,
                    PotionsDrunk = run.Stats.PotionsDrunk,
                    RepairBill = repairBill,
                    LegacySteps = progression.Legacy.TotalSteps,
                });
                runs[runs.Count - 1].ManorBought.AddRange(bought);
                runs[runs.Count - 1].BankedRarities.AddRange(summary.GearBanked.Select(g => g.Item.Rarity));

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
        private static int SpendGreedily(Progression progression, int reserve = 0, List<int> bought = null)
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
                    if (cost > progression.Wallet - reserve) continue;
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
                    if (cost > progression.Wallet - reserve) continue;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        heroClass = info.Id;
                        building = null;
                    }
                }

                if ((building.HasValue && progression.TryBuild(building.Value)) || (heroClass.HasValue && progression.TryUnlock(heroClass.Value)))
                {
                    spent += bestCost;
                    bought?.Add(bestCost);
                }
                else return spent;
            }
        }

        /// <summary>Buys the cheapest legacy step the points allow until none fits.</summary>
        public static void BuyLegacy(Progression progression)
        {
            while (true)
            {
                LegacyBoonId? cheapest = null;
                int best = int.MaxValue;
                foreach (var boon in LegacyCatalog.All)
                {
                    if (progression.CheckLegacy(boon.Id) != LegacyCheck.Ok) continue;
                    int cost = progression.Legacy.NextCost(boon.Id).Value;
                    if (cost < best)
                    {
                        best = cost;
                        cheapest = boon.Id;
                    }
                }

                if (!cheapest.HasValue || !progression.TryLegacy(cheapest.Value)) return;
            }
        }

        /// <summary>The cheapest Manor step the family could still buy (gold aside), 0 when nothing is left.</summary>
        private static int CheapestManorStep(Progression progression)
        {
            int best = 0;
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                var check = progression.CheckBuild(info.Id);
                if (check != BuildCheck.Ok && check != BuildCheck.NeedsGold) continue;
                int cost = progression.Manor.NextCost(info.Id).Value;
                if (best == 0 || cost < best) best = cost;
            }

            foreach (var info in HeroClassCatalog.All)
            {
                var check = progression.CheckUnlock(info.Id);
                if (check != BuildCheck.Ok && check != BuildCheck.NeedsGold) continue;
                int cost = progression.Manor.NextCost(info.Id).Value;
                if (best == 0 || cost < best) best = cost;
            }

            return best;
        }

        private static double Mean(IReadOnlyList<GearItem> items, Func<GearItem, int> value)
        {
            if (items.Count == 0) return 0;
            double total = 0;
            foreach (var item in items) total += value(item);
            return total / items.Count;
        }

        /// <summary>What a sensible player did with gear between two runs.</summary>
        private struct Care
        {
            public int Repair;
            public int Sold;
            public int Salvaged;
            public int Levels;
            public int ShardsSpent;
        }

        /// <summary>
        /// Wears the best owned gear, sells the spare Commons and Uncommons,
        /// salvages the other spares, repairs what is worn (out of the gold above
        /// <paramref name="reserve"/>), then spends shards on the worn items'
        /// levels, cheapest first.
        /// </summary>
        private static Care DressUp(Progression progression, int reserve)
        {
            var care = new Care();
            progression.EquipBest();
            foreach (var slot in GearSlots.All)
            {
                // One backup per slot stays in the stash (a fall can take the worn item); the rest are junk.
                var spares = new List<GearItem>();
                foreach (var item in progression.Gear.Stash)
                {
                    if (item.Slot == slot && !progression.Gear.IsEquipped(item)) spares.Add(item);
                }

                spares.Sort((a, b) => b.Power.CompareTo(a.Power));
                for (int i = 1; i < spares.Count; i++)
                {
                    // Commons and Uncommons are sold, unless the worn gear is waiting on shards for a level.
                    if (spares[i].Rarity <= GearRarity.Uncommon && !ShortOfShards(progression)) care.Sold += Math.Max(0, progression.Sell(spares[i]));
                    else care.Salvaged += Math.Max(0, progression.Salvage(spares[i]));
                }
            }

            var worn = new List<GearItem>(progression.Gear.Loadout);
            worn.Sort((a, b) => a.RepairCost.CompareTo(b.RepairCost));
            foreach (var item in worn)
            {
                int cost = item.RepairCost;
                if (cost <= 0 || cost > progression.Wallet - reserve) continue;
                if (progression.Repair(item)) care.Repair += cost;
            }

            while (true)
            {
                GearItem cheapest = null;
                foreach (var item in progression.Gear.Loadout)
                {
                    if (progression.CheckLevelUp(item) != GearCheck.Ok) continue;
                    if (cheapest == null || item.NextLevelCost.Value < cheapest.NextLevelCost.Value) cheapest = item;
                }

                if (cheapest == null) return care;
                int price = cheapest.NextLevelCost.Value;
                if (!progression.TryLevelUp(cheapest)) return care;
                care.Levels++;
                care.ShardsSpent += price;
            }
        }

        /// <summary>True when some worn item could take a level but the shards fall short.</summary>
        private static bool ShortOfShards(Progression progression)
        {
            foreach (var item in progression.Gear.Loadout)
            {
                if (progression.CheckLevelUp(item) == GearCheck.NeedsShards) return true;
            }

            return false;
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
