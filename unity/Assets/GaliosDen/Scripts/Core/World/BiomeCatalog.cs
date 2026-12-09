using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.World
{
    /// <summary>
    /// An enemy's moves, signature first, as the biome table lists them.
    /// <see cref="PatternId.WeakSpot"/> in the list is not an attack: it marks
    /// an enemy that may show a weak spot on the hero's turn.
    /// </summary>
    public sealed class EnemyMoveSet
    {
        public EnemyMoveSet(string enemyId, params PatternId[] moves)
            : this(enemyId, false, moves)
        {
        }

        public EnemyMoveSet(string enemyId, bool alwaysShowsWeakSpot, params PatternId[] moves)
        {
            if (string.IsNullOrEmpty(enemyId)) throw new ArgumentException("An enemy id is needed.", nameof(enemyId));
            if (moves == null || moves.Length == 0) throw new ArgumentException("An enemy has at least its signature move.", nameof(moves));
            if (moves[0] == PatternId.WeakSpot) throw new ArgumentException("The signature move must be an attack.", nameof(moves));
            EnemyId = enemyId;
            Moves = moves;
            AlwaysShowsWeakSpot = alwaysShowsWeakSpot;
        }

        public string EnemyId { get; }

        public IReadOnlyList<PatternId> Moves { get; }

        public PatternId Signature => Moves[0];

        /// <summary>The One-Hit Monk: every hero turn is a weak spot, never the chain.</summary>
        public bool AlwaysShowsWeakSpot { get; }
    }

    /// <summary>How many attacks an enemy turn's combo holds, both ends inclusive.</summary>
    public readonly struct ComboRange
    {
        public ComboRange(int min, int max)
        {
            if (min < 1 || max < min) throw new ArgumentOutOfRangeException(nameof(max), $"Bad combo range {min}..{max}.");
            Min = min;
            Max = max;
        }

        public int Min { get; }

        public int Max { get; }

        public int Roll(IRandom random) => random.Range(Min, Max);

        /// <summary>The same range <paramref name="extra"/> attacks longer at both ends: elites, Cursed Blood.</summary>
        public ComboRange Longer(int extra)
        {
            if (extra < 0) throw new ArgumentOutOfRangeException(nameof(extra));
            return new ComboRange(Min + extra, Max + extra);
        }

        public override string ToString() => Min == Max ? Min.ToString() : $"{Min}-{Max}";
    }

    /// <summary>A region of the den: its look, residents, boss and favourite event rooms.</summary>
    public sealed class BiomeInfo
    {
        internal BiomeInfo(
            BiomeId id,
            string name,
            string paletteKey,
            string flavour,
            int firstFloor,
            BossId boss,
            EnemyMoveSet[] residents,
            EnemyMoveSet[] wanderers,
            MinigameId[] signatureRooms)
        {
            Id = id;
            Name = name;
            PaletteKey = paletteKey;
            Flavour = flavour;
            FirstFloor = firstFloor;
            Boss = boss;
            Residents = residents ?? Array.Empty<EnemyMoveSet>();
            Wanderers = wanderers ?? Array.Empty<EnemyMoveSet>();
            SignatureRooms = signatureRooms ?? Array.Empty<MinigameId>();
        }

        public BiomeId Id { get; }

        public string Name { get; }

        /// <summary>Key the presentation maps to colours, fog and props.</summary>
        public string PaletteKey { get; }

        /// <summary>One line for the floor banner and the codex.</summary>
        public string Flavour { get; }

        public int FirstFloor { get; }

        /// <summary>The boss at the end of the biome's third floor; the First Keeper for the Deep (floor 15).</summary>
        public BossId Boss { get; }

        /// <summary>Common enemies that live here and fill its slots. The Deep's four natives live only there.</summary>
        public IReadOnlyList<EnemyMoveSet> Residents { get; }

        /// <summary>
        /// Enemies first met here that roam every floor from 2 on instead of
        /// filling the pool: the Servant of Galio and the One-Hit Monk.
        /// </summary>
        public IReadOnlyList<EnemyMoveSet> Wanderers { get; }

        /// <summary>Event rooms this biome favours (x3 weight); none for the Deep, which is uniform.</summary>
        public IReadOnlyList<MinigameId> SignatureRooms { get; }
    }

    /// <summary>
    /// The level design of unity/DESIGN.md: which biome a floor is in, who
    /// lives there and which moves they use at each tier.
    /// <para>
    /// Tiers: within a biome an enemy uses only its signature move on the
    /// first floor, adds its second on the second floor and its full set on
    /// the third. The Deep is always tier 3. Bosses live in <see cref="BossCatalog"/>.
    /// </para>
    /// </summary>
    public static class BiomeCatalog
    {
        public const int FloorsPerBiome = 3;

        /// <summary>Floor where the Deep starts and the den stops changing biome.</summary>
        public const int DeepFirstFloor = 13;

        public const int MaxTier = 3;

        /// <summary>Chance a hero turn shows the weak spot instead of the attack chain, for enemies that have one.</summary>
        public const int WeakSpotTurnPercent = 50;

        /// <summary>Longest combo on the first, second and third floor of a biome.</summary>
        public static readonly IReadOnlyList<int> ComboMaxByTier = new[] { 1, 2, 3 };

        /// <summary>Longest combo of a boss, anywhere, and of every enemy in the Deep.</summary>
        public const int BossComboMax = 4;

        public const int DeepComboMax = 4;

        public const int ComboMin = 1;

        private static readonly IReadOnlyList<PatternId> Classic = new[] { PatternId.Strike, PatternId.Heavy };

        private static readonly BiomeInfo[] Biomes =
        {
            new BiomeInfo(BiomeId.Crypt, "The Crypt", "crypt",
                "Cold violet stone, candles and coffins. The dead still keep the door.",
                1,
                BossId.Galio,
                new[]
                {
                    new EnemyMoveSet("skeletons", PatternId.Strike, PatternId.Twin),
                    new EnemyMoveSet("baby-zombie", PatternId.Strike),
                    new EnemyMoveSet("zombie", PatternId.Heavy, PatternId.Strike),
                    new EnemyMoveSet("ghoul", PatternId.Strike, PatternId.Grapple),
                    new EnemyMoveSet("vampire", PatternId.Strike, PatternId.Grapple),
                    new EnemyMoveSet("craving-giant-rat", PatternId.Twin, PatternId.Flurry),
                    new EnemyMoveSet("silver-rat", PatternId.Strike, PatternId.Sweep),
                    new EnemyMoveSet("gold-rat", PatternId.Strike),
                    new EnemyMoveSet("gravedigger", PatternId.Heavy, PatternId.Sweep),
                    new EnemyMoveSet("coffin-mimic", PatternId.Grapple, PatternId.Heavy),
                    new EnemyMoveSet("candle-wraith", PatternId.Twin, PatternId.Flurry),
                    new EnemyMoveSet("bone-hound", PatternId.Twin, PatternId.Strike),
                },
                new[]
                {
                    new EnemyMoveSet("servant", PatternId.Strike),
                    new EnemyMoveSet("monk", true, PatternId.Strike, PatternId.WeakSpot),
                },
                new[] { MinigameId.Lockpick, MinigameId.RatChase, MinigameId.SkullCups }),
            new BiomeInfo(BiomeId.HexLibrary, "The Hex Library", "hex-library",
                "Teal and gold, floating books and green fire. Every page bites back.",
                4,
                BossId.Hexmother,
                new[]
                {
                    new EnemyMoveSet("shock-wizard", PatternId.Strike, PatternId.Sigil),
                    new EnemyMoveSet("earth-wizard", PatternId.Heavy, PatternId.Sigil, PatternId.WeakSpot),
                    new EnemyMoveSet("fire-wizard", PatternId.Sigil, PatternId.Bomb),
                    new EnemyMoveSet("windcaster-wizard", PatternId.Sweep, PatternId.Feint),
                    new EnemyMoveSet("wisp", PatternId.Shadow, PatternId.Strike),
                    new EnemyMoveSet("phantom", PatternId.Feint, PatternId.Shadow),
                    new EnemyMoveSet("dancing-demons", PatternId.Chant, PatternId.Twin),
                    new EnemyMoveSet("ink-imp", PatternId.Feint, PatternId.Bomb),
                    new EnemyMoveSet("librarian-lich", PatternId.Sigil, PatternId.Chant),
                    new EnemyMoveSet("living-tome", PatternId.Flurry, PatternId.Sigil),
                    new EnemyMoveSet("crystal-golem", PatternId.Heavy, PatternId.Charge, PatternId.WeakSpot),
                },
                null,
                new[] { MinigameId.RuneDoor, MinigameId.Brew }),
            new BiomeInfo(BiomeId.OssuaryForge, "The Ossuary Forge", "ossuary-forge",
                "Bone and ember, lava cracks and chains. The anvils never cool.",
                7,
                BossId.Colossus,
                new[]
                {
                    new EnemyMoveSet("hungry-cyclops", PatternId.Heavy, PatternId.Grapple),
                    new EnemyMoveSet("grump", PatternId.Charge, PatternId.Heavy),
                    new EnemyMoveSet("mutant", PatternId.Flurry, PatternId.Bomb),
                    new EnemyMoveSet("giant-penguin", PatternId.Sweep, PatternId.Heavy),
                    new EnemyMoveSet("raging-warrior", PatternId.Heavy, PatternId.Flurry),
                    new EnemyMoveSet("warden", PatternId.Charge, PatternId.Strike),
                    new EnemyMoveSet("forge-golem", PatternId.Charge, PatternId.Heavy),
                    new EnemyMoveSet("ember-bats", PatternId.Volley, PatternId.Flurry),
                    new EnemyMoveSet("chain-jailer", PatternId.Grapple, PatternId.Sweep),
                    new EnemyMoveSet("slag-slime", PatternId.Bomb, PatternId.Grapple),
                },
                null,
                new[] { MinigameId.Temper, MinigameId.SpikeRun, MinigameId.ChainHaul }),
            new BiomeInfo(BiomeId.ShadowCourt, "The Shadow Court", "shadow-court",
                "Black marble, red banners and moonlight. Everyone here is somebody's shadow.",
                10,
                BossId.ShadeKnight,
                new[]
                {
                    new EnemyMoveSet("faceless-assassin", PatternId.Shadow, PatternId.Twin),
                    new EnemyMoveSet("slasher", PatternId.Twin, PatternId.Flurry),
                    new EnemyMoveSet("wanderer", PatternId.Strike, PatternId.Sweep),
                    new EnemyMoveSet("yourself-but-better", PatternId.Sweep, PatternId.Feint, PatternId.Chant),
                    new EnemyMoveSet("ninja-flamingo", PatternId.Volley, PatternId.Sweep),
                    new EnemyMoveSet("con-man", PatternId.Feint, PatternId.Bomb),
                    new EnemyMoveSet("oversized-spider", PatternId.Volley, PatternId.WeakSpot, PatternId.Shadow),
                    new EnemyMoveSet("masked-courtier", PatternId.Feint, PatternId.Chant),
                    new EnemyMoveSet("royal-executioner", PatternId.Heavy, PatternId.Charge),
                    new EnemyMoveSet("twin-shadows", PatternId.Twin, PatternId.Sweep, PatternId.Shadow),
                    new EnemyMoveSet("crossbow-guard", PatternId.Volley, PatternId.Strike),
                },
                null,
                new[] { MinigameId.Lockpick, MinigameId.SpikeRun, MinigameId.DartHall }),
            new BiomeInfo(BiomeId.Deep, "The Deep", "deep",
                "Every biome's colours, darker each floor. Nothing down here was meant to be beaten.",
                DeepFirstFloor,
                BossId.FirstKeeper,
                new[]
                {
                    new EnemyMoveSet("abyss-eye", PatternId.Shadow, PatternId.Volley, PatternId.WeakSpot),
                    new EnemyMoveSet("rust-sentinel", PatternId.Charge, PatternId.Heavy, PatternId.Sweep),
                    new EnemyMoveSet("den-leech", PatternId.Grapple, PatternId.Flurry),
                    new EnemyMoveSet("mirror-shade", PatternId.Feint, PatternId.Chant, PatternId.Sweep),
                },
                null,
                null),
        };

        private static readonly Dictionary<string, EnemyMoveSet> MoveSets = IndexMoveSets();

        public static IReadOnlyList<BiomeInfo> All => Biomes;

        /// <summary>Strike and Heavy only: the original rules of the Classic mode.</summary>
        public static IReadOnlyList<PatternId> ClassicMoves => Classic;

        public static BiomeInfo Get(BiomeId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Biomes.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Biomes[index];
        }

        /// <summary>1-3 Crypt, 4-6 Hex Library, 7-9 Ossuary Forge, 10-12 Shadow Court, 13 and on the Deep.</summary>
        public static BiomeId BiomeFor(int floor)
        {
            RequireFloor(floor);
            if (floor >= DeepFirstFloor) return BiomeId.Deep;
            return (BiomeId)((floor - 1) / FloorsPerBiome);
        }

        public static BiomeInfo InfoFor(int floor) => Get(BiomeFor(floor));

        /// <summary>1, 2 or 3: the floor's place in its biome. The Deep is always 3.</summary>
        public static int TierFor(int floor)
        {
            RequireFloor(floor);
            return floor >= DeepFirstFloor ? MaxTier : (floor - 1) % FloorsPerBiome + 1;
        }

        /// <summary>
        /// The commons that fill the biome's slots, by their move sets. The
        /// Deep draws from everyone: the four biomes' residents and its own
        /// four natives, who appear nowhere else and so never before floor 13.
        /// </summary>
        public static IReadOnlyList<EnemyMoveSet> Pool(BiomeId biome)
        {
            if (biome != BiomeId.Deep) return Get(biome).Residents;
            var pool = new List<EnemyMoveSet>();
            foreach (var info in Biomes) pool.AddRange(info.Residents);
            return pool;
        }

        /// <summary>The pool of the biome <paramref name="floor"/> is in.</summary>
        public static IReadOnlyList<EnemyMoveSet> PoolFor(int floor) => Pool(BiomeFor(floor));

        /// <summary>True when <paramref name="enemyId"/> may fill a common slot on <paramref name="floor"/>.</summary>
        public static bool CanAppearOn(string enemyId, int floor)
        {
            foreach (var set in PoolFor(floor))
            {
                if (set.EnemyId == enemyId) return true;
            }

            return false;
        }

        /// <summary>Every common with a move set, biome by biome: 48.</summary>
        public static IReadOnlyList<EnemyMoveSet> AllResidents => Pool(BiomeId.Deep);

        /// <summary>The one biome an enemy calls home: where it lives, roams from or rules (the First Keeper and Ultimate Galio: the Deep).</summary>
        public static BiomeId HomeOf(string enemyId)
        {
            foreach (var biome in Biomes)
            {
                if (Lives(biome, enemyId)) return biome.Id;
            }

            // A boss no biome names as its own (the secret one) lives where the boss table says.
            var boss = BossCatalog.FromEnemyId(enemyId);
            if (boss.HasValue) return BossCatalog.Get(boss.Value).Home;

            throw new ArgumentException($"Enemy '{enemyId}' has no home biome.", nameof(enemyId));
        }

        /// <summary>The enemy's whole move set, signature first.</summary>
        public static IReadOnlyList<PatternId> AllMoves(string enemyId) => Find(enemyId).Moves;

        /// <summary>The moves an enemy uses on <paramref name="floor"/>: cut to the floor's tier, all of them in the Deep.</summary>
        public static IReadOnlyList<PatternId> MovesFor(string enemyId, int floor) => MovesForTier(enemyId, TierFor(floor));

        /// <summary>The first <paramref name="tier"/> moves, or the whole set from tier 3.</summary>
        public static IReadOnlyList<PatternId> MovesForTier(string enemyId, int tier)
        {
            if (tier < 1) throw new ArgumentOutOfRangeException(nameof(tier));
            var moves = Find(enemyId).Moves;
            if (tier >= MaxTier || tier >= moves.Count) return moves;
            var cut = new PatternId[tier];
            for (int i = 0; i < tier; i++) cut[i] = moves[i];
            return cut;
        }

        /// <summary>The attacks an enemy may put in a combo on <paramref name="floor"/>: its moves without Weak Spot.</summary>
        public static IReadOnlyList<PatternId> AttackMovesFor(string enemyId, int floor) => WithoutWeakSpot(MovesFor(enemyId, floor));

        /// <summary>True when, on <paramref name="floor"/>, the enemy may show a weak spot on the hero's turn.</summary>
        public static bool ShowsWeakSpot(string enemyId, int floor) =>
            Find(enemyId).AlwaysShowsWeakSpot || Contains(MovesFor(enemyId, floor), PatternId.WeakSpot);

        /// <summary>Chance a hero turn against this enemy is a weak spot: 0, 50, or 100 for the Monk.</summary>
        public static int WeakSpotPercent(string enemyId, int floor)
        {
            if (Find(enemyId).AlwaysShowsWeakSpot) return 100;
            return ShowsWeakSpot(enemyId, floor) ? WeakSpotTurnPercent : 0;
        }

        /// <summary>
        /// Attacks per enemy turn: 1 on a biome's first floor, 1 to 2 on its
        /// second, 1 to 3 on its third; up to 4 for bosses and in the Deep.
        /// </summary>
        public static ComboRange ComboRangeFor(int floor, bool isBoss)
        {
            if (isBoss) return new ComboRange(ComboMin, BossComboMax);
            if (BiomeFor(floor) == BiomeId.Deep) return new ComboRange(ComboMin, DeepComboMax);
            return new ComboRange(ComboMin, ComboMaxByTier[TierFor(floor) - 1]);
        }

        private static IReadOnlyList<PatternId> WithoutWeakSpot(IReadOnlyList<PatternId> moves)
        {
            var attacks = new List<PatternId>(moves.Count);
            foreach (var move in moves)
            {
                if (move != PatternId.WeakSpot) attacks.Add(move);
            }

            return attacks;
        }

        private static bool Contains(IReadOnlyList<PatternId> moves, PatternId move)
        {
            for (int i = 0; i < moves.Count; i++)
            {
                if (moves[i] == move) return true;
            }

            return false;
        }

        private static EnemyMoveSet Find(string enemyId)
        {
            if (enemyId == null) throw new ArgumentNullException(nameof(enemyId));
            if (MoveSets.TryGetValue(enemyId, out var set)) return set;
            if (BossCatalog.FromEnemyId(enemyId).HasValue) throw new ArgumentException($"'{enemyId}' is a boss; use BossCatalog.Moves.", nameof(enemyId));

            throw new ArgumentException($"No moves for enemy '{enemyId}'.", nameof(enemyId));
        }

        private static bool Lives(BiomeInfo biome, string enemyId)
        {
            foreach (var set in biome.Residents)
            {
                if (set.EnemyId == enemyId) return true;
            }

            foreach (var set in biome.Wanderers)
            {
                if (set.EnemyId == enemyId) return true;
            }

            return BossCatalog.Get(biome.Boss).EnemyId == enemyId;
        }

        private static Dictionary<string, EnemyMoveSet> IndexMoveSets()
        {
            var index = new Dictionary<string, EnemyMoveSet>();
            foreach (var biome in Biomes)
            {
                foreach (var set in biome.Residents) index.Add(set.EnemyId, set);
                foreach (var set in biome.Wanderers) index.Add(set.EnemyId, set);
            }

            return index;
        }

        private static void RequireFloor(int floor)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor), floor, "Floors start at 1.");
        }
    }
}
