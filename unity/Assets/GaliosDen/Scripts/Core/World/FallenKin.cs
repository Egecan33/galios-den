using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.World
{
    /// <summary>
    /// The family's dead stay in the den (unity/DESIGN.md). From floor 2 on,
    /// on a floor where an ancestor fell, the fourth slot can be that
    /// ancestor's shade: 50% of the time, at most once per floor. It looks
    /// like the fallen heir, fights with its class's moves at HP x1.3, and
    /// beating it returns 25% of the gold that heir lost and lays it to rest.
    /// </summary>
    public static class FallenKinRules
    {
        /// <summary>The id the enemy catalog should give the shade.</summary>
        public const string EnemyId = "fallen-kin";

        public const int FirstFloor = 2;

        public const int Slot = 4;

        public const int Percent = 50;

        /// <summary>A floor has one fourth slot, so a shade appears at most once per floor.</summary>
        public const int MaxPerFloor = 1;

        public const double HpScale = 1.3;

        /// <summary>Share of the fallen heir's lost gold that beating the shade returns.</summary>
        public const int GoldReturnPercent = 25;

        private static readonly PatternId[][] ClassMoves =
        {
            new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge },  // Knight
            new[] { PatternId.Twin, PatternId.Feint, PatternId.Sweep },     // Duelist
            new[] { PatternId.Heavy, PatternId.Charge, PatternId.Grapple }, // Brute
            new[] { PatternId.Bomb, PatternId.Sigil, PatternId.Flurry },    // Alchemist
            new[] { PatternId.Chant, PatternId.Shadow, PatternId.Twin },    // Bard
        };

        /// <summary>The shade's whole move set for the class it had in life, signature first.</summary>
        public static IReadOnlyList<PatternId> MovesFor(HeroClassId heroClass)
        {
            int index = (int)heroClass;
            if (index < 0 || index >= ClassMoves.Length) throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, null);
            return ClassMoves[index];
        }

        /// <summary>The moves the shade uses on <paramref name="floor"/>, cut to the floor's tier like every common.</summary>
        public static IReadOnlyList<PatternId> MovesFor(HeroClassId heroClass, int floor)
        {
            var moves = MovesFor(heroClass);
            int tier = BiomeCatalog.TierFor(floor);
            if (tier >= moves.Count) return moves;
            var cut = new PatternId[tier];
            for (int i = 0; i < tier; i++) cut[i] = moves[i];
            return cut;
        }

        /// <summary>True when a shade may take this slot of this floor at all.</summary>
        public static bool CanAppear(int floor, int slot) => floor >= FirstFloor && slot == Slot;

        /// <summary>Shades that may appear on <paramref name="floor"/>: none before floor 2.</summary>
        public static IReadOnlyList<Heir> Candidates(Bloodline bloodline, int floor)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            return floor >= FirstFloor ? bloodline.ShadesOn(floor) : (IReadOnlyList<Heir>)Array.Empty<Heir>();
        }

        /// <summary>
        /// Rolls the fourth slot's shade: null when no ancestor fell here (no
        /// draw), when the 50% roll fails, or for any other slot. With several
        /// shades on one floor, one is picked uniformly.
        /// </summary>
        public static Heir Pick(IReadOnlyList<Heir> candidates, int floor, int slot, IRandom random)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (!CanAppear(floor, slot) || candidates.Count == 0) return null;
            if (!random.Percent(Percent)) return null;
            return candidates[random.Range(0, candidates.Count - 1)];
        }

        /// <summary>Gold the family gets back for laying <paramref name="fallen"/> to rest: 25% of what that heir lost, rounded down.</summary>
        public static int GoldReturned(Heir fallen)
        {
            if (fallen == null) throw new ArgumentNullException(nameof(fallen));
            return fallen.GoldLost * GoldReturnPercent / 100;
        }

        /// <summary>The name over the shade's HP bar: "Shade of Kaan the Giant".</summary>
        public static string NameFor(Heir fallen)
        {
            if (fallen == null) throw new ArgumentNullException(nameof(fallen));
            return "Shade of " + fallen.Title;
        }

        /// <summary>The shade's fighting traits: HP x1.3 and nothing else; its class decides the moves.</summary>
        public static EnemyTraits TraitsFor(Heir fallen)
        {
            if (fallen == null) throw new ArgumentNullException(nameof(fallen));
            return new EnemyTraits("FALLEN KIN", ("AEIOU".IndexOf(fallen.ClassInfo.Name[0]) >= 0 ? "Fights like an " : "Fights like a ") + fallen.ClassInfo.Name, "You came back for me.")
                .WithStats(HpScale);
        }
    }

    /// <summary>What fills a floor's fourth slot.</summary>
    public enum FourthSlotKind
    {
        /// <summary>A common of the biome, as any other slot.</summary>
        Common,

        FallenKin,

        Elite,
    }

    /// <summary>The fourth slot's roll: its kind and, for a shade, whose.</summary>
    public readonly struct FourthSlotPlan
    {
        public FourthSlotPlan(FourthSlotKind kind, Heir shade)
        {
            if ((kind == FourthSlotKind.FallenKin) != (shade != null))
            {
                throw new ArgumentException("A shade plan names its heir; no other plan does.", nameof(shade));
            }

            Kind = kind;
            Shade = shade;
        }

        public FourthSlotKind Kind { get; }

        /// <summary>The fallen heir whose shade fights here; null unless <see cref="Kind"/> is FallenKin.</summary>
        public Heir Shade { get; }
    }

    /// <summary>
    /// Slot 4 is shared by the Fallen Kin and the elites. The shade is rolled
    /// first, because it can only appear where an ancestor fell; when it does
    /// not appear, the elite roll follows.
    /// </summary>
    public static class FourthSlot
    {
        public const int Slot = 4;

        public static FourthSlotPlan Roll(int floor, IReadOnlyList<Heir> shades, IRandom random, double eliteChanceScale = 1)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var shade = FallenKinRules.Pick(shades ?? Array.Empty<Heir>(), floor, Slot, random);
            if (shade != null) return new FourthSlotPlan(FourthSlotKind.FallenKin, shade);
            return EliteRules.Rolls(floor, Slot, random, eliteChanceScale)
                ? new FourthSlotPlan(FourthSlotKind.Elite, null)
                : new FourthSlotPlan(FourthSlotKind.Common, null);
        }
    }
}
