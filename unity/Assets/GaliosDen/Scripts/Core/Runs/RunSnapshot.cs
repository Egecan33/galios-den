using System;
using System.Collections.Generic;
using GaliosDen.Core.Meta;

namespace GaliosDen.Core.Runs
{
    // A descent in progress, saved beside the family so a phone that kills the
    // game mid-run does not cost the run (unity/DESIGN.md, "Continuing a
    // descent"). Plain records for UnityEngine.JsonUtility, like SaveData:
    // [Serializable] classes, public fields, List<T> only. Enums are stored by
    // name; the dice (ulong) and the few doubles are stored as hex text, so no
    // JSON number can round them.

    /// <summary>What the run does first when it is continued from a snapshot.</summary>
    public enum RunPending
    {
        /// <summary>Nothing: the run waits in its phase (between rooms, or at the gate).</summary>
        None,

        /// <summary>The run was set up and not started: <see cref="Run.Start"/>.</summary>
        Start,

        /// <summary>The player chose the stairs at the gate: <see cref="Run.Descend"/>.</summary>
        Descend,
    }

    /// <summary>
    /// A descent saved at a safe point: who went down and with what (the
    /// <see cref="ProfileSourceRecord"/>), where the run stands, its dice, the
    /// heir in the den, the pact and the den events, and every count the
    /// summary, the feats, the deeds and the boards read at the end.
    /// <see cref="Run.Snapshot"/> writes one and <see cref="Run.Resume"/> plays on from it.
    /// </summary>
    [Serializable]
    public sealed class RunSnapshot
    {
        /// <summary>Raised whenever the layout changes: an older snapshot is dropped, never half-read.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        // ---------- Whose run ----------

        /// <summary>The family's run count when the descent began: a family that has recorded a run since does not take this one back.</summary>
        public int familyRuns;

        /// <summary>The family's calendar year when the descent began.</summary>
        public int familyYear;

        /// <summary>Times this descent has been continued before this snapshot.</summary>
        public int resumes;

        /// <summary>What the run does first when it is continued (a <see cref="RunPending"/> name).</summary>
        public string pending = string.Empty;

        public string mode = string.Empty;
        public string seed = string.Empty;
        public int startFloor = 1;
        public int dailyDate;

        /// <summary>The hero, as the Hall built it when the descent began.</summary>
        public ProfileSourceRecord profile = new ProfileSourceRecord();

        // ---------- Where the run stands ----------

        public string phase = string.Empty;
        public int floor;
        public int slot;
        public int depth;
        public int gold;
        public int kills;
        public int bossesDefeated;
        public int servantsMet;
        public int rushIndex;
        public bool gatekeyUsed;
        public int perfectStreak;
        public string floorStartSeconds = string.Empty;
        public int slashes;

        /// <summary>The run's dice, the gear's and the pact's (empty where the run has none).</summary>
        public string random = string.Empty;
        public string gearRandom = string.Empty;
        public string pactRandom = string.Empty;

        /// <summary>The floor being played and its event room (empty for a fight).</summary>
        public bool hasPlan;
        public int planFloor;
        public string planRoom = string.Empty;
        public bool roomsChain;

        public List<int> shadesBeaten = new List<int>();

        // ---------- Den events ----------

        public bool hasDenSchedule;
        public string denScheduleDice = string.Empty;
        public List<string> denSeen = new List<string>();
        public List<string> denSpent = new List<string>();
        public bool denChain;
        public string denDice = string.Empty;
        public string floorEvent = string.Empty;
        public string forcedEvent = string.Empty;
        public bool floorEventDone;
        public string floorGoldScale = string.Empty;
        public string floorHpScale = string.Empty;
        public string floorDamageScale = string.Empty;
        public string runDamageScale = string.Empty;
        public string runKillGoldScale = string.Empty;
        public int sealedFloor;
        public int shadeStrikes;
        public int shadePercent;
        public string trophyName = string.Empty;
        public bool hasTrophy;
        public bool trophyStrong;
        public int eventFocus;
        public string trial = string.Empty;
        public int trialPerfectsBefore;
        public int stolen;
        public int eventsMet;
        public int eventGold;
        public bool hasVow;
        public List<string> vowDeeds = new List<string>();
        public int vowFloor;
        public int vowDone;

        // ---------- The heir in the den ----------

