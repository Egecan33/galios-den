using System.Collections.Generic;
using GaliosDen.Core.Meta;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// Tells whether two saves are the same house. Two devices that share a
    /// house never have the same text: each has its own settings and has met
    /// its own days. A player is asked which house stays only when something
    /// was played, bought or named.
    /// </summary>
    public static class HouseMatch
    {
        /// <summary>
        /// <paramref name="save"/> as it would stand on the device of
        /// <paramref name="here"/>, without what a new day or a page read alone
        /// changes. Two saves are the same house when this is the same.
        /// </summary>
        public static SaveData Settled(Progression here, SaveData save)
        {
            var family = new Progression(here.ToSaveData());
            family.Restore(save);
            var settled = family.ToSaveData();
            settled.settings.onlineNoticeSeen = false;
            settled.settings.tutorialDone = false;
            settled.settings.skippedLessons.Clear();

            // Lessons, tips and pages read. What was found in the den stays: that took a descent.
            var codex = settled.codex;
            foreach (var read in new[] { codex.lessons, codex.lessonsAgain, codex.taughtPatterns, codex.patternsAgain, codex.pages }) read.Clear();
            codex.tips.Clear();

            // The day, what it deals and what it lets go of. What a deed paid out shows in the purse, the Sigils and the Renown.
            var fresh = new LiveRecord();
            var live = settled.live;
            live.latestDay = fresh.latestDay;
            live.ledgerDay = fresh.ledgerDay;
            live.ledgerToday = new List<CountRecord>();
            live.ledgerLines = new List<LedgerLineRecord>();
            live.deedDay = fresh.deedDay;
            live.deedWeek = fresh.deedWeek;
            live.rerollsUsed = 0;
            live.dailyDeeds = new List<DeedRecord>();
            live.weeklyDeeds = new List<DeedRecord>();
            live.recentDeeds = new List<RecentDeedsRecord>();
            live.dailyDenDays = new List<int>();
            live.seasonIndex = fresh.seasonIndex;
            live.seasonRenown = 0;
            live.seasonTiersPaid = 0;
            live.bests = new List<BoardEntryRecord>();
            live.champions = new List<ChampionSaveRecord>();
            live.outbox = new List<BoardEntryRecord>();
            return settled;
        }
    }
}
