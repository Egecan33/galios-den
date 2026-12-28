using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// What happened inside one run, counted by the run as it goes. Feats,
    /// the codex and the lifetime stats are worked out from this alone, so
    /// the run never needs to know about any of them.
    /// </summary>
    public sealed class RunStats
    {
        /// <summary>Enemies defeated, bosses included.</summary>
        public int Kills { get; set; }

        /// <summary>Bosses defeated in order. A boss met twice (the Deep) appears twice.</summary>
        public List<BossId> BossesDefeated { get; } = new List<BossId>();

        /// <summary>Ids (<see cref="EnemyDefinition.Id"/>) of every enemy met, for the bestiary.</summary>
        public List<string> EnemiesMet { get; } = new List<string>();

        /// <summary>Fights per Codex key this run (every meeting counts, for the Codex's knowledge).</summary>
        public Dictionary<string, int> Meetings { get; } = new Dictionary<string, int>();

        public void Meet(string key)
        {
            Meetings.TryGetValue(key, out int n);
            Meetings[key] = n + 1;
        }

        /// <summary>Ids of every enemy defeated; the One-Hit Monk's feat reads it.</summary>
        public List<string> EnemiesDefeated { get; } = new List<string>();

        /// <summary>Ids of the commons met as elites, for the codex's elite pages.</summary>
        public List<string> ElitesMet { get; } = new List<string>();

        /// <summary>
        /// Heir ids of the Fallen Kin beaten this run. Recording the run lays
        /// each to rest and pays back 25% of the gold that heir lost.
        /// </summary>
        public List<int> ShadesLaidToRest { get; } = new List<int>();

        /// <summary>Gear taken back from bodies by the shades laid to rest this run (also in <see cref="GearFound"/>, carried until banked).</summary>
        public List<GearRecovery> GearRecoveries { get; } = new List<GearRecovery>();

        /// <summary>Every Perfect verdict: parries, dodges, chain beats, weak spots, minigames.</summary>
        public int Perfects { get; set; }

        /// <summary>Longest run of Perfect verdicts with nothing worse in between.</summary>
        public int LongestPerfectStreak { get; set; }

        /// <summary>Enemy attacks parried, Perfect or Good.</summary>
        public int Parries { get; set; }

        public int PerfectParries { get; set; }

        /// <summary>Enemy attacks dodged.</summary>
        public int Dodges { get; set; }

        /// <summary>Counters earned by parrying a whole combo.</summary>
        public int Counters { get; set; }

        /// <summary>Attack-chain beats hit Perfect (crits).</summary>
        public int PerfectChainBeats { get; set; }

        /// <summary>Floors cleared this run (a floor counts when its last slot is done).</summary>
        public int FloorsCleared { get; set; }

        /// <summary>Enemy attacks that got through.</summary>
        public int HitsTaken { get; set; }

        /// <summary>The first item a kill dropped this run (<see cref="GearDrops.FirstKillDrops"/>): a fall still sends it home.</summary>
        public GearItem FirstFind { get; set; }

        /// <summary>Gold kills paid this run (potions turned to gold included), for the economy ledger.</summary>
        public int KillGold { get; set; }

        /// <summary>Gold event rooms paid this run.</summary>
        public int RoomGold { get; set; }

        /// <summary>Health and rage potions found this run (kills, rooms and events), kept in the satchel.</summary>
        public int PotionsFound { get; set; }

        /// <summary>Potions drunk this run.</summary>
        public int PotionsDrunk { get; set; }

        /// <summary>Patterns met this run, for the codex.</summary>
        public List<PatternId> PatternsMet { get; } = new List<PatternId>();

        /// <summary>Patterns answered Perfect at least once this run.</summary>
        public List<PatternId> PatternsPerfected { get; } = new List<PatternId>();

        public List<MinigameId> MinigamesPlayed { get; } = new List<MinigameId>();

        /// <summary>Minigames cleared Perfect this run.</summary>
        public List<MinigameId> MinigamesPerfected { get; } = new List<MinigameId>();

        /// <summary>
        /// Gear dropped this run, in order. Carried like gold: the stash gets
        /// it only when the run is escaped; a fall loses it.
        /// </summary>
        public List<GearItem> GearFound { get; } = new List<GearItem>();

        /// <summary>Elites defeated this run (the deeds and the House Rank read it).</summary>
        public int ElitesDefeated { get; set; }

        /// <summary>Event rooms cleared without a miss this run.</summary>
        public int RoomsWon { get; set; }

        /// <summary>Silver Tongue bargains struck.</summary>
        public int Bargains { get; set; }

        /// <summary>Time spent fighting and in rooms, for the Boss Rush score.</summary>
        public double Seconds { get; set; }

        public int DistinctBossesDefeated => new HashSet<BossId>(BossesDefeated).Count;

        public bool BeatFirstKeeper => BossesDefeated.Contains(BossId.FirstKeeper);
    }

    /// <summary>
    /// The end of one run, as the game hands it to <see cref="Progression.Record(RunReport)"/>.
    /// The integrator fills it from the run; everything else is derived.
    /// </summary>
    public sealed class RunReport
    {
        public GameModeId Mode { get; set; } = GameModeId.Bloodline;

        public RunOutcome Outcome { get; set; }

        /// <summary>The floor the run ended on.</summary>
        public int Floor { get; set; } = 1;

        /// <summary>Gold on the hero when the run ended: banked on an escape, lost on a fall but for the vault's share.</summary>
        public int GoldCarried { get; set; }

        /// <summary>Display name of whoever ended a fall ("The Hexmother"); null on an escape.</summary>
        public string KillerName { get; set; }

        /// <summary>The Daily Den's date as yyyymmdd (see <see cref="DailyDen.DateKey"/>); 0 in other modes.</summary>
        public int DailyDate { get; set; }

        public RunStats Stats { get; } = new RunStats();

        /// <summary>The pact the run was sworn under (empty for none). Leaderboards multiply scores by <see cref="PactRules.ScoreMultiplier"/> of its Blight.</summary>
        public Pact Pact { get; set; } = new Pact();

        /// <summary>The run's Blight level.</summary>
        public int Blight => Pact?.Blight ?? 0;

        /// <summary>The Gate's Toll: gold the gate kept on the way out (already taken from <see cref="GoldCarried"/>).</summary>
        public int GateToll { get; set; }

        /// <summary>
        /// Times this descent was continued from a saved snapshot after the game
        /// was closed. The run counts in full (Daily Den, boards, feats); the
        /// count is shown on the summary and kept beside board entries.
        /// </summary>
        public int Resumes { get; set; }

        /// <summary>Gear found in the run (the same list as <see cref="RunStats.GearFound"/>).</summary>
        public IReadOnlyList<GearItem> GearFound => Stats.GearFound;

        /// <summary>
        /// A report from the old <see cref="RunResult"/>, for code that has not
        /// moved to the new run yet; the stats beyond kills are left empty.
        /// </summary>
        public static RunReport From(RunResult result, GameModeId mode = GameModeId.Bloodline)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            var report = new RunReport
            {
                Mode = mode,
                Outcome = result.Outcome,
                Floor = Math.Max(1, result.Floor),
                GoldCarried = result.GoldBanked + result.GoldLost,
            };
            report.Stats.Kills = result.Kills;
            return report;
        }
    }

    /// <summary>What <see cref="Progression.Record(RunReport)"/> changed, for the result screen.</summary>
    public sealed class RunSummary
    {
        internal RunSummary()
        {
        }

        public GameModeId Mode { get; internal set; }

        /// <summary>The heir whose story ended; null in modes that do not end heirs.</summary>
        public Heir Heir { get; internal set; }

        /// <summary>The heir's story sentence; null when no heir ended.</summary>
        public string Story { get; internal set; }

        public int GoldCarried { get; internal set; }

        /// <summary>Gold that reached the wallet from the run (an escape's haul, or the vault's share of a fall).</summary>
        public int GoldBanked { get; internal set; }

        /// <summary>The Family Vault's share of a fall, part of <see cref="GoldBanked"/>.</summary>
        public int VaultKept { get; internal set; }

        public int GoldLost { get; internal set; }

        /// <summary>The run's score in its mode (see <see cref="ModeCatalog.Score"/>).</summary>
        public int Score { get; internal set; }

        public bool NewBestScore { get; internal set; }

        public bool NewDeepestFloor { get; internal set; }

        public bool NewDailyBest { get; internal set; }

        public IReadOnlyList<HeirloomId> NewHeirlooms { get; internal set; } = Array.Empty<HeirloomId>();

        public IReadOnlyList<FeatId> NewFeats { get; internal set; } = Array.Empty<FeatId>();

        /// <summary>Gold from the new feats, already in the wallet.</summary>
        public int FeatGold { get; internal set; }

        public IReadOnlyList<GameModeId> ModesUnlocked { get; internal set; } = Array.Empty<GameModeId>();

        public bool CursesUnlocked { get; internal set; }

        /// <summary>The next heir must be chosen before the next run.</summary>
        public bool ChildrenAwait { get; internal set; }

        /// <summary>"Meanwhile at the manor": what the years of this descent brought. Empty outside a Bloodline run.</summary>
        public IReadOnlyList<ChronicleEvent> Chronicle { get; internal set; } = Array.Empty<ChronicleEvent>();

        /// <summary>Years that passed at the manor with this descent (0 outside a Bloodline run).</summary>
        public int YearsPassed { get; internal set; }

        /// <summary>One sentence about someone of the house this run settled a score for, or shared a door with; null when there is nothing to say.</summary>
        public string Echo { get; internal set; }

        /// <summary>The page of the Hexmother's ledger found with this descent; null when none was.</summary>
        public Story.LedgerPage Page { get; internal set; }

        /// <summary>The year of the house once they passed.</summary>
        public int Year { get; internal set; }

        /// <summary>
        /// One line for the run summary: how many years passed and what they
        /// brought ("4 years pass at home: it is Year 13. 1 birth, 1 wedding."),
        /// so the jump in the Hall's year is never a surprise; null when no years passed.
        /// </summary>
        public string YearsLine => ChronicleDigest.Line(YearsPassed, Year, Chronicle);

        /// <summary>Fallen Kin laid to rest by this run, oldest first.</summary>
        public IReadOnlyList<Heir> ShadesLaidToRest { get; internal set; } = Array.Empty<Heir>();

        /// <summary>Gold the laid shades returned to the wallet (25% of what each lost).</summary>
        public int ShadeGold { get; internal set; }

        /// <summary>This run beat the First Keeper for the first time and ended the family's saga.</summary>
        public bool SagaEnded { get; internal set; }

        /// <summary>Bosses this run beat for the first time in the family's history.</summary>
        public IReadOnlyList<BossId> FirstFalls { get; internal set; } = Array.Empty<BossId>();

        /// <summary>Gear that reached the stash (an escape); duplicates are in here too, flagged, already turned into shards.</summary>
        public IReadOnlyList<GearGrant> GearBanked { get; internal set; } = Array.Empty<GearGrant>();

        /// <summary>On a fall, the run's first find, sent home anyway (also the one entry of <see cref="GearBanked"/>); null otherwise.</summary>
        public GearGrant FirstFindKept { get; internal set; }

        /// <summary>Gear the run found and lost to a fall.</summary>
        public IReadOnlyList<GearItem> GearLost { get; internal set; } = Array.Empty<GearItem>();

        /// <summary>Worn items that wore down to 0 on this run: they give nothing until repaired.</summary>
        public IReadOnlyList<GearItem> GearBroke { get; internal set; } = Array.Empty<GearItem>();

        /// <summary>Worn items a fall left on the body (not the loot carried: that is <see cref="GearLost"/>).</summary>
        public IReadOnlyList<GearItem> GearLeftEquipped { get; internal set; } = Array.Empty<GearItem>();

        /// <summary>The body a fall left: everything lost, with the floor; null when nothing was left.</summary>
        public GearBody GearBody { get; internal set; }

        /// <summary>Gear taken back from the bodies of the shades laid to rest (carried: banked on an escape, left on the new body after a fall).</summary>
        public IReadOnlyList<GearRecovery> GearRecovered { get; internal set; } = Array.Empty<GearRecovery>();

        /// <summary>Shards from the duplicates among <see cref="GearBanked"/>.</summary>
        public int GearShards { get; internal set; }

        /// <summary>What the live side made of the run: Renown, ranks, deeds, board entries.</summary>
        public GaliosDen.Core.Live.LiveRunResult Live { get; internal set; } = GaliosDen.Core.Live.LiveRunResult.Empty;

        // The Pact of Damnation

        /// <summary>The pact the run was sworn under (empty for none).</summary>
        public Pact Pact { get; internal set; } = new Pact();

        /// <summary>The run's Blight level.</summary>
        public int Blight => Pact.Blight;

        /// <summary>The leaderboard multiplier for this run's Blight (1 + 0.1 per point).</summary>
        public double ScoreMultiplier => PactRules.ScoreMultiplier(Blight);

        /// <summary>Gold the gate kept on the way out (The Gate's Toll).</summary>
        public int GateToll { get; internal set; }

        /// <summary>Bounties this run paid (gold and shards already in the family's hands).</summary>
        public IReadOnlyList<PactBounty> Bounties { get; internal set; } = Array.Empty<PactBounty>();

        /// <summary>Blight milestones reached by this run: titles and trophies.</summary>
        public IReadOnlyList<PactMilestone> NewMilestones { get; internal set; } = Array.Empty<PactMilestone>();

        /// <summary>Bosses this run felled at a new highest Blight for the heir's class.</summary>
        public IReadOnlyList<BossId> NewRecords { get; internal set; } = Array.Empty<BossId>();

        /// <summary>The pact opened with this run (the first fall of the Gatekeeper).</summary>
        public bool PactOpened { get; internal set; }

        /// <summary>Conditions this run's first boss kills unlocked (the pact's first ones included).</summary>
        public IReadOnlyList<PactConditionId> ConditionsUnlocked { get; internal set; } = Array.Empty<PactConditionId>();
    }
}
