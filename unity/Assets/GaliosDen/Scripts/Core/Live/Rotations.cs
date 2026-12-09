using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Live
{
    /// <summary>The Daily Den's rule of the day.</summary>
    public enum MutatorId
    {
        GildedPeril,
        DryFlasks,
        IronHides,
        QuickWindups,
        OpenDoors,
        NoRest,
        RestlessBosses,
        LongCombos,
        RatTide,
        GlassDen,
        EliteHunt,
        BrimmingFocus,
        RageFeast,
        FadingRings,
    }

    /// <summary>One mutator: its name, its rule in a line, and what it does to the day's heir and den.</summary>
    public sealed class MutatorInfo
    {
        internal MutatorInfo(MutatorId id, string name, string rule, Action<HeroProfile> apply)
        {
            Id = id;
            Name = name;
            Rule = rule;
            Apply = apply;
        }

        public MutatorId Id { get; }

        public string Name { get; }

        /// <summary>The rule, one short line ("Gold x2, but foes hit 60% harder").</summary>
        public string Rule { get; }

        internal Action<HeroProfile> Apply { get; }
    }

    /// <summary>
    /// The Daily Den's mutators: one a day from the UTC date, never the same
    /// two days running. Each is a real rule on systems the den already has
    /// (gold, potions, enemy health and damage, tempo, rooms, bosses, elites,
    /// Focus, rage, the rings). The rival houses play under it too.
    /// </summary>
    public static class Mutators
    {
        private const ulong Salt = 0xA54FF53A5F1D36F1UL;

        private static readonly MutatorInfo[] Rows =
        {
            new MutatorInfo(MutatorId.GildedPeril, "Gilded Peril", "All gold x2, but foes hit 60% harder.", p =>
            {
                p.RunGoldScale *= 2;
                p.EnemyDamageScale *= 1.6;
            }),
            new MutatorInfo(MutatorId.DryFlasks, "Dry Flasks", "No potions at all. Your heir has 40% more health.", p =>
            {
                p.StartingHealthPotions = 0;
                p.StartingRagePotions = 0;
                p.PotionDropScale = 0;
                p.NoEventPotions = true;
                p.MaxHp = (int)Math.Round(p.MaxHp * 1.4);
            }),
            new MutatorInfo(MutatorId.IronHides, "Iron Hides", "Foes have 35% more health and drop 30% more gold.", p =>
            {
                p.EnemyHpScale *= 1.35;
                p.KillGoldScale *= 1.3;
            }),
            new MutatorInfo(MutatorId.QuickWindups, "Quick Wind-ups", "Every attack winds up 15% faster.", p => p.PatternSpeedScale *= 1.15),
            new MutatorInfo(MutatorId.OpenDoors, "Open Doors", "Event rooms come twice as often.", p => p.EventRoomScale *= 2),
            new MutatorInfo(MutatorId.NoRest, "No Rest", "No event rooms. One extra health potion.", p =>
            {
                p.NoEvents = true;
                p.StartingHealthPotions += 1;
            }),
            new MutatorInfo(MutatorId.RestlessBosses, "Restless Bosses", "Bosses start in their second phase. Gold x1.3.", p =>
            {
                p.BossStartPhase = Math.Max(p.BossStartPhase, 2);
                p.RunGoldScale *= 1.3;
            }),
            new MutatorInfo(MutatorId.LongCombos, "Long Combos", "Every combo has one more attack.", p => p.ComboLengthBonus += 1),
            new MutatorInfo(MutatorId.RatTide, "Rat Tide", "A Gold Rat waits on every floor.", p => p.GoldRatEveryFloor = true),
            new MutatorInfo(MutatorId.GlassDen, "Glass Den", "Everyone has 40% less health: you and your foes.", p =>
            {
                p.MaxHp = Math.Max(1, (int)Math.Round(p.MaxHp * 0.6));
                p.EnemyHpScale *= 0.6;
            }),
            new MutatorInfo(MutatorId.EliteHunt, "Elite Hunt", "Every floor's fourth fight is an elite.", p => p.EliteEveryFloor = true),
            new MutatorInfo(MutatorId.BrimmingFocus, "Brimming Focus", "Start with a full Focus bar.", p => p.StartingFocus = Math.Max(p.StartingFocus, p.FocusNeeded)),
            new MutatorInfo(MutatorId.RageFeast, "Rage Feast", "Start with two rage potions; rage hits harder.", p =>
            {
                p.StartingRagePotions += 2;
                p.RageChargeBonus += 1;
            }),
            new MutatorInfo(MutatorId.FadingRings, "Fading Rings", "Every ring fades halfway: trust the drum.", p =>
            {
                if (!p.Timing.NeverFadeRings) p.Timing.AlwaysFadeRings = true;
            }),
        };

        public static IReadOnlyList<MutatorInfo> All => Rows;

        public static MutatorInfo Get(MutatorId id) => Rows[(int)id];

        /// <summary>
        /// The mutator of a live day. Days come in blocks of fourteen that show
        /// every mutator once, in a shuffled order; a block never opens with
        /// the mutator the last block closed on, so no mutator runs two days.
        /// </summary>
        public static MutatorInfo ForDay(int day) => Rows[Order(day)];

        /// <summary>The mutator for a yyyy-mm-dd date.</summary>
        public static MutatorInfo ForDate(int year, int month, int day) =>
            ForDay(LiveCalendar.DayIndex(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc)));

        /// <summary>Changes the day's profile by the mutator.</summary>
        public static void Apply(MutatorInfo mutator, HeroProfile profile)
        {
            if (mutator == null || profile == null) return;
            mutator.Apply(profile);
        }

        private static int Order(int day)
        {
            int n = Rows.Length;
            int block = LiveCalendar.FloorDiv(day, n);
            int slot = day - block * n;
            var order = LiveRandom.Permutation(n, LiveRandom.Hash(block, Salt));
            var before = LiveRandom.Permutation(n, LiveRandom.Hash(block - 1, Salt));
            if (order[0] == before[n - 1])
            {
                int t = order[0];
                order[0] = order[1];
                order[1] = t;
            }

            return order[slot];
        }
    }

    /// <summary>What a week puts in the light.</summary>
    public enum ThemeKind
    {
        /// <summary>A featured class: its runs score more on the weekly board, and one weekly deed asks for it.</summary>
        Class,

        /// <summary>A boss of the week: beating it is worth double Renown.</summary>
        Boss,

        /// <summary>A delving week: floors cleared past the fifth are worth double Renown.</summary>
        Delve,
    }

    /// <summary>The week's theme.</summary>
    public sealed class WeeklyTheme
    {
        internal WeeklyTheme(int index, ThemeKind kind, string name, string line, HeroClassId? heroClass, BossId? boss)
        {
            Index = index;
            Kind = kind;
            Name = name;
            Line = line;
            Class = heroClass;
            Boss = boss;
        }

        public int Index { get; }
        public ThemeKind Kind { get; }
        public string Name { get; }
        public string Line { get; }

        /// <summary>The featured class; null unless <see cref="ThemeKind.Class"/>.</summary>
        public HeroClassId? Class { get; }

        /// <summary>The boss of the week; null unless <see cref="ThemeKind.Boss"/>.</summary>
        public BossId? Boss { get; }

        /// <summary>The weekly board's multiplier for a run of a class.</summary>
        public double WeeklyScaleFor(HeroClassId heroClass) => Class.HasValue && Class.Value == heroClass ? WeeklyThemes.FeaturedClassBonus : 1;
    }

    /// <summary>
    /// Ten weekly themes, one a week from the week number, cycling through
    /// a shuffled order so all ten come before any repeats.
    /// </summary>
    public static class WeeklyThemes
    {
        /// <summary>The featured class's runs score this much more on the weekly board.</summary>
        public const double FeaturedClassBonus = 1.15;

        private const ulong Salt = 0x510E527FADE682D1UL;

        private static readonly WeeklyTheme[] Rows =
        {
            new WeeklyTheme(0, ThemeKind.Class, "Knight's Week", "Knights score 15% more on the weekly board.", HeroClassId.Knight, null),
            new WeeklyTheme(1, ThemeKind.Class, "Duelist's Week", "Duelists score 15% more on the weekly board.", HeroClassId.Duelist, null),
            new WeeklyTheme(2, ThemeKind.Class, "Brute's Week", "Brutes score 15% more on the weekly board.", HeroClassId.Brute, null),
            new WeeklyTheme(3, ThemeKind.Class, "Alchemist's Week", "Alchemists score 15% more on the weekly board.", HeroClassId.Alchemist, null),
            new WeeklyTheme(4, ThemeKind.Class, "Bard's Week", "Bards score 15% more on the weekly board.", HeroClassId.Bard, null),
            new WeeklyTheme(5, ThemeKind.Boss, "Gabalio's Week", "Beating Gatekeeper Gabalio is worth double Renown.", null, BossId.Galio),
            new WeeklyTheme(6, ThemeKind.Boss, "The Hexmother's Week", "Beating the Hexmother is worth double Renown.", null, BossId.Hexmother),
            new WeeklyTheme(7, ThemeKind.Boss, "The Colossus's Week", "Beating the Bone Colossus is worth double Renown.", null, BossId.Colossus),
            new WeeklyTheme(8, ThemeKind.Boss, "The Shade Knight's Week", "Beating the Shade Knight is worth double Renown.", null, BossId.ShadeKnight),
            new WeeklyTheme(9, ThemeKind.Delve, "Delvers' Week", "Every floor cleared past the fifth is worth double Renown.", null, null),
        };

        public static IReadOnlyList<WeeklyTheme> All => Rows;

        public static WeeklyTheme ForWeek(int week)
        {
            int cycle = LiveCalendar.FloorDiv(week, Rows.Length);
            int slot = week - cycle * Rows.Length;
            var order = LiveRandom.Permutation(Rows.Length, LiveRandom.Hash(cycle, Salt));
            return Rows[order[slot]];
        }

        public static WeeklyTheme ForDay(int day) => ForWeek(LiveCalendar.WeekOf(day));
    }

    /// <summary>A 28-day season: a name, a board and a reward track.</summary>
    public sealed class SeasonInfo
    {
        internal SeasonInfo(int index, string name, string cosmetic)
        {
            Index = index;
            Name = name;
            Cosmetic = cosmetic;
        }

        public int Index { get; }
        public string Name { get; }

        /// <summary>The season track's cosmetic (it comes round again in a later season).</summary>
        public string Cosmetic { get; }

        public int FirstDay => LiveCalendar.FirstDayOfSeason(Index);

        public int LastDay => FirstDay + LiveCalendar.DaysPerSeason - 1;
    }

    /// <summary>One tier of a season's track: the season's Renown it needs and what it gives.</summary>
    public sealed class SeasonTier
    {
        internal SeasonTier(int tier, int renown, Reward reward)
        {
            Tier = tier;
            Renown = renown;
            Reward = reward;
        }

        public int Tier { get; }
        public int Renown { get; }
        public Reward Reward { get; }
    }

    /// <summary>
    /// Seasons of 28 days from the calendar's epoch, named in a cycle of
    /// eight. A season's track pays out as Renown earned in the season
    /// crosses each tier; a tier reached is paid at once, so nothing waits
    /// to expire. The season cosmetic cycles through the five season items.
    /// </summary>
    public static class Seasons
    {
        private static readonly string[] Names =
        {
            "Season of Embers", "Season of Frost", "Season of the Hexmother", "Season of Bones",
            "Season of Shades", "Season of the Gate", "Season of Lanterns", "Season of the Deep",
        };

        private static readonly string[] SeasonCosmetics =
        {
            "device:skull", "cloak:night", "trail:shadow", "decor:brazier", "title:season",
        };

        public static SeasonInfo ForSeason(int index)
        {
            int name = index - LiveCalendar.FloorDiv(index, Names.Length) * Names.Length;
            int cosmetic = index - LiveCalendar.FloorDiv(index, SeasonCosmetics.Length) * SeasonCosmetics.Length;
            return new SeasonInfo(index, Names[name], SeasonCosmetics[cosmetic]);
        }

        public static SeasonInfo ForDay(int day) => ForSeason(LiveCalendar.SeasonOf(day));

        /// <summary>The eight tiers of a season's track.</summary>
        public static IReadOnlyList<SeasonTier> Track(SeasonInfo season)
        {
            if (season == null) throw new ArgumentNullException(nameof(season));
            return new[]
            {
                new SeasonTier(1, 1000, Reward.Sigils(10)),
                new SeasonTier(2, 2500, Reward.Shards(15)),
                new SeasonTier(3, 4500, Reward.Sigils(15)),
                new SeasonTier(4, 7000, Reward.Pack(Gear.PackId.CryptCache)),
                new SeasonTier(5, 10000, Reward.Sigils(20)),
                new SeasonTier(6, 13500, Reward.Shards(25)),
                new SeasonTier(7, 17500, Reward.Cosmetic(season.Cosmetic)),
                new SeasonTier(8, 22000, Reward.Sigils(30)),
            };
        }
    }

    /// <summary>Deterministic hashing and shuffles for the live rotations: the same numbers on every device.</summary>
    public static class LiveRandom
    {
        public static ulong Mix(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public static ulong Hash(int value, ulong salt) => Mix(unchecked((ulong)(long)value) ^ salt);

        public static ulong Hash(int a, int b, ulong salt) => Mix(Hash(a, salt) ^ unchecked((ulong)(long)b * 0xD6E8FEB86659FD93UL));

        /// <summary>A Fisher-Yates order of 0..n-1 from a seed.</summary>
        public static int[] Permutation(int n, ulong seed)
        {
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            ulong state = seed;
            for (int i = n - 1; i > 0; i--)
            {
                state = Mix(state);
                int j = (int)(state % (ulong)(i + 1));
                int t = order[i];
                order[i] = order[j];
                order[j] = t;
            }

            return order;
        }
    }
}
