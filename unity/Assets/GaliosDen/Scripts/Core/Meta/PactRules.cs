using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The numbers behind every pact rule and reward (unity/DESIGN.md, "Pact of Damnation").</summary>
    public static class PactTuning
    {
        public const double EnemyDamagePerRank = 0.06;
        public const double EnemyHpPerRank = 0.08;
        public static readonly double[] PotionHealScales = { 1, 1, 0.7, 0.5 };
        public static readonly int[] FewerPotions = { 0, 1, 1, 1 };
        public const double MaxHpPerRank = 0.06;
        public static readonly double[] GateKeeps = { 1, 0.85, 0.7 };
        public const double TempoPerRank = 0.03;
        public const double WindowPerRank = 0.05;

        /// <summary>Forked Tongues: chance per rank that a combo hides one more attack, a Feint.</summary>
        public const double ExtraFeintPerRank = 1.0 / 3;
        public const double FalseRingChance = 0.25;
        public const double RustWearScale = 2;
        public static readonly double[] GoodBlowScales = { 1, 0.65, 0.45 };

        /// <summary>Gilded Host: elites from this floor, and this often in all on the fourth slot; at rank 2 the second slot too, this often.</summary>
        public const int EliteFirstFloor = 2;
        public const int ElitePercent = 75;
        public const int SecondElitePercent = 50;
        public const int SecondEliteSlot = 2;

        /// <summary>Wardens' Wrath 2: the boss heals this share of its max health as its pact phase starts.</summary>
        public const double WardenRallyShare = 0.2;

        /// <summary>Blood Fury: foes rage under this share of their health.</summary>
        public const double FuryBelowHp = 0.5;
        public const double FuryDamagePerRank = 0.25;
        public const int FuryComboBonus = 1;

        /// <summary>Sands of the Floor: seconds on a floor before the sand runs out, by rank, and the health each enemy turn costs after.</summary>
        public static readonly double[] SandSeconds = { 0, 90, 70 };
        public const double SandHpShare = 0.03;

        // Rewards.

        /// <summary>Gold carried rises 10% per Blight point, up to +35% (reached at Blight 4): even a flawless player earns at most a third more.</summary>
        public const double GoldPerBlight = 0.1;
        public const double GoldBonusCap = 0.35;

        /// <summary>Gear drops lean rarer by 3% per Blight point, up to 30% (Blight 10).</summary>
        public const double LootShiftPerBlight = 0.03;
        public const double LootShiftCap = 0.3;

        /// <summary>A leaderboard score is multiplied by 1 + 0.1 per Blight point.</summary>
        public const double ScorePerBlight = 0.1;
    }

    /// <summary>A one-time prize for felling a boss at a Blight threshold.</summary>
    public sealed class PactBounty
    {
        internal PactBounty(BossId boss, int threshold, int gold, int shards, int sigils)
        {
            Boss = boss;
            Threshold = threshold;
            Gold = gold;
            Shards = shards;
            Sigils = sigils;
        }

        public BossId Boss { get; }

        /// <summary>The Blight threshold the bounty belongs to (2, 4 ... 20, 25 ... 50).</summary>
        public int Threshold { get; }

        public int Gold { get; }

        public int Shards { get; }

        /// <summary>
        /// Sigils, the live side's cosmetic currency; <see cref="PactRewards.Pay(Progression, PactBounty)"/>
        /// grants them through the live reward door.
        /// </summary>
        public int Sigils { get; }

        /// <summary>Save key: "Galio:10".</summary>
        public string Key => PactRules.BountyKey(Boss, Threshold);
    }

    /// <summary>A Blight milestone: a title and a trophy in the Hall.</summary>
    public sealed class PactMilestone
    {
        internal PactMilestone(int blight, string title)
        {
            Blight = blight;
            Title = title;
        }

        public int Blight { get; }

        /// <summary>The family's title for reaching it ("Oathbound").</summary>
        public string Title { get; }

        /// <summary>Stable id for saves and the Hall's trophy shelf: "blight-4".</summary>
        public string Id => "blight-" + Blight;
    }

    /// <summary>
    /// The pact's rules: what each sworn condition does to a run, which modes
    /// take a pact, the bounties, the rewards per Blight point, the
    /// milestones, and the standard pact the bots and the autopilot swear.
    /// </summary>
    public static class PactRules
    {
        private static readonly int[] Thresholds = { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 25, 30, 35, 40, 45, 50 };

        private static readonly PactMilestone[] Milestones =
        {
            new PactMilestone(4, "Oathbound"),
            new PactMilestone(8, "Bitter-Sworn"),
            new PactMilestone(12, "Ashen Vow"),
            new PactMilestone(16, "Blightwalker"),
            new PactMilestone(20, "Den-Scourged"),
            new PactMilestone(30, "Gravebound"),
            new PactMilestone(40, "Damned of the Den"),
            new PactMilestone(50, "The Unforgiven"),
        };

        /// <summary>
        /// The order the standard pact swears ranks in, one rank per entry:
        /// light, legible conditions first, the cruel ones last. The bots, the
        /// autopilot's <c>blight=N</c> and the balance tables use it.
        /// </summary>
        private static readonly PactConditionId[] StandardOrder =
        {
            PactConditionId.GateToll, PactConditionId.GateToll, PactConditionId.SealedGate, PactConditionId.BloatedFlesh,
            PactConditionId.BloatedFlesh, PactConditionId.BitterDraughts, PactConditionId.StoneSkin, PactConditionId.WhettedFangs,
            PactConditionId.WitheredHeir, PactConditionId.BloatedFlesh, PactConditionId.BloodFury, PactConditionId.NarrowPath,
            PactConditionId.WhettedFangs, PactConditionId.VeiledDen, PactConditionId.RustAndRot, PactConditionId.StoneSkin,
            PactConditionId.ForkedTongues, PactConditionId.BitterDraughts, PactConditionId.TaintedBlood, PactConditionId.BloodFury,
            PactConditionId.Hourglass, PactConditionId.GildedHost, PactConditionId.WardensWrath, PactConditionId.WitheredHeir,
            PactConditionId.NarrowPath, PactConditionId.SleepingRelics, PactConditionId.QuickenedPulse, PactConditionId.EndlessLitany,
            PactConditionId.WhettedFangs, PactConditionId.ForkedTongues, PactConditionId.Hourglass, PactConditionId.GildedHost,
            PactConditionId.BitterDraughts, PactConditionId.ColdHearth, PactConditionId.NarrowPath, PactConditionId.WardensWrath,
            PactConditionId.QuickenedPulse, PactConditionId.EndlessLitany, PactConditionId.ColdHearth,
        };

        /// <summary>The pact's own dice are mixed from the den's seed, so swearing nothing never shifts a seed's fights.</summary>
        public const ulong SeedMix = 0x9AC7D0A11ED5EED5UL;

        public static IReadOnlyList<int> BountyThresholds => Thresholds;

        public static IReadOnlyList<PactMilestone> AllMilestones => Milestones;

        // ---------- Modes ----------

        /// <summary>
        /// Bloodline, the Boss Rush and the Gauntlet take a pact. The Daily
        /// Den stays the same for everyone, Classic keeps the first edition's
        /// rules and the Training Yard is practice.
        /// </summary>
        public static bool Applies(GameModeId mode) => ModeCatalog.RulesFor(mode).PactApplies;

        /// <summary>Bounties, milestones and records are earned in Bloodline only, where the den pays the family.</summary>
        public static bool PaysBounties(GameModeId mode) => mode == GameModeId.Bloodline;

        /// <summary>
        /// Whether a condition can do anything under a mode's rules. The Boss Rush and the
        /// Gauntlet have no gate to leave by and no fourth slot; the Gauntlet has no
        /// bosses and the Boss Rush nothing but. A condition that cannot act is worth no Blight there.
        /// </summary>
        public static bool Acts(PactConditionId id, ModeRules rules)
        {
            if (rules == null || !rules.PactApplies) return false;
            bool rush = rules.BossRushSequence.Count > 0;
            switch (id)
            {
                case PactConditionId.GateToll:
                case PactConditionId.SealedGate: return rules.EscapeAllowed;
                case PactConditionId.GildedHost: return !rush && !rules.Endless;
                case PactConditionId.BloodFury: return !rush;
                case PactConditionId.WardensWrath: return !rules.Endless;
                default: return true;
            }
        }

        /// <summary>
        /// The part of a sworn pact that acts in a mode: what the run is played
        /// under, and the Blight its gold and score are paid for. No condition is free points.
        /// </summary>
        public static Pact InMode(Pact pact, ModeRules rules) => (pact ?? new Pact()).Where(id => Acts(id, rules));

        // ---------- Unlocks ----------

        /// <summary>
        /// The boss whose first fall opens the pact: the third a descent meets,
        /// the Bone Colossus on floor 9. Only a kill in a Bloodline run counts
        /// (Boss Rush and the Daily Den are not the family's den).
        /// </summary>
        public const BossId OpeningBoss = BossId.Colossus;

        /// <summary>True when a run of <paramref name="mode"/> that felled these bosses opens the pact.</summary>
        public static bool Opens(GameModeId mode, IEnumerable<BossId> bossesDefeated)
        {
            if (mode != GameModeId.Bloodline || bossesDefeated == null) return false;
            foreach (var boss in bossesDefeated)
            {
                if (boss == OpeningBoss) return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a save written before the pact waited for the third boss
        /// opens it: the family has felled that boss, or already owns pact
        /// progress (a Blight record, a bounty, a title or a class record), so
        /// nothing it earned is stranded.
        /// </summary>
        public static bool OpenForOldSave(IReadOnlyCollection<BossId> bossesBeaten, PactBook book) =>
            (bossesBeaten != null && Contains(bossesBeaten, OpeningBoss))
            || (book != null && (book.HighestBlight > 0 || book.ClaimedKeys.Count > 0 || book.MilestoneIds.Count > 0 || book.RecordEntries().Count > 0));

        /// <summary>
        /// A chapter opens with its boss's first fall. The Gatekeeper's opens with the
        /// pact at the latest: a family that bargained its way past him and felled
        /// <see cref="OpeningBoss"/> would otherwise hold an open pact with nothing to swear.
        /// </summary>
        public static bool IsUnlocked(PactConditionId id, IReadOnlyCollection<BossId> bossesBeaten)
        {
            if (bossesBeaten == null) return false;
            var boss = PactCatalog.Get(id).UnlockedBy;
            return Contains(bossesBeaten, boss) || (boss == BossId.Galio && Contains(bossesBeaten, OpeningBoss));
        }

        /// <summary>The highest Blight the unlocked conditions reach.</summary>
        public static int MaxBlight(IReadOnlyCollection<BossId> bossesBeaten)
        {
            int total = 0;
            foreach (var condition in PactCatalog.All)
            {
                if (IsUnlocked(condition.Id, bossesBeaten)) total += condition.MaxPoints;
            }

            return total;
        }

        // ---------- Effects ----------

        public static double EnemyDamageScale(Pact pact) => 1 + PactTuning.EnemyDamagePerRank * R(pact, PactConditionId.WhettedFangs);

        public static double EnemyHpScale(Pact pact) => 1 + PactTuning.EnemyHpPerRank * R(pact, PactConditionId.BloatedFlesh);

        public static double PotionHealScale(Pact pact) => PactTuning.PotionHealScales[R(pact, PactConditionId.BitterDraughts)];

        /// <summary>Health potions the heir starts without (Bitter Draughts, every rank).</summary>
        public static int FewerPotions(Pact pact) => PactTuning.FewerPotions[R(pact, PactConditionId.BitterDraughts)];

        public static double MaxHpScale(Pact pact) => 1 - PactTuning.MaxHpPerRank * R(pact, PactConditionId.WitheredHeir);

        /// <summary>Share of the gold carried an escape keeps: 1, 0.85 or 0.7.</summary>
        public static double GateKeeps(Pact pact) => PactTuning.GateKeeps[R(pact, PactConditionId.GateToll)];

        public static double TempoScale(Pact pact) => 1 + PactTuning.TempoPerRank * R(pact, PactConditionId.QuickenedPulse);

        /// <summary>Multiplies the Perfect, Good and dodge windows.</summary>
        public static double WindowScale(Pact pact) => 1 - PactTuning.WindowPerRank * R(pact, PactConditionId.NarrowPath);

        /// <summary>Chance a combo hides one more attack, a Feint, somewhere in it.</summary>
        public static double ExtraFeintChance(Pact pact) => PactTuning.ExtraFeintPerRank * R(pact, PactConditionId.ForkedTongues);

        public static bool FadeRings(Pact pact) => R(pact, PactConditionId.VeiledDen) >= 1;

        public static double FalseRingChance(Pact pact) => R(pact, PactConditionId.VeiledDen) >= 1 ? PactTuning.FalseRingChance : 0;

        /// <summary>Rust and Rot: gear's flat health and attack come out at half, rounded down.</summary>
        public static int Rusted(Pact pact, int gearStat) => R(pact, PactConditionId.RustAndRot) >= 1 ? gearStat / 2 : gearStat;

        /// <summary>Multiplies the wear on worn gear.</summary>
        public static double WearScale(Pact pact) => R(pact, PactConditionId.RustAndRot) >= 1 ? PactTuning.RustWearScale : 1;

        /// <summary>Share of a GOOD blow that lands (on top of the enemy's own armor).</summary>
        public static double GoodBlowScale(Pact pact) => PactTuning.GoodBlowScales[R(pact, PactConditionId.StoneSkin)];

        public static int GildedHostRank(Pact pact) => R(pact, PactConditionId.GildedHost);

        /// <summary>Damage multiplier of an enraged foe, or 1 when Blood Fury is not sworn.</summary>
        public static double FuryDamageScale(Pact pact) => 1 + PactTuning.FuryDamagePerRank * R(pact, PactConditionId.BloodFury);

        public static bool Fury(Pact pact) => R(pact, PactConditionId.BloodFury) > 0;

        public static bool RelicsSleep(Pact pact) => R(pact, PactConditionId.SleepingRelics) > 0;

        public static int ComboBonus(Pact pact) => R(pact, PactConditionId.EndlessLitany);

        public static int WardensRank(Pact pact) => R(pact, PactConditionId.WardensWrath);

        public static bool GateSealedAfterBoss(Pact pact) => R(pact, PactConditionId.SealedGate) > 0;

        public static bool TaintedBlood(Pact pact) => R(pact, PactConditionId.TaintedBlood) > 0;

        /// <summary>Seconds on a floor before the sand runs out; 0 for no limit.</summary>
        public static double SandSeconds(Pact pact) => PactTuning.SandSeconds[R(pact, PactConditionId.Hourglass)];

        /// <summary>Cold Hearth 1 puts the Apothecary to sleep…</summary>
        public static bool ApothecarySleeps(Pact pact) => R(pact, PactConditionId.ColdHearth) >= 1;

        /// <summary>…and Cold Hearth 2 the Forge, the Infirmary and the Training Yard too.</summary>
        public static bool ManorSleeps(Pact pact) => R(pact, PactConditionId.ColdHearth) >= 2;

        /// <summary>Gilded Host: elites pay a common's gold and drop no sure potion.</summary>
        public static bool ElitesBare(Pact pact) => R(pact, PactConditionId.GildedHost) >= 1;

        /// <summary>
        /// The move each boss learns under Wardens' Wrath, one it never used:
        /// Gabalio's gate chains grab (Grapple), the Hexmother lobs hex orbs
        /// (Bomb), the Colossus charges (Charge), the Shade Knight lies
        /// (Feint), the First Keeper rattles its keys (Flurry) and Ultimate
        /// Gabalio carves the den's sigils (Sigil). Every <see cref="BossId"/>
        /// needs a case: the secret boss was added after this switch and fell
        /// to the throw, so a sworn descent crashed on floor 18.
        /// </summary>
        public static PatternId WardenMove(BossId boss)
        {
            switch (boss)
            {
                case BossId.Galio: return PatternId.Grapple;
                case BossId.Hexmother: return PatternId.Bomb;
                case BossId.Colossus: return PatternId.Charge;
                case BossId.ShadeKnight: return PatternId.Feint;
                case BossId.FirstKeeper: return PatternId.Flurry;
                case BossId.UltimateGalio: return PatternId.Sigil;
                default: throw new ArgumentOutOfRangeException(nameof(boss), boss, null);
            }
        }

        /// <summary>
        /// Tainted Blood's burden for an heir: one the heir lacks, that can
        /// join the heir's genes and changes play (not a look-only gene).
        /// Fixed by the heir's id, so the sheet can name it before the run.
        /// Null when no burden fits.
        /// </summary>
        public static GeneId? BurdenFor(int heirId, IReadOnlyList<GeneId> genes)
        {
            genes = genes ?? Array.Empty<GeneId>();
            var options = new List<GeneId>();
            foreach (var info in GeneCatalog.All)
            {
                if (info.Kind != GeneKind.Burden || info.IsViewOnly || info.NeedsParent) continue;
                bool fits = true;
                foreach (var gene in genes)
                {
                    if (gene == info.Id || !GeneCatalog.Compatible(gene, info.Id)) fits = false;
                }

                if (fits) options.Add(info.Id);
            }

            if (options.Count == 0) return null;
            uint mix = unchecked((uint)heirId * 2654435761u);
            return options[(int)(mix % (uint)options.Count)];
        }

        // ---------- Rewards ----------

        /// <summary>The share of gold carried the Blight adds: 10% a point, at most 35%.</summary>
        public static double GoldBonus(int blight) => Math.Min(PactTuning.GoldBonusCap, PactTuning.GoldPerBlight * Math.Max(0, blight));

        /// <summary>How far gear drops lean rarer: 3% a point, at most 30%.</summary>
        public static double LootShift(int blight) => Math.Min(PactTuning.LootShiftCap, PactTuning.LootShiftPerBlight * Math.Max(0, blight));

        /// <summary>
        /// Gear rarity weights leaned rarer by <paramref name="shift"/>: Common
        /// loses that share, Uncommon half of it, Rare gains it, Epic and
        /// Legendary twice it. A shift of 0 returns the weights unchanged.
        /// </summary>
        public static IReadOnlyList<int> ShiftWeights(IReadOnlyList<int> weights, double shift)
        {
            if (weights == null) throw new ArgumentNullException(nameof(weights));
            if (shift <= 0) return weights;
            double[] scale = { 1 - shift, 1 - shift / 2, 1 + shift, 1 + 2 * shift, 1 + 2 * shift };
            var shifted = new int[weights.Count];
            for (int i = 0; i < weights.Count; i++) shifted[i] = (int)Math.Round(weights[i] * scale[Math.Min(i, scale.Length - 1)], MidpointRounding.AwayFromZero);
            return shifted;
        }

        /// <summary>The leaderboard multiplier: 1 + 0.1 per Blight point (Blight 10 doubles a score).</summary>
        public static double ScoreMultiplier(int blight) => 1 + PactTuning.ScorePerBlight * Math.Max(0, blight);

        /// <summary>A score times the Blight multiplier, rounded.</summary>
        public static int ScoreWithBlight(int score, int blight) => (int)Math.Round(score * ScoreMultiplier(blight), MidpointRounding.AwayFromZero);

        /// <summary>The highest bounty threshold at or under <paramref name="blight"/>; 0 under the first one.</summary>
        public static int ThresholdFor(int blight)
        {
            int best = 0;
            foreach (int t in Thresholds)
            {
                if (t <= blight) best = t;
            }

            return best;
        }

        /// <summary>
        /// The bounty for <paramref name="boss"/> at a threshold: gold
        /// <c>20 + 4t</c>, shards <c>3 + t/2</c>, Sigils <c>1 + t/5</c>, and
        /// half again for the First Keeper.
        /// </summary>
        public static PactBounty Bounty(BossId boss, int threshold)
        {
            if (Array.IndexOf(Thresholds, threshold) < 0) throw new ArgumentOutOfRangeException(nameof(threshold), threshold, "Not a bounty threshold.");
            double scale = boss == BossId.FirstKeeper ? 1.5 : 1;
            int gold = (int)Math.Round((20 + 4 * threshold) * scale, MidpointRounding.AwayFromZero);
            int shards = (int)Math.Round((3 + threshold / 2) * scale, MidpointRounding.AwayFromZero);
            int sigils = (int)Math.Round((1 + threshold / 5) * scale, MidpointRounding.AwayFromZero);
            return new PactBounty(boss, threshold, gold, shards, sigils);
        }

        public static string BountyKey(BossId boss, int threshold) => boss + ":" + threshold;

        /// <summary>The milestones at or under <paramref name="blight"/>.</summary>
        public static IEnumerable<PactMilestone> MilestonesUpTo(int blight)
        {
            foreach (var milestone in Milestones)
            {
                if (milestone.Blight <= blight) yield return milestone;
            }
        }

        public static PactMilestone Milestone(string id)
        {
            foreach (var milestone in Milestones)
            {
                if (milestone.Id == id) return milestone;
            }

            return null;
        }

        // ---------- The standard pact ----------

        /// <summary>
        /// The pact the bots and the autopilot swear for a Blight level: ranks
        /// taken in a fixed order (light rules first) until the total reaches
        /// <paramref name="blight"/>. A rank worth 2 that would overshoot is
        /// skipped for a later 1-point rank, so every level from 0 to 50 is
        /// reachable exactly.
        /// </summary>
        public static Pact Standard(int blight, Func<PactConditionId, bool> allowed = null)
        {
            var pact = new Pact();
            int target = Math.Max(0, blight);
            var skipped = new List<PactConditionId>();
            foreach (var id in StandardOrder)
            {
                if (pact.Blight >= target) break;
                if (allowed != null && !allowed(id)) continue;
                var next = pact.With(id, pact.Rank(id) + 1);
                if (next.Blight == pact.Blight) continue;
                if (next.Blight > target)
                {
                    skipped.Add(id);
                    continue;
                }

                pact = next;
            }

            // Anything left: the next ranks still open, any order; if a 2-point
            // rank still overshoots, give one rank back and fill again.
            var filled = Fill(pact, target, allowed);
            if (filled.Blight == target) return filled;
            foreach (var condition in PactCatalog.All)
            {
                int rank = filled.Rank(condition.Id);
                if (rank == 0) continue;
                var retry = Fill(filled.With(condition.Id, rank - 1), target, allowed, condition.Id);
                if (retry.Blight == target) return retry;
            }

            return filled;
        }

        private static Pact Fill(Pact pact, int target, Func<PactConditionId, bool> allowed, PactConditionId? keep = null)
        {
            foreach (var condition in PactCatalog.All)
            {
                if (condition.Id == keep) continue;
                while (pact.Blight < target && (allowed == null || allowed(condition.Id)))
                {
                    var next = pact.With(condition.Id, pact.Rank(condition.Id) + 1);
                    if (next.Blight == pact.Blight || next.Blight > target) break;
                    pact = next;
                }
            }

            return pact;
        }

        private static int R(Pact pact, PactConditionId id) => pact == null ? 0 : pact.Rank(id);

        private static bool Contains(IReadOnlyCollection<BossId> bosses, BossId boss)
        {
            foreach (var b in bosses)
            {
                if (b == boss) return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Pays the pact's prizes to the family: the one place bounty gold and
    /// shards reach the wallet. Sigils go through the live side's one reward
    /// door, <see cref="Live.Rewards.Grant"/>, as <see cref="Live.RewardSource.Pact"/>
    /// (a one-time track, so the daily caps do not apply).
    /// </summary>
    public static class PactRewards
    {
        /// <summary>Sigils for each Blight milestone reached (a title and a trophy besides): 8 milestones, 40 Sigils in all.</summary>
        public const int MilestoneSigils = 5;

        public static void Pay(Progression progression, PactBounty bounty)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (bounty == null) throw new ArgumentNullException(nameof(bounty));
            progression.GrantBountyGoldAndShards(bounty.Gold, bounty.Shards);
            if (bounty.Sigils > 0) Live.Rewards.Grant(progression, Live.Reward.Sigils(bounty.Sigils), Live.RewardSource.Pact);
        }

        /// <summary>A Blight milestone reached for the first time: <see cref="MilestoneSigils"/> Sigils.</summary>
        public static void Pay(Progression progression, PactMilestone milestone)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (milestone == null) throw new ArgumentNullException(nameof(milestone));
            Live.Rewards.Grant(progression, Live.Reward.Sigils(MilestoneSigils), Live.RewardSource.Pact);
        }
    }

    /// <summary>
    /// The family's side of the pact: the pact last sworn (remembered for the
    /// next descent), the bounties claimed, the milestones reached and the
    /// highest Blight each class has felled each boss at.
    /// </summary>
    public sealed class PactBook
    {
        private readonly HashSet<string> _bounties = new HashSet<string>();
        private readonly HashSet<string> _milestones = new HashSet<string>();
        private readonly Dictionary<string, int> _records = new Dictionary<string, int>();

        /// <summary>The pact the family swore last; the sheet opens on it.</summary>
        public Pact Sworn { get; internal set; } = new Pact();

        /// <summary>The highest Blight at which any boss fell to the family.</summary>
        public int HighestBlight { get; internal set; }

        /// <summary>The pact is open for good: a Bloodline heir felled <see cref="PactRules.OpeningBoss"/> (or an old save already used it).</summary>
        public bool Opened { get; internal set; }

        public bool HasClaimed(BossId boss, int threshold) => _bounties.Contains(PactRules.BountyKey(boss, threshold));

        public IReadOnlyCollection<string> ClaimedKeys => _bounties;

        public bool HasMilestone(PactMilestone milestone) => milestone != null && _milestones.Contains(milestone.Id);

        public IReadOnlyCollection<string> MilestoneIds => _milestones;

        /// <summary>The milestones reached, lowest first.</summary>
        public IReadOnlyList<PactMilestone> Milestones
        {
            get
            {
                var list = new List<PactMilestone>();
                foreach (var milestone in PactRules.AllMilestones)
                {
                    if (_milestones.Contains(milestone.Id)) list.Add(milestone);
                }

                return list;
            }
        }

        /// <summary>The family's title: the highest milestone's, or null.</summary>
        public string Title
        {
            get
            {
                var reached = Milestones;
                return reached.Count == 0 ? null : reached[reached.Count - 1].Title;
            }
        }

        /// <summary>The highest Blight <paramref name="heroClass"/> felled <paramref name="boss"/> at; -1 if never under a pact (0 is a fall at Blight 0).</summary>
        public int Record(HeroClassId heroClass, BossId boss) => _records.TryGetValue(RecordKey(heroClass, boss), out int b) ? b : -1;

        /// <summary>Every record as "Class:Boss:Blight" (the save's form).</summary>
        public List<string> RecordEntries()
        {
            var list = new List<string>();
            foreach (var pair in _records) list.Add(pair.Key + ":" + pair.Value);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>The unclaimed bounties at this Blight's threshold, one per boss; empty under the first threshold.</summary>
        public IReadOnlyList<PactBounty> OpenBounties(int blight)
        {
            var list = new List<PactBounty>();
            int threshold = PactRules.ThresholdFor(blight);
            if (threshold <= 0) return list;
            foreach (var boss in BossCatalog.All)
            {
                if (!HasClaimed(boss.Id, threshold)) list.Add(PactRules.Bounty(boss.Id, threshold));
            }

            return list;
        }

        internal bool Claim(BossId boss, int threshold) => _bounties.Add(PactRules.BountyKey(boss, threshold));

        internal bool Reach(PactMilestone milestone) => _milestones.Add(milestone.Id);

        /// <summary>Raises a record; returns true when it was beaten.</summary>
        internal bool SetRecord(HeroClassId heroClass, BossId boss, int blight)
        {
            string key = RecordKey(heroClass, boss);
            if (_records.TryGetValue(key, out int old) && old >= blight) return false;
            _records[key] = blight;
            return true;
        }

        internal void LoadBounty(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            var parts = key.Split(':');
            if (parts.Length != 2 || !Enum.TryParse(parts[0], out BossId boss) || !Enum.IsDefined(typeof(BossId), boss)) return;
            if (!int.TryParse(parts[1], out int threshold) || PactRules.ThresholdFor(threshold) != threshold) return;
            Claim(boss, threshold);
        }

        internal void LoadMilestone(string id)
        {
            var milestone = PactRules.Milestone(id);
            if (milestone != null) Reach(milestone);
        }

        internal void LoadRecord(string entry)
        {
            if (string.IsNullOrEmpty(entry)) return;
            var parts = entry.Split(':');
            if (parts.Length != 3) return;
            if (!Enum.TryParse(parts[0], out HeroClassId heroClass) || !Enum.IsDefined(typeof(HeroClassId), heroClass)) return;
            if (!Enum.TryParse(parts[1], out BossId boss) || !Enum.IsDefined(typeof(BossId), boss)) return;
            if (!int.TryParse(parts[2], out int blight) || blight < 0) return;
            SetRecord(heroClass, boss, Math.Min(blight, PactCatalog.MaxBlight));
        }

        private static string RecordKey(HeroClassId heroClass, BossId boss) => heroClass + ":" + boss;
    }
}
