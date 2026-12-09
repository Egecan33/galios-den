using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;

namespace GaliosDen.Core.Runs
{
    /// <summary>
    /// Everything a Bloodline-era <see cref="Run"/> starts from: the hero's
    /// profile, the mode, the seed, where on the map it starts and which
    /// ancestors haunt which floor. Build one from the family with
    /// <see cref="ForFamily"/> or <see cref="ForDaily"/>.
    /// </summary>
    public sealed class RunSetup
    {
        public RunSetup(HeroProfile profile, ulong seed, GameModeId mode = GameModeId.Bloodline)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Seed = seed;
            Mode = mode;
        }

        public HeroProfile Profile { get; }

        public ulong Seed { get; }

        public GameModeId Mode { get; }

        /// <summary>The Map Room's start floor (1, 4, 7 or 10); ignored by modes without the map.</summary>
        public int StartFloor { get; set; } = 1;

        /// <summary>The fallen ancestors whose shades may walk <c>floor</c>; null for none (strangers, tests).</summary>
        public Func<int, IReadOnlyList<Heir>> ShadesOn { get; set; }

        /// <summary>The gear on a fallen heir's body by heir id; null for none. Laying that heir's shade to rest recovers part of it.</summary>
        public Func<int, IReadOnlyList<GearItem>> BodyOf { get; set; }

        /// <summary>The Daily Den's date key (yyyymmdd); 0 in other modes.</summary>
        public int DailyDate { get; set; }

        /// <summary>
        /// A run for the family's current heir: the profile for the mode, the
        /// family's shades, and a Map Room start floor the manor has opened.
        /// </summary>
        public static RunSetup ForFamily(Progression progression, GameModeId mode, ulong seed, int startFloor = 1)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            var rules = ModeCatalog.RulesFor(mode);
            if (rules.HeirSource == HeirSource.DailyHeir) throw new ArgumentException("The Daily Den has its own heir; use ForDaily.", nameof(mode));
            if (rules.UsesMapRoom && !Contains(progression.StartFloors, startFloor))
            {
                throw new ArgumentOutOfRangeException(nameof(startFloor), startFloor, "The Map Room has not opened that floor.");
            }

            return new RunSetup(progression.BuildProfile(mode), seed, mode)
            {
                StartFloor = rules.UsesMapRoom ? startFloor : 1,
                ShadesOn = progression.ShadesOn,
                BodyOf = progression.BodyItems,
            };
        }

        /// <summary>The day's den: the seed and the heir come from the date alone, the manor stays home.</summary>
        public static RunSetup ForDaily(Progression progression, int year, int month, int day)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            ulong seed = DailyDen.SeedFor(year, month, day);
            var heir = DailyDen.HeirFor(seed, progression.Names);
            var profile = progression.BuildProfile(heir, GameModeId.DailyDen);
            Live.Mutators.Apply(Live.Mutators.ForDate(year, month, day), profile);
            return new RunSetup(profile, seed, GameModeId.DailyDen)
            {
                DailyDate = DailyDen.DateKey(year, month, day),
            };
        }

        private static bool Contains(IReadOnlyList<int> floors, int floor)
        {
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i] == floor) return true;
            }

            return false;
        }
    }
}