        public int hp;
        public int healthPotions;
        public int ragePotions;
        public int rageCharges;
        public int attackBonus;
        public int focus;
        public bool bulwarkRaised;
        public int bulwarkBlocks;
        public bool riposteReady;
        public int lullabyAttacks;
        public bool shadeCloakUsed;

        /// <summary>Second Wind spent. Added with the family's legacy: older snapshots read false.</summary>
        public bool secondWindUsed;

        // ---------- The report and its counts ----------

        public int gateToll;
        public RunStatsRecord stats = new RunStatsRecord();

        // ---------- The hand that plays (playtests and tests only) ----------

        /// <summary>The autopilot's dice, so a seeded playtest continues with the same hand; empty for a player.</summary>
        public string pilot = string.Empty;
        public bool pilotGatekeyUsed;

        /// <summary>The <see cref="pending"/> action; <see cref="RunPending.None"/> for anything unreadable.</summary>
        public RunPending PendingAction() => Enum.TryParse(pending, out RunPending p) && Enum.IsDefined(typeof(RunPending), p) ? p : RunPending.None;
    }

    /// <summary>Everything <see cref="Progression.BuildProfile(Heir, Modes.GameModeId)"/> reads (see <see cref="Progression.ProfileSource"/>).</summary>
    [Serializable]
    public sealed class ProfileSourceRecord
    {
        public string mode = string.Empty;
        public HeirRecord heir;

        /// <summary>The Haunted ghost's name; empty for none.</summary>
        public string parentName = string.Empty;
        public int might;

        /// <summary>The foe of a score to settle; empty for none (and in older saves).</summary>
        public string score = string.Empty;
        public ManorRecord manor = new ManorRecord();
        public List<string> heirlooms = new List<string>();
        public List<GearItemRecord> gear = new List<GearItemRecord>();
        public List<string> curses = new List<string>();
        public int rank;
        public List<string> pact = new List<string>();

        /// <summary>The Daily Den's date (yyyymmdd), whose mutators apply; 0 elsewhere.</summary>
        public int dailyDate;

        /// <summary>
        /// True when <see cref="legacy"/> was written with the hero. JsonUtility gives an
        /// older snapshot an empty record, which reads like a family with no boons, so the
        /// record alone cannot tell; without the flag the family's book as it stands counts.
        /// </summary>
        public bool hasLegacy;

        /// <summary>The boons the family had bought when the descent began.</summary>
        public LegacyRecord legacy = new LegacyRecord();
    }

    /// <summary>A run's <see cref="RunStats"/>, as plain lists.</summary>
    [Serializable]
    public sealed class RunStatsRecord
    {
        public int kills;
        public List<string> bossesDefeated = new List<string>();
        public List<string> enemiesMet = new List<string>();
        public List<CountRecord> meetings = new List<CountRecord>();
        public List<string> enemiesDefeated = new List<string>();
        public List<string> elitesMet = new List<string>();
        public List<int> shadesLaidToRest = new List<int>();
        public List<GearRecoveryRecord> recoveries = new List<GearRecoveryRecord>();
        public int perfects;
        public int longestPerfectStreak;
        public int parries;
        public int perfectParries;
        public int dodges;
        public int counters;
        public int perfectChainBeats;
        public int floorsCleared;
        public int hitsTaken;
        public List<string> patternsMet = new List<string>();
        public List<string> patternsPerfected = new List<string>();
        public List<string> minigamesPlayed = new List<string>();
        public List<string> minigamesPerfected = new List<string>();
        public List<GearItemRecord> gearFound = new List<GearItemRecord>();

        /// <summary>One more than the index of the descent's first find in <see cref="gearFound"/> (it goes home on a fall); 0 while there is none.</summary>
        public int firstFind;
        public int elitesDefeated;
        public int roomsWon;
        public int bargains;

        // The economy ledger's counts; older snapshots read 0.
        public int killGold;
        public int roomGold;
        public int potionsFound;
        public int potionsDrunk;
        public string seconds = string.Empty;
    }

    /// <summary>A body found when a shade was laid to rest: whose, which of the found items came from it, and how many it held.</summary>
    [Serializable]
    public sealed class GearRecoveryRecord
    {
        public HeirRecord fallen;

        /// <summary>Indexes into <see cref="RunStatsRecord.gearFound"/>.</summary>
        public List<int> items = new List<int>();
        public int held;
    }
}
