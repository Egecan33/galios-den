using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The Hearth: a calendar of 28 small gifts, one a day. The calendar
    /// moves one gift each day a gift is claimed and waits on the days the
    /// family is away, so a gift is never missed: it is just taken later.
    /// The streak flame counts the days in a row; one missed day a week is
    /// forgiven, and a longer break only cools it to half (never out).
    /// </summary>
    public static class HearthCalendar
    {
        public const int Days = 28;

        /// <summary>Sigils every seventh day of a streak.</summary>
        public const int StreakSigils = 10;

        public const int StreakStep = 7;

        /// <summary>The gift for a calendar slot (0 to 27) in a cycle (0 is the family's first 28 claims).</summary>
        public static Reward GiftAt(int slot, int cycle)
        {
            slot = ((slot % Days) + Days) % Days;
            switch (slot)
            {
                case 0: return Reward.Gold(40);
                case 1: return Reward.Shards(3);
                case 2: return Reward.Renown(150);
                case 3: return Reward.Sigils(5);
                case 4: return Reward.Gold(50);
                case 5: return Reward.Shards(4);
                case 6: return cycle == 0 ? Reward.Title("title:steadfast") : Reward.Sigils(15);
                case 7: return Reward.Gold(40);
                case 8: return Reward.Renown(150);
                case 9: return Reward.Shards(4);
                case 10: return Reward.Sigils(5);
                case 11: return Reward.Gold(50);
                case 12: return Reward.Shards(5);
                case 13: return Reward.Pack(PackId.CryptCache);
                case 14: return Reward.Gold(40);
                case 15: return Reward.Renown(200);
                case 16: return Reward.Shards(4);
                case 17: return Reward.Sigils(8);
                case 18: return Reward.Gold(60);
                case 19: return Reward.Shards(5);
                case 20: return cycle == 0 ? Reward.Cosmetic("crest:ember") : Reward.Sigils(15);
                case 21: return Reward.Gold(50);
                case 22: return Reward.Renown(200);
                case 23: return Reward.Shards(5);
                case 24: return Reward.Sigils(8);
                case 25: return Reward.Gold(60);
                case 26: return Reward.Shards(6);
                default:
                    if (cycle == 0) return Reward.Cosmetic("cloak:hearth");
                    if (cycle == 1) return Reward.Cosmetic("device:heart");
                    return Reward.Pack(PackId.ForgeCrate);
            }
        }

        /// <summary>The gold of one full cycle (cycle 1 and later), for the economy table.</summary>
        public static int GoldPerCycle()
        {
            int gold = 0;
            for (int i = 0; i < Days; i++)
            {
                var gift = GiftAt(i, 1);
                if (gift.Kind == RewardKind.Gold) gold += gift.Amount;
            }

            return gold;
        }

        public static int ShardsPerCycle()
        {
            int shards = 0;
            for (int i = 0; i < Days; i++)
            {
                var gift = GiftAt(i, 1);
                if (gift.Kind == RewardKind.Shards) shards += gift.Amount;
            }

            return shards;
        }
    }

    /// <summary>What a Hearth claim gave.</summary>
    public sealed class HearthClaim
    {
        internal HearthClaim(Reward gift, int slot, int streak, bool forgiven, bool cooled, Reward streakBonus)
        {
            Gift = gift;
            Slot = slot;
            Streak = streak;
            Forgiven = forgiven;
            Cooled = cooled;
            StreakBonus = streakBonus;
        }

        public Reward Gift { get; }

        /// <summary>The calendar slot claimed (0 to 27).</summary>
        public int Slot { get; }

        /// <summary>The streak after the claim.</summary>
        public int Streak { get; }

        /// <summary>A missed day was forgiven by this week's grace.</summary>
        public bool Forgiven { get; }

        /// <summary>The break was long: the flame cooled to half.</summary>
        public bool Cooled { get; }

        /// <summary>The seventh-day Sigils; null on other days.</summary>
        public Reward StreakBonus { get; }
    }

    /// <summary>The family's Hearth: gifts claimed, the flame, the week's grace and the days claimed.</summary>
    public sealed class Hearth
    {
        /// <summary>Claimed days kept, so a clock set far back cannot claim a day twice.</summary>
        public const int KeepDays = 60;

        private readonly SortedSet<int> _claimedDays = new SortedSet<int>();

        /// <summary>Gifts claimed ever; the calendar slot is this modulo 28.</summary>
        public int Claimed { get; private set; }

        public int Streak { get; private set; }

        public int BestStreak { get; private set; }

        public int LastDay { get; private set; } = int.MinValue;

        /// <summary>The week whose grace was spent; int.MinValue when none.</summary>
        public int GraceWeek { get; private set; } = int.MinValue;

        public IReadOnlyCollection<int> ClaimedDays => _claimedDays;

        public int Slot => Claimed % HearthCalendar.Days;

        public int Cycle => Claimed / HearthCalendar.Days;

        public Reward NextGift => HearthCalendar.GiftAt(Slot, Cycle);

        /// <summary>
        /// A day can be claimed once. A day before the last claim cannot,
        /// unless it is so far back (<see cref="ClockGuard.ForgiveDays"/>) that
        /// the device's clock was reset rather than turned back.
        /// </summary>
        public bool CanClaim(int day) =>
            !_claimedDays.Contains(day) && (LastDay == int.MinValue || day >= LastDay || LastDay - day > ClockGuard.ForgiveDays);

        /// <summary>
        /// The streak as it will read when <paramref name="day"/> is claimed,
        /// without claiming: for the banner's flame.
        /// </summary>
        public int StreakIfClaimed(int day, out bool forgiven, out bool cooled)
        {
            forgiven = false;
            cooled = false;
            if (LastDay == int.MinValue) return 1;
            int gap = day - LastDay;
            if (gap <= 0) return Streak;
            if (gap == 1) return Streak + 1;
            if (gap == 2 && GraceWeek != LiveCalendar.WeekOf(day))
            {
                forgiven = true;
                return Streak + 1;
            }

            cooled = true;
            return Math.Max(1, Streak / 2) + 1;
        }

        /// <summary>Claims the day's gift; null when it was already claimed (or the day is before the last claim).</summary>
        public HearthClaim Claim(int day)
        {
            if (!CanClaim(day)) return null;
            int slot = Slot;
            var gift = NextGift;
            int streak = StreakIfClaimed(day, out bool forgiven, out bool cooled);
            if (forgiven) GraceWeek = LiveCalendar.WeekOf(day);
            Streak = streak;
            BestStreak = Math.Max(BestStreak, Streak);
            LastDay = day;
            Claimed++;
            _claimedDays.Add(day);
            while (_claimedDays.Count > KeepDays) _claimedDays.Remove(OldestBut(day));
            var bonus = Streak % HearthCalendar.StreakStep == 0 ? Reward.Sigils(HearthCalendar.StreakSigils) : null;
            return new HearthClaim(gift, slot, Streak, forgiven, cooled, bonus);
        }

        /// <summary>The oldest claimed day other than the one just claimed: after a clock reset that one can be the oldest, and forgetting it would give its gift again.</summary>
        private int OldestBut(int day)
        {
            foreach (int d in _claimedDays)
            {
                if (d != day) return d;
            }

            return day;
        }

        /// <summary>The flame a returning player sees before claiming: the streak, or half of it when the break was long.</summary>
        public int ShownStreak(int day)
        {
            if (LastDay == int.MinValue) return 0;
            if (_claimedDays.Contains(day)) return Streak;
            int s = StreakIfClaimed(day, out _, out bool cooled);
            return cooled ? s - 1 : Streak;
        }

        internal void Restore(int claimed, int streak, int best, int lastDay, int graceWeek, IEnumerable<int> days)
        {
            Claimed = Math.Max(0, claimed);
            Streak = Math.Max(0, streak);
            BestStreak = Math.Max(Streak, best);
            LastDay = lastDay;
            GraceWeek = graceWeek;
            foreach (int d in days) _claimedDays.Add(d);
        }
    }
}
