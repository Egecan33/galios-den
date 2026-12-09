using System;
using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The game's door to the leaderboards: one <see cref="FallbackLeaderboards"/>
    /// per family, over the local boards (simulated rival houses) and the
    /// online service when there is one and the player has not switched it
    /// off in Settings (<see cref="Progression.OnlineBoards"/>). Switched off,
    /// nothing is sent or fetched. The director ticks it every frame so
    /// online calls can time out. See docs/LEADERBOARDS.md.
    /// </summary>
    public static class LiveBoards
    {
        private static Progression _family;
        private static LocalLeaderboards _local;
        private static FallbackLeaderboards _boards;
        private static ILeaderboards _remoteUsed;
        private static bool _online;

        /// <summary>A fixed online service (tests), or null. Wins over <see cref="RemoteFor"/>.</summary>
        public static ILeaderboards Remote { get; set; }

        /// <summary>Makes the online service for a family (set once at start when the game has one), or null.</summary>
        public static Func<Progression, ILeaderboards> RemoteFor { get; set; }

        /// <summary>Whether the game has an online service at all (whatever the player's switch says).</summary>
        public static bool Available => Remote != null || RemoteFor != null;

        public static FallbackLeaderboards For(Progression family)
        {
            bool online = family != null && family.OnlineBoards && Available;
            if (_family != family || _boards == null || online != _online || (online && Remote != null && Remote != _remoteUsed))
            {
                _family = family;
                _online = online;
                _local = new LocalLeaderboards(family);
                _remoteUsed = online ? Remote ?? RemoteFor(family) : null;
                _boards = new FallbackLeaderboards(_remoteUsed, _local, family);
            }

            return _boards;
        }

        /// <summary>Forgets the boards (tests, and a new family).</summary>
        public static void Reset()
        {
            _family = null;
            _boards = null;
            _local = null;
            _remoteUsed = null;
        }

        /// <summary>The local boards behind <see cref="For"/> (for warming a field a rival at a time).</summary>
        public static LocalLeaderboards Local(Progression family)
        {
            For(family);
            return _local;
        }

        public static void Tick(double now) => _boards?.Tick(now);

        /// <summary>"1st", "2nd", "3rd", "11th"...</summary>
        public static string Ordinal(int n)
        {
            int tens = n % 100;
            string suffix = tens >= 11 && tens <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
            return n + suffix;
        }

        /// <summary>"80 Renown, 50 gold" for a set of rewards (the daily cap's Renown noted).</summary>
        public static string Describe(IEnumerable<RewardResult> results)
        {
            var text = new StringBuilder();
            int instead = 0;
            foreach (var r in results)
            {
                if (r == null) continue;
                instead += r.RenownInstead;
                if (r.Asked.IsCurrency && r.Granted <= 0) continue;
                if (text.Length > 0) text.Append(", ");
                text.Append(r.Asked.IsCurrency ? new Reward(r.Asked.Kind, r.Granted).Text : r.Asked.Text);
                if (r.DuplicateSigils > 0) text.Append(" (owned: ").Append(r.DuplicateSigils).Append(" Sigils)");
            }

            if (instead > 0) text.Append(text.Length > 0 ? ", " : string.Empty).Append(instead).Append(" Renown over today's cap");
            return text.ToString();
        }

        public static string Describe(IReadOnlyList<Reward> rewards)
        {
            var text = new StringBuilder();
            foreach (var r in rewards)
            {
                if (text.Length > 0) text.Append(" + ");
                text.Append(r.Text);
            }

            return text.ToString();
        }

        public static IconId IconOf(Reward reward)
        {
            switch (reward.Kind)
            {
                case RewardKind.Gold: return IconId.Coin;
                case RewardKind.Shards: return IconId.Heirloom;
                case RewardKind.Sigils: return IconId.Sigil;
                case RewardKind.Renown: return IconId.Laurel;
                case RewardKind.Pack: return IconId.Vault;
                case RewardKind.Gear: return IconId.Forge;
                case RewardKind.Title: return IconId.Laurel;
                default:
                    var info = CosmeticCatalog.Get(reward.Id);
                    return info != null ? Art.HouseStyle.IconOf(info) : IconId.Star;
            }
        }
    }
}
