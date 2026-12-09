using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The House Rank curve: Renown to go from one rank to the next grows
    /// by 60 a rank, from 600 (rank 1 to 2) to 3,480 (rank 49 to 50).
    /// Reaching rank 50 takes 99,960 Renown: about four and a half months
    /// for a player who comes every day (about 740 Renown a day). Past 50,
    /// every <see cref="LaurelRenown"/> earns a laurel worth Sigils.
    /// </summary>
    public static class RankCurve
    {
        public const int MaxRank = 50;
        public const int BaseRenown = 600;
        public const int RenownPerRank = 60;

        /// <summary>Renown for each laurel past the top rank.</summary>
        public const int LaurelRenown = 4000;

        /// <summary>Sigils for each laurel.</summary>
        public const int LaurelSigils = 10;

        /// <summary>Renown from rank <paramref name="rank"/> to the next; 0 at the top.</summary>
        public static int ToNext(int rank) => rank < 1 || rank >= MaxRank ? 0 : BaseRenown + RenownPerRank * (rank - 1);

        /// <summary>Total Renown to reach a rank from rank 1.</summary>
        public static int TotalFor(int rank)
        {
            int total = 0;
            for (int r = 1; r < Math.Min(rank, MaxRank); r++) total += ToNext(r);
            return total;
        }

        /// <summary>The rank a total of Renown reaches.</summary>
        public static int RankFor(long renown)
        {
            int rank = 1;
            long left = renown;
            while (rank < MaxRank && left >= ToNext(rank))
            {
                left -= ToNext(rank);
                rank++;
            }

            return rank;
        }

        /// <summary>Renown earned inside the current rank, and what the next rank needs.</summary>
        public static (int into, int need) Progress(long renown)
        {
            int rank = RankFor(renown);
            long into = renown - TotalFor(rank);
            if (rank >= MaxRank) return ((int)(into % LaurelRenown), LaurelRenown);
            return ((int)into, ToNext(rank));
        }

        /// <summary>Laurels earned past the top rank.</summary>
        public static int LaurelsFor(long renown) => renown <= TotalFor(MaxRank) ? 0 : (int)((renown - TotalFor(MaxRank)) / LaurelRenown);
    }

    /// <summary>
    /// The small, capped edge a high House Rank gives, in open modes only
    /// (see <see cref="ModeRules.RankPerksApply"/>): never in the Daily Den,
    /// which stays the same for everyone. Each perk is a step, not a curve.
    /// </summary>
    public sealed class RankPerks
    {
        public const int SatchelRank = 10;
        public const int HeartRank = 25;
        public const int RageRank = 40;
        public const int FocusRank = 50;

        /// <summary>Max HP added at <see cref="HeartRank"/>.</summary>
        public const int HeartHp = 6;

        public static readonly RankPerks None = new RankPerks(0);

        public RankPerks(int rank)
        {
            Rank = Math.Max(0, rank);
        }

        public int Rank { get; }

        public int BonusHealthPotions => Rank >= SatchelRank ? 1 : 0;

        public int BonusMaxHp => Rank >= HeartRank ? HeartHp : 0;

        public int BonusRagePotions => Rank >= RageRank ? 1 : 0;

        public int BonusFocus => Rank >= FocusRank ? 1 : 0;

        public bool Any => BonusHealthPotions + BonusMaxHp + BonusRagePotions + BonusFocus > 0;

        /// <summary>The perk unlocked at a rank, as a line for the track; null when none.</summary>
        public static string PerkAt(int rank)
        {
            switch (rank)
            {
                case SatchelRank: return "+1 health potion in open modes";
                case HeartRank: return $"+{HeartHp} max HP in open modes";
                case RageRank: return "+1 rage potion in open modes";
                case FocusRank: return "+1 Focus at the start in open modes";
                default: return null;
            }
        }
    }

    /// <summary>One step of the rank track.</summary>
    public sealed class RankStep
    {
        internal RankStep(int rank, Reward reward, string perk)
        {
            Rank = rank;
            Reward = reward;
            Perk = perk;
        }

        public int Rank { get; }

        /// <summary>What reaching the rank gives; null at a perk-only rank.</summary>
        public Reward Reward { get; }

        /// <summary>The perk this rank opens; null for most ranks.</summary>
        public string Perk { get; }
    }

    /// <summary>
    /// A reward at every rank from 2 to 50, alternating kinds: Sigils and
    /// shards most ranks, a pack every six or so, a cosmetic or a title at
    /// the milestones, and the four perks at 10, 25, 40 and 50.
    /// </summary>
    public static class RankTrack
    {
        private static readonly RankStep[] Steps = Build();

        public static IReadOnlyList<RankStep> All => Steps;

        /// <summary>The step for reaching a rank (2 to 50); null outside.</summary>
        public static RankStep At(int rank) => rank >= 2 && rank <= RankCurve.MaxRank ? Steps[rank - 2] : null;

        private static RankStep[] Build()
        {
            var special = new Dictionary<int, Reward>
            {
                { 5, Reward.Title("title:wanderer") },
                { 7, Reward.Pack(PackId.CryptCache) },
                { 9, Reward.Cosmetic("crest:ash") },
                { 10, Reward.Sigils(20) },
                { 13, Reward.Pack(PackId.CryptCache) },
                { 15, Reward.Title("title:dauntless") },
                { 17, Reward.Cosmetic("cloak:snow") },
                { 19, Reward.Pack(PackId.ForgeCrate) },
                { 20, Reward.Cosmetic("trail:gilt") },
                { 24, Reward.Cosmetic("crest:goldleaf") },
                { 25, Reward.Shards(25) },
                { 27, Reward.Pack(PackId.ForgeCrate) },
                { 30, Reward.Cosmetic("device:crown") },
                { 33, Reward.Pack(PackId.PlateChest) },
                { 35, Reward.Title("title:delver") },
                { 37, Reward.Cosmetic("decor:trophies") },
                { 39, Reward.Pack(PackId.PlateChest) },
                { 40, Reward.Sigils(40) },
                { 45, Reward.Pack(PackId.PlateChest) },
                { 50, Reward.Title("title:undying") },
            };

            var steps = new RankStep[RankCurve.MaxRank - 1];
            for (int rank = 2; rank <= RankCurve.MaxRank; rank++)
            {
                Reward reward;
                if (!special.TryGetValue(rank, out reward))
                {
                    reward = rank % 2 == 0
                        ? Reward.Sigils(15 + 5 * (rank / 8))
                        : Reward.Shards(10 + 5 * (rank / 10));
                }

                steps[rank - 2] = new RankStep(rank, reward, RankPerks.PerkAt(rank));
            }

            return steps;
        }
    }

    /// <summary>
    /// Renown for a recorded run, from what really happened in it. The
    /// Training Yard gives none, so it cannot be farmed; a run gives at most
    /// <see cref="MaxPerRun"/>.
    /// </summary>
    public static class RenownRules
    {
        public const int PerFloor = 10;
        public const int PerBoss = 50;
        public const int PerElite = 15;
        public const int PerRoomWon = 8;
        public const int PerShade = 25;
        public const int EscapeBase = 20;

        /// <summary>One Renown for this much gold banked, up to <see cref="EscapeGoldMax"/>.</summary>
        public const int GoldPerRenown = 10;

        public const int EscapeGoldMax = 60;
        public const int PerDiscovery = 10;
        public const int DiscoveryMax = 50;

        /// <summary>The first Daily Den run of a day.</summary>
        public const int DailyDenFirst = 60;

        public const int MaxPerRun = 600;

        /// <summary>The weekly theme's boss, when beaten, counts this many times.</summary>
        public const int ThemeBossFactor = 2;

        /// <summary>In a delving week, floors cleared past this one count twice.</summary>
        public const int DelveFrom = 5;

        /// <summary>Renown for a run: <paramref name="discoveries"/> are the new Codex entries it brought.</summary>
        public static int ForRun(RunReport report, int banked, int discoveries, bool firstDailyToday, WeeklyTheme theme)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var rules = ModeCatalog.RulesFor(report.Mode);
            if (rules.IsPractice) return 0;
            var stats = report.Stats;
            int bosses = 0;
            foreach (var boss in stats.BossesDefeated) bosses += theme != null && theme.Boss == boss ? ThemeBossFactor : 1;
            int renown = stats.FloorsCleared * PerFloor
                + bosses * PerBoss
                + stats.ElitesDefeated * PerElite
                + stats.RoomsWon * PerRoomWon
                + stats.ShadesLaidToRest.Count * PerShade
                + Math.Min(DiscoveryMax, Math.Max(0, discoveries) * PerDiscovery);
            if (theme != null && theme.Kind == ThemeKind.Delve)
            {
                int deepest = report.Outcome == RunOutcome.Escaped ? report.Floor : report.Floor - 1;
                renown += Math.Max(0, Math.Min(stats.FloorsCleared, deepest - DelveFrom)) * PerFloor;
            }

            if (report.Outcome == RunOutcome.Escaped) renown += EscapeBase + Math.Min(EscapeGoldMax, Math.Max(0, banked) / GoldPerRenown);
            if (firstDailyToday && report.Mode == GameModeId.DailyDen) renown += DailyDenFirst;
            return Math.Min(MaxPerRun, renown);
        }
    }
}
