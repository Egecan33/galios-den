using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.World
{
    /// <summary>An enemy's moves, signature first, as the biome table lists them.</summary>
    public sealed class EnemyMoveSet
    {
        public EnemyMoveSet(string enemyId, params PatternId[] moves)
        {
            if (string.IsNullOrEmpty(enemyId)) throw new ArgumentException("An enemy id is needed.", nameof(enemyId));
            if (moves == null || moves.Length == 0) throw new ArgumentException("An enemy has at least its signature move.", nameof(moves));
            EnemyId = enemyId;
            Moves = moves;
        }

        public string EnemyId { get; }

        public IReadOnlyList<PatternId> Moves { get; }

        public PatternId Signature => Moves[0];
    }

    /// <summary>A boss's moves by phase: each phase adds the moves in its group.</summary>
    public sealed class BossMoveSet
    {
        private readonly PatternId[][] _phases;

        public BossMoveSet(EnemyKind boss, params PatternId[][] phases)
        {
            if (phases == null || phases.Length == 0) throw new ArgumentException("A boss has at least one phase.", nameof(phases));
            Boss = boss;
            _phases = phases;
        }

        public EnemyKind Boss { get; }

        /// <summary>Phases with a move of their own (three in every biome boss).</summary>
        public int AddingPhases => _phases.Length;

        /// <summary>The moves a phase adds; a phase past the last adds nothing.</summary>
        public IReadOnlyList<PatternId> Added(int phase) =>
            phase >= 1 && phase <= _phases.Length ? _phases[phase - 1] : (IReadOnlyList<PatternId>)Array.Empty<PatternId>();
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
            BossMoveSet boss,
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

        /// <summary>The boss at the end of the biome's third floor; null for the Deep, where all four return.</summary>
        public BossMoveSet Boss { get; }

        /// <summary>Common enemies that live here and fill its slots.</summary>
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
    /// the third. The Deep is always tier 3, and its bosses get a fourth phase.
    /// </para>
    /// </summary>
    public static class BiomeCatalog
    {
        public const int FloorsPerBiome = 3;

        /// <summary>Floor where the Deep starts and the den stops changing biome.</summary>
        public const int DeepFirstFloor = 13;

        public const int MaxTier = 3;

        /// <summary>Phases of a biome boss: it changes phase at 66% and 33% HP.</summary>
        public const int BossPhases = 3;

        /// <summary>Phases of a boss in the Deep; the fourth uses all its moves.</summary>
        public const int DeepBossPhases = 4;

        private static readonly IReadOnlyList<PatternId> Classic = new[] { PatternId.Strike, PatternId.Heavy };

        private static readonly BiomeInfo[] Biomes =
        {
            new BiomeInfo(BiomeId.Crypt, "The Crypt", "crypt",
                "Cold violet stone, candles and coffins. The dead still keep the door.",
                1,
                new BossMoveSet(EnemyKind.Galio,
                    new[] { PatternId.Strike, PatternId.Heavy }, new[] { PatternId.Charge }, new[] { PatternId.Sweep }),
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
                },
                new[]
                {
                    new EnemyMoveSet("servant", PatternId.Strike),
                    new EnemyMoveSet("monk", PatternId.WeakSpot),
                },
                new[] { MinigameId.Lockpick, MinigameId.RatChase }),
            new BiomeInfo(BiomeId.HexLibrary, "The Hex Library", "hex-library",
                "Teal and gold, floating books and green fire. Every page bites back.",
                4,
                new BossMoveSet(EnemyKind.Hexmother,
                    new[] { PatternId.Feint, PatternId.Sigil }, new[] { PatternId.Chant }, new[] { PatternId.Shadow }),
                new[]
                {
                    new EnemyMoveSet("shock-wizard", PatternId.Strike, PatternId.Sigil),
                    new EnemyMoveSet("earth-wizard", PatternId.Heavy, PatternId.Sigil, PatternId.WeakSpot),
                    new EnemyMoveSet("fire-wizard", PatternId.Sigil, PatternId.Bomb),
                    new EnemyMoveSet("windcaster-wizard", PatternId.Sweep, PatternId.Feint),
                    new EnemyMoveSet("wisp", PatternId.Shadow, PatternId.Strike),
                    new EnemyMoveSet("phantom", PatternId.Feint, PatternId.Shadow),
                    new EnemyMoveSet("dancing-demons", PatternId.Chant, PatternId.Twin),
                },
                null,
                new[] { MinigameId.RuneDoor, MinigameId.Brew }),
            new BiomeInfo(BiomeId.OssuaryForge, "The Ossuary Forge", "ossuary-forge",
                "Bone and ember, lava cracks and chains. The anvils never cool.",
                7,
                new BossMoveSet(EnemyKind.Colossus,
                    new[] { PatternId.Heavy, PatternId.WeakSpot }, new[] { PatternId.Volley }, new[] { PatternId.Grapple }),
                new[]
                {
                    new EnemyMoveSet("hungry-cyclops", PatternId.Heavy, PatternId.Grapple),
                    new EnemyMoveSet("grump", PatternId.Charge, PatternId.Heavy),
                    new EnemyMoveSet("mutant", PatternId.Flurry, PatternId.Bomb),
                    new EnemyMoveSet("giant-penguin", PatternId.Sweep, PatternId.Heavy),
                    new EnemyMoveSet("raging-warrior", PatternId.Heavy, PatternId.Flurry),
                    new EnemyMoveSet("warden", PatternId.Charge, PatternId.Strike),
                },
                null,
                new[] { MinigameId.Temper, MinigameId.SpikeRun }),
            new BiomeInfo(BiomeId.ShadowCourt, "The Shadow Court", "shadow-court",
                "Black marble, red banners and moonlight. Everyone here is somebody's shadow.",
                10,
                new BossMoveSet(EnemyKind.ShadeKnight,
                    new[] { PatternId.Shadow, PatternId.Twin }, new[] { PatternId.Sweep }, new[] { PatternId.Chant }),
                new[]
                {
                    new EnemyMoveSet("faceless-assassin", PatternId.Shadow, PatternId.Twin),
                    new EnemyMoveSet("slasher", PatternId.Twin, PatternId.Flurry),
                    new EnemyMoveSet("wanderer", PatternId.Strike, PatternId.Sweep),
                    new EnemyMoveSet("yourself-but-better", PatternId.Sweep, PatternId.Feint, PatternId.Chant),
                    new EnemyMoveSet("ninja-flamingo", PatternId.Volley, PatternId.Sweep),
                    new EnemyMoveSet("con-man", PatternId.Feint, PatternId.Bomb),
                    new EnemyMoveSet("oversized-spider", PatternId.Volley, PatternId.WeakSpot, PatternId.Shadow),
                },
                null,
                new[] { MinigameId.Lockpick, MinigameId.SpikeRun }),
            new BiomeInfo(BiomeId.Deep, "The Deep", "deep",
                "Every biome's colours, darker each floor. Nothing down here was meant to be beaten.",
                DeepFirstFloor,
                null,
                null,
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

        /// <summary>How many phases the boss guarding <paramref name="floor"/> has: 3, or 4 in the Deep.</summary>
        public static int BossPhaseCount(int floor) => BiomeFor(floor) == BiomeId.Deep ? DeepBossPhases : BossPhases;

        /// <summary>
        /// HP shares at which a boss enters phases 2, 3 (and 4): evenly spaced,
        /// so 66% and 33% for three phases, 75%, 50% and 25% for four.
        /// </summary>
        public static IReadOnlyList<double> PhaseThresholds(int phases)
        {
            if (phases < 1) throw new ArgumentOutOfRangeException(nameof(phases));
            var thresholds = new double[phases - 1];
            for (int i = 1; i < phases; i++) thresholds[i - 1] = 1.0 - (double)i / phases;
            return thresholds;
        }

        /// <summary>The common enemies that fill the biome's slots. The Deep draws from everyone.</summary>
        public static IReadOnlyList<EnemyDefinition> Pool(BiomeId biome)
        {
            var pool = new List<EnemyDefinition>();
            foreach (var definition in EnemyCatalog.Commons)
            {
                if (biome == BiomeId.Deep || HomeOf(definition.Id) == biome) pool.Add(definition);
            }

            return pool;
        }

        /// <summary>The one biome an enemy calls home: where it lives, roams from or rules.</summary>
        public static BiomeId HomeOf(string enemyId)
        {
            foreach (var biome in Biomes)
            {
                if (Lives(biome, enemyId)) return biome.Id;
            }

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

        /// <summary>
        /// The moves a boss uses in <paramref name="phase"/>: each phase adds a
        /// move to the last. Phase 4 (the Deep) uses all of them.
        /// </summary>
        public static IReadOnlyList<PatternId> BossMoves(EnemyKind boss, int phase)
        {
            if (phase < 1 || phase > DeepBossPhases) throw new ArgumentOutOfRangeException(nameof(phase), phase, "Phases run from 1 to 4.");
            var set = BossSet(boss);
            int upTo = phase >= DeepBossPhases ? set.AddingPhases : Math.Min(phase, set.AddingPhases);
            var moves = new List<PatternId>();
            for (int p = 1; p <= upTo; p++) moves.AddRange(set.Added(p));
            return moves;
        }

        public static BossMoveSet BossSet(EnemyKind boss)
        {
            foreach (var biome in Biomes)
            {
                if (biome.Boss != null && biome.Boss.Boss == boss) return biome.Boss;
            }

            throw new ArgumentOutOfRangeException(nameof(boss), boss, "Not a boss.");
        }

        private static EnemyMoveSet Find(string enemyId)
        {
            if (enemyId == null) throw new ArgumentNullException(nameof(enemyId));
            if (MoveSets.TryGetValue(enemyId, out var set)) return set;
            foreach (var boss in EnemyCatalog.Bosses)
            {
                if (boss.Id == enemyId) throw new ArgumentException($"'{enemyId}' is a boss; use BossMoves.", nameof(enemyId));
            }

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

            return biome.Boss != null && EnemyCatalog.BossDefinition(biome.Boss.Boss).Id == enemyId;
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
