using System;
using System.Collections.Generic;
using System.Globalization;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Runs
{
    /// <summary>
    /// Saving a descent and continuing it (unity/DESIGN.md, "Continuing a
    /// descent"). A run is saved only between rooms: before the first room,
    /// after a fight's loot, after a room or a den event, and at the gate
    /// (with the stairs already chosen, when they were). Continuing deals the
    /// next room from the same dice, so a closed game rerolls nothing, and a
    /// fight that was cut off starts again from its beginning with the heir as
    /// they were.
    /// </summary>
    public sealed partial class Run
    {
        /// <summary>The Hiccup gene's count of slashes, kept across fights (the duel reads and raises it).</summary>
        internal int Slashes { get; set; }

        /// <summary>
        /// True where the run can be saved: before it starts, between rooms, at
        /// the gate, and once it is over. Never inside a fight, a room or on a
        /// den event's card (those are dealt again from the safe point before).
        /// </summary>
        public bool AtSafePoint =>
            !_legacy && (Phase == RunPhase.NotStarted || Phase == RunPhase.EnemyDefeated || Phase == RunPhase.RoomCleared
                || Phase == RunPhase.FloorCleared || IsOver);

        /// <summary>Times this descent has been continued after the game was closed (also on the report).</summary>
        public int Resumes => _report.Resumes;

        /// <summary>True when this run can be written down: a Bloodline-era run set up from a family.</summary>
        public bool CanSnapshot => !_legacy && Setup?.Source != null;

        /// <summary>
        /// The run as it stands, at a safe point (<see cref="AtSafePoint"/>).
        /// <paramref name="pending"/> says what it does first when continued:
        /// start, take the stairs, or nothing.
        /// </summary>
        public RunSnapshot Snapshot(RunPending pending = RunPending.None)
        {
            if (!CanSnapshot) throw new InvalidOperationException("Only a run set up from a family can be saved.");
            if (!AtSafePoint) throw new InvalidOperationException($"A run is not saved in phase {Phase}.");
            if (pending == RunPending.Start && Phase != RunPhase.NotStarted) throw new ArgumentException("Only a run that has not started waits to start.");
            if (pending == RunPending.Descend && Phase != RunPhase.FloorCleared) throw new ArgumentException("Only a run at the gate takes the stairs.");

            var s = new RunSnapshot
            {
                familyRuns = Setup.FamilyRuns,
                familyYear = Setup.FamilyYear,
                resumes = _report.Resumes,
                pending = pending.ToString(),
                mode = Mode.ToString(),
                seed = RunSetup.Hex(Setup.Seed),
                startFloor = Setup.StartFloor,
                dailyDate = Setup.DailyDate,
                profile = Setup.Source,
                phase = Phase.ToString(),
                floor = Floor,
                slot = Slot,
                depth = Depth,
                gold = Gold,
                kills = Kills,
                bossesDefeated = BossesDefeated,
                servantsMet = ServantsMet,
                rushIndex = _rushIndex,
                gatekeyUsed = _gatekeyUsed,
                perfectStreak = _perfectStreak,
                floorStartSeconds = Bits(_floorStartSeconds),
                slashes = Slashes,
                random = Dice(_random),
                gearRandom = Dice(_gearRandom),
                pactRandom = Dice(_pactRandom),
                hasPlan = _plan != null,
                planFloor = _plan?.Floor ?? 0,
                planRoom = _plan?.EventRoom?.ToString() ?? string.Empty,
                roomsChain = _schedule.PreviousHadEvent,
                shadesBeaten = new List<int>(_shadesBeaten),
                gateToll = _report.GateToll,
            };
            s.shadesBeaten.Sort();

            // Den events.
            s.hasDenSchedule = _denSchedule != null;
            if (_denSchedule != null)
            {
                s.denScheduleDice = RunSetup.Hex(_denSchedule.DiceState);
                s.denSeen = Names(_denSchedule.Seen);
                s.denSpent = Names(_denSchedule.Spent);
                s.denChain = _denSchedule.PreviousHadEvent;
            }

            s.denDice = Dice(_denDice);
            s.floorEvent = _floorEvent?.ToString() ?? string.Empty;
            s.forcedEvent = _forcedEvent?.ToString() ?? string.Empty;
            s.floorEventDone = _floorEventDone;
            s.floorGoldScale = Bits(_floorGoldScale);
            s.floorHpScale = Bits(_floorHpScale);
            s.floorDamageScale = Bits(_floorDamageScale);
            s.runDamageScale = Bits(_runDamageScale);
            s.runKillGoldScale = Bits(_runKillGoldScale);
            s.sealedFloor = _sealedFloor;
            s.shadeStrikes = _shadeStrikes;
            s.shadePercent = _shadePercent;
            s.hasTrophy = _trophyName != null;
            s.trophyName = _trophyName ?? string.Empty;
            s.trophyStrong = _trophyStrong;
            s.eventFocus = _eventFocus;
            s.trial = _trial?.ToString() ?? string.Empty;
            s.trialPerfectsBefore = _trialPerfectsBefore;
            s.stolen = _stolen;
            s.eventsMet = EventsMet;
            s.eventGold = EventGold;
            s.hasVow = Vow != null;
            if (Vow != null)
            {
                s.vowDeeds = Names(Vow.Deeds);
                s.vowFloor = Vow.Floor;
                s.vowDone = Vow.Done;
            }

            // The heir.
            s.hp = Hero.Hp;
            s.healthPotions = Hero.HealthPotions;
            s.ragePotions = Hero.RagePotions;
            s.rageCharges = Hero.RageCharges;
            s.attackBonus = Hero.AttackBonus;
            s.focus = Hero.Focus;
            s.bulwarkRaised = Hero.BulwarkRaised;
            s.bulwarkBlocks = Hero.BulwarkBlocks;
            s.riposteReady = Hero.RiposteReady;
            s.lullabyAttacks = Hero.LullabyAttacks;
            s.shadeCloakUsed = Hero.ShadeCloakUsed;
            s.secondWindUsed = Hero.SecondWindUsed;

            s.stats = Save(Stats);
            return s;
        }

        /// <summary>
        /// A run continued from <paramref name="snapshot"/> in a new object
        /// graph: <paramref name="setup"/> from <see cref="RunSetup.Resume"/>.
        /// It stands where the snapshot stood; the caller then does what
        /// <see cref="RunSnapshot.PendingAction"/> says (start, take the stairs) and
        /// plays on. The report counts one more resume. Throws
        /// <see cref="ArgumentException"/> on anything it cannot read.
        /// </summary>
        public static Run Resume(RunSetup setup, RunSnapshot snapshot)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (snapshot == null) throw new ArgumentException("No snapshot.");
            var run = new Run(setup);
            try
            {
                run.Apply(snapshot);
            }
            catch (Exception exception) when (!(exception is ArgumentException))
            {
                throw new ArgumentException("The snapshot could not be read: " + exception.Message, exception);
            }

            run._report.Resumes = Math.Max(0, snapshot.resumes) + 1;
            return run;
        }

        private void Apply(RunSnapshot s)
        {
            var phase = Parse<RunPhase>(s.phase);
            if (phase != RunPhase.NotStarted && phase != RunPhase.EnemyDefeated && phase != RunPhase.RoomCleared && phase != RunPhase.FloorCleared)
            {
                throw new ArgumentException($"A snapshot in phase {phase} cannot be continued.");
            }

            if (s.PendingAction() == RunPending.Start && phase != RunPhase.NotStarted) throw new ArgumentException("Only a run that has not started waits to start.");
            if (s.PendingAction() == RunPending.Descend && phase != RunPhase.FloorCleared) throw new ArgumentException("Only a run at the gate takes the stairs.");
            if (phase != RunPhase.NotStarted && (s.floor < 1 || s.slot < 1 || s.hp < 1)) throw new ArgumentException("The snapshot's run is not where a run can stand.");

            Phase = phase;
            Floor = s.floor;
            Slot = s.slot;
            Depth = s.depth;
            Gold = Math.Max(0, s.gold);
            Kills = s.kills;
            BossesDefeated = s.bossesDefeated;
            ServantsMet = s.servantsMet;
            _rushIndex = s.rushIndex;
            if (IsBossRush && (_rushIndex < 0 || _rushIndex >= Rules.BossRushSequence.Count)) throw new ArgumentException("The Boss Rush stands past its last boss.");
            _gatekeyUsed = s.gatekeyUsed;
            _perfectStreak = s.perfectStreak;
            _floorStartSeconds = FromBits(s.floorStartSeconds);
            Slashes = s.slashes;
            _random = new SeededRandom(RunSetup.Hex(s.random));
            _gearRandom = Restore(s.gearRandom, _gearRandom != null);
            _pactRandom = Restore(s.pactRandom, _pactRandom != null);
            _plan = s.hasPlan ? new FloorPlan(s.planFloor, Optional<MinigameId>(s.planRoom)) : null;
            _schedule.PreviousHadEvent = s.roomsChain;
            _shadesBeaten.Clear();
            _shadesBeaten.UnionWith(s.shadesBeaten ?? new List<int>());
            _report.GateToll = s.gateToll;

            // Den events.
            _denSchedule = null;
            if (s.hasDenSchedule)
            {
                _denSchedule = new DenEventSchedule(true, Profile.EventRoomScale, Setup.Seed);
                _denSchedule.Restore(RunSetup.Hex(s.denScheduleDice), ParseAll<DenEventId>(s.denSeen), ParseAll<DenEventId>(s.denSpent), s.denChain);
            }

            _denDice = string.IsNullOrEmpty(s.denDice) ? null : new SeededRandom(RunSetup.Hex(s.denDice));
            _floorEvent = Optional<DenEventId>(s.floorEvent);
            _forcedEvent = Optional<DenEventId>(s.forcedEvent);
            _floorEventDone = s.floorEventDone;
            _floorGoldScale = FromBits(s.floorGoldScale);
            _floorHpScale = FromBits(s.floorHpScale);
            _floorDamageScale = FromBits(s.floorDamageScale);
            _runDamageScale = FromBits(s.runDamageScale);
            _runKillGoldScale = FromBits(s.runKillGoldScale);
            _sealedFloor = s.sealedFloor;
            _shadeStrikes = s.shadeStrikes;
            _shadePercent = s.shadePercent;
            _trophyName = s.hasTrophy ? s.trophyName ?? string.Empty : null;
            _trophyStrong = s.trophyStrong;
            _eventFocus = s.eventFocus;
            _trial = Optional<DenTrialKind>(s.trial);
            _trialPerfectsBefore = s.trialPerfectsBefore;
            _stolenFrom = null;
            _stolen = s.stolen;
            EventsMet = s.eventsMet;
            EventGold = s.eventGold;
            Vow = s.hasVow ? new DenVow(ParseAll<DenDeed>(s.vowDeeds), s.vowFloor) { Done = s.vowDone } : null;

            Hero.Restore(s.hp, s.healthPotions, s.ragePotions, s.rageCharges, s.attackBonus, s.focus,
                s.bulwarkRaised, s.bulwarkBlocks, s.riposteReady, s.lullabyAttacks, s.shadeCloakUsed);
            Hero.SecondWindUsed = s.secondWindUsed;
            Load(s.stats ?? throw new ArgumentException("The snapshot has no counts."), Stats);
        }

        // ---------- The counts ----------

        private static RunStatsRecord Save(RunStats stats)
        {
            var r = new RunStatsRecord
            {
                kills = stats.Kills,
                bossesDefeated = Names(stats.BossesDefeated),
                enemiesMet = new List<string>(stats.EnemiesMet),
                enemiesDefeated = new List<string>(stats.EnemiesDefeated),
                elitesMet = new List<string>(stats.ElitesMet),
                shadesLaidToRest = new List<int>(stats.ShadesLaidToRest),
                perfects = stats.Perfects,
                longestPerfectStreak = stats.LongestPerfectStreak,
                parries = stats.Parries,
                perfectParries = stats.PerfectParries,
                dodges = stats.Dodges,
                counters = stats.Counters,
                perfectChainBeats = stats.PerfectChainBeats,
                floorsCleared = stats.FloorsCleared,
                hitsTaken = stats.HitsTaken,
                patternsMet = Names(stats.PatternsMet),
                patternsPerfected = Names(stats.PatternsPerfected),
                minigamesPlayed = Names(stats.MinigamesPlayed),
                minigamesPerfected = Names(stats.MinigamesPerfected),
                elitesDefeated = stats.ElitesDefeated,
                roomsWon = stats.RoomsWon,
                bargains = stats.Bargains,
                killGold = stats.KillGold,
                roomGold = stats.RoomGold,
                potionsFound = stats.PotionsFound,
                potionsDrunk = stats.PotionsDrunk,
                seconds = Bits(stats.Seconds),
            };

            // In the order the dictionary gives them, so a continued run lists them as the first one did.
            foreach (var pair in stats.Meetings) r.meetings.Add(new CountRecord { id = pair.Key, count = pair.Value });
            foreach (var item in stats.GearFound) r.gearFound.Add(SaveMapper.SaveItem(item));
            r.firstFind = stats.FirstFind == null ? 0 : IndexOf(stats.GearFound, stats.FirstFind) + 1;
            foreach (var recovery in stats.GearRecoveries)
            {
                var record = new GearRecoveryRecord { fallen = SaveMapper.SaveHeir(recovery.Fallen), held = recovery.Held };
                foreach (var item in recovery.Items) record.items.Add(IndexOf(stats.GearFound, item));
                r.recoveries.Add(record);
            }

            return r;
        }

        private static void Load(RunStatsRecord r, RunStats stats)
        {
            stats.Kills = r.kills;
            Refill(stats.BossesDefeated, ParseAll<BossId>(r.bossesDefeated));
            Refill(stats.EnemiesMet, r.enemiesMet);
            stats.Meetings.Clear();
            foreach (var meeting in r.meetings ?? new List<CountRecord>())
            {
                if (meeting == null || string.IsNullOrEmpty(meeting.id)) throw new ArgumentException("A meeting has no name.");
                stats.Meetings[meeting.id] = meeting.count;
            }

            Refill(stats.EnemiesDefeated, r.enemiesDefeated);
            Refill(stats.ElitesMet, r.elitesMet);
            Refill(stats.ShadesLaidToRest, r.shadesLaidToRest);
            stats.Perfects = r.perfects;
            stats.LongestPerfectStreak = r.longestPerfectStreak;
            stats.Parries = r.parries;
            stats.PerfectParries = r.perfectParries;
            stats.Dodges = r.dodges;
            stats.Counters = r.counters;
            stats.PerfectChainBeats = r.perfectChainBeats;
            stats.FloorsCleared = r.floorsCleared;
            stats.HitsTaken = r.hitsTaken;
            Refill(stats.PatternsMet, ParseAll<PatternId>(r.patternsMet));
            Refill(stats.PatternsPerfected, ParseAll<PatternId>(r.patternsPerfected));
            Refill(stats.MinigamesPlayed, ParseAll<MinigameId>(r.minigamesPlayed));
            Refill(stats.MinigamesPerfected, ParseAll<MinigameId>(r.minigamesPerfected));
            stats.ElitesDefeated = r.elitesDefeated;
            stats.RoomsWon = r.roomsWon;
            stats.Bargains = r.bargains;
            stats.KillGold = r.killGold;
            stats.RoomGold = r.roomGold;
            stats.PotionsFound = r.potionsFound;
            stats.PotionsDrunk = r.potionsDrunk;
            stats.Seconds = FromBits(r.seconds);

            stats.GearFound.Clear();
            foreach (var record in r.gearFound ?? new List<GearItemRecord>())
            {
                stats.GearFound.Add(SaveMapper.LoadItem(record) ?? throw new ArgumentException($"Unknown gear '{record?.baseId}'."));
            }

            // The first find is one of the found items, by place: a continued descent neither rolls a second sure drop nor loses the one it has.
            if (r.firstFind < 0 || r.firstFind > stats.GearFound.Count) throw new ArgumentException("The first find is not among the gear found.");
            stats.FirstFind = r.firstFind == 0 ? null : stats.GearFound[r.firstFind - 1];

            stats.GearRecoveries.Clear();
            foreach (var record in r.recoveries ?? new List<GearRecoveryRecord>())
            {
                if (record?.fallen == null) throw new ArgumentException("A body has no owner.");
                var items = new List<GearItem>();
                foreach (int index in record.items ?? new List<int>())
                {
                    if (index < 0 || index >= stats.GearFound.Count) throw new ArgumentException("A body's item is not among the gear found.");
                    items.Add(stats.GearFound[index]);
                }

                stats.GearRecoveries.Add(new GearRecovery(SaveMapper.LoadHeir(record.fallen), items, record.held));
            }
        }

        // ---------- Text ----------

        private static string Dice(IRandom random) => random is SeededRandom seeded ? RunSetup.Hex(seeded.State) : string.Empty;

        private static IRandom Restore(string text, bool expected)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (expected) throw new ArgumentException("The snapshot is missing a die.");
                return null;
            }

            return new SeededRandom(RunSetup.Hex(text));
        }

        /// <summary>A double as the hex of its bits: exact on every runtime and through any JSON writer.</summary>
        internal static string Bits(double value) => BitConverter.DoubleToInt64Bits(value).ToString("X16", CultureInfo.InvariantCulture);

        internal static double FromBits(string text)
        {
            if (string.IsNullOrEmpty(text) || !long.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long bits))
            {
                throw new ArgumentException($"'{text}' is not a saved number.");
            }

            double value = BitConverter.Int64BitsToDouble(bits);
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentException("A saved number is not finite.");
            return value;
        }

        private static List<string> Names<T>(IEnumerable<T> values)
        {
            var names = new List<string>();
            foreach (var value in values) names.Add(value.ToString());
            return names;
        }

        private static T Parse<T>(string text) where T : struct
        {
            if (string.IsNullOrEmpty(text) || !Enum.TryParse(text, false, out T value) || !Enum.IsDefined(typeof(T), value))
            {
                throw new ArgumentException($"'{text}' is not a {typeof(T).Name}.");
            }

            return value;
        }

        private static T? Optional<T>(string text) where T : struct => string.IsNullOrEmpty(text) ? (T?)null : Parse<T>(text);

        private static List<T> ParseAll<T>(IEnumerable<string> names) where T : struct
        {
            var values = new List<T>();
            foreach (var name in names ?? Array.Empty<string>()) values.Add(Parse<T>(name));
            return values;
        }

        private static void Refill<T>(List<T> list, IEnumerable<T> values)
        {
            list.Clear();
            if (values != null) list.AddRange(values);
        }

        private static int IndexOf(List<GearItem> items, GearItem item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (ReferenceEquals(items[i], item)) return i;
            }

            return -1;
        }
    }
}
