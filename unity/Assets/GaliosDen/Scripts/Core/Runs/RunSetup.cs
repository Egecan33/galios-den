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
        /// What the profile was built from, for a run that can be saved and
        /// continued (<see cref="Run.Snapshot"/>); null for runs built by hand
        /// (tests, the simulator), which cannot be.
        /// </summary>
        public ProfileSourceRecord Source { get; set; }

        /// <summary>The family's run count and year when the run was set up (a snapshot's stamp).</summary>
        public int FamilyRuns { get; set; }

        public int FamilyYear { get; set; }

        /// <summary>
        /// A run for the family's current heir: the profile for the mode, the
        /// family's shades, and a Map Room start floor the manor has opened.
        /// </summary>
        public static RunSetup ForFamily(Progression progression, GameModeId mode, ulong seed, int startFloor = 1) =>
            ForFamily(progression, mode, seed, startFloor, null);

        /// <summary>
        /// As <see cref="ForFamily(Progression, GameModeId, ulong, int)"/>, for
        /// <paramref name="heir"/> when given (a playtest's heir with forced
        /// genes) instead of the family's current heir.
        /// </summary>
        public static RunSetup ForFamily(Progression progression, GameModeId mode, ulong seed, int startFloor, Heir heir)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            var rules = ModeCatalog.RulesFor(mode);
            if (rules.HeirSource == HeirSource.DailyHeir) throw new ArgumentException("The Daily Den has its own heir; use ForDaily.", nameof(mode));
            if (rules.UsesMapRoom && !Contains(progression.StartFloors, startFloor))
            {
                throw new ArgumentOutOfRangeException(nameof(startFloor), startFloor, "The Map Room has not opened that floor.");
            }

            heir = heir ?? progression.Bloodline.Current;
            return new RunSetup(progression.BuildProfile(heir, mode), seed, mode)
            {
                StartFloor = rules.UsesMapRoom ? startFloor : 1,
                ShadesOn = progression.ShadesOn,
                BodyOf = progression.BodyItems,
                Source = progression.ProfileSource(heir, mode),
                FamilyRuns = progression.Runs,
                FamilyYear = progression.Bloodline.Year,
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
            var source = progression.ProfileSource(heir, GameModeId.DailyDen);
            source.dailyDate = DailyDen.DateKey(year, month, day);
            return new RunSetup(profile, seed, GameModeId.DailyDen)
            {
                DailyDate = source.dailyDate,
                Source = source,
                FamilyRuns = progression.Runs,
                FamilyYear = progression.Bloodline.Year,
            };
        }

        /// <summary>
        /// The setup of a saved descent: its hero rebuilt from the snapshot's
        /// own record (never from the Hall as it stands now), its seed, mode
        /// and start floor, and the family's shades and bodies. Throws
        /// <see cref="ArgumentException"/> for a snapshot this family cannot
        /// take back: another version, another family state (a run recorded
        /// since, another year), an heir who is not the one below, or a record
        /// this build cannot read. <see cref="Run.Resume"/> plays on from it.
        /// </summary>
        public static RunSetup Resume(Progression progression, RunSnapshot snapshot)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (snapshot == null) throw new ArgumentException("No snapshot.");
            if (snapshot.version != RunSnapshot.CurrentVersion) throw new ArgumentException($"Snapshot version {snapshot.version} is not {RunSnapshot.CurrentVersion}.");
            if (!Enum.TryParse(snapshot.mode, out GameModeId mode) || !Enum.IsDefined(typeof(GameModeId), mode)) throw new ArgumentException($"Unknown mode '{snapshot.mode}'.");
            if (snapshot.familyRuns != progression.Runs || snapshot.familyYear != progression.Bloodline.Year)
            {
                throw new ArgumentException("The family has moved on since this descent was saved.");
            }

            var rules = ModeCatalog.RulesFor(mode);
            if (rules.IsPractice) throw new ArgumentException("The Training Yard is never saved.");
            var source = snapshot.profile;
            if (source == null || source.heir == null || source.mode != snapshot.mode) throw new ArgumentException("The snapshot has no hero.");
            if (rules.HeirSource != HeirSource.DailyHeir)
            {
                var current = progression.Bloodline.Current;
                if (progression.NeedsHeir || current == null || current.Id != source.heir.id || current.Fate != HeirFate.Alive)
                {
                    throw new ArgumentException("The heir of this descent is not the one the family has below.");
                }
            }

            ulong seed = Hex(snapshot.seed);

            // Snapshots written before the legacy was saved with the hero: the family's boons as they stand.
            if (!source.hasLegacy) source.KeepLegacy(progression.Legacy);
            var profile = Progression.BuildProfile(source);
            var setup = new RunSetup(profile, seed, mode)
            {
                StartFloor = Math.Max(1, snapshot.startFloor),
                DailyDate = snapshot.dailyDate,
                Source = source,
                FamilyRuns = snapshot.familyRuns,
                FamilyYear = snapshot.familyYear,
            };
            if (rules.HeirSource != HeirSource.DailyHeir)
            {
                setup.ShadesOn = progression.ShadesOn;
                setup.BodyOf = progression.BodyItems;
            }

            return setup;
        }

        /// <summary>
        /// The heir who went down in <paramref name="snapshot"/>, for the Hall's
        /// card and the run: the family's own heir when the record is theirs
        /// unchanged, otherwise the heir as recorded (the day's heir in the
        /// Daily Den, a playtest's heir with forced genes). Null when the
        /// snapshot has none.
        /// </summary>
        public static Heir HeirOf(Progression progression, RunSnapshot snapshot)
        {
            var record = snapshot?.profile?.heir;
            if (record == null) return null;
            Heir saved;
            try
            {
                saved = SaveMapper.LoadHeir(record);
            }
            catch (Exception)
            {
                return null;
            }

            var current = progression?.Bloodline.Current;
            if (current != null && saved != null && current.Id == saved.Id && SameGenes(current, saved)) return current;
            return saved;
        }

        private static bool SameGenes(Heir a, Heir b)
        {
            if (a.Genes.Count != b.Genes.Count) return false;
            for (int i = 0; i < a.Genes.Count; i++)
            {
                if (a.Genes[i] != b.Genes[i]) return false;
            }

            return true;
        }

        internal static string Hex(ulong value) => value.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);

        internal static ulong Hex(string text)
        {
            if (string.IsNullOrEmpty(text) || !ulong.TryParse(text, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out ulong value))
            {
                throw new ArgumentException($"'{text}' is not a saved number.");
            }

            return value;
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
