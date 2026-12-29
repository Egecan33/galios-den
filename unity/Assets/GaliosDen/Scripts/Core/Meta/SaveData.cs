using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Meta
{
    // Save v2. Plain records for UnityEngine.JsonUtility: [Serializable]
    // classes, public fields, List<T> only, no dictionaries, no properties.
    // Enums are stored by name so reordering an enum never corrupts a save.
    // The domain classes never see these; SaveMapper converts both ways.

    /// <summary>The whole save: the family, its manor, its records and the player's settings.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int wallet;
        public SettingsRecord settings = new SettingsRecord();
        public StatsRecord stats = new StatsRecord();
        public ManorRecord manor = new ManorRecord();
        public BloodlineRecord bloodline = new BloodlineRecord();
        public List<HeirloomRecord> heirlooms = new List<HeirloomRecord>();
        public CursesRecord curses = new CursesRecord();
        public List<string> feats = new List<string>();
        public CodexRecord codex = new CodexRecord();
        public List<string> unlockedModes = new List<string>();
        public List<DailyBestRecord> dailyBests = new List<DailyBestRecord>();

        /// <summary>The family's gear. Added after v2 shipped: a save without it loads with an empty locker.</summary>
        public GearRecord gear = new GearRecord();

        /// <summary>The live side (House Rank, Sigils, deeds, the Hearth, boards). Missing in older saves: they load with a fresh one.</summary>
        public Live.LiveRecord live = new Live.LiveRecord();

        /// <summary>The Pact of Damnation's book. Added after v2 shipped: a save without it loads with no pact sworn.</summary>
        public PactRecord pact = new PactRecord();

        /// <summary>The family's legacy boons. Added with the deep-floor pass: a save without it loads with none bought.</summary>
        public LegacyRecord legacy = new LegacyRecord();

        /// <summary>What the den has said and the ledger pages found. Added in 1.0: a save without it is handed the pages it has earned.</summary>
        public StoryRecord story = new StoryRecord();
    }

    /// <summary>The story so far (<see cref="Story.StoryBook"/>).</summary>
    [Serializable]
    public sealed class StoryRecord
    {
        /// <summary>False in a save from before the story: the pages already earned are found on load.</summary>
        public bool begun;

        /// <summary>Lines said, by id, with the count at which each was last said.</summary>
        public List<CountRecord> said = new List<CountRecord>();

        /// <summary>Numbers of the ledger pages found, in the order found.</summary>
        public List<int> pages = new List<int>();
    }

    /// <summary>The pact last sworn ("Id:rank"), bounties claimed ("Boss:threshold"), milestones ("blight-4") and records ("Class:Boss:Blight").</summary>
    [Serializable]
    public sealed class PactRecord
    {
        public List<string> sworn = new List<string>();
        public List<string> bounties = new List<string>();
        public List<string> milestones = new List<string>();
        public List<string> records = new List<string>();
        public int highestBlight;

        /// <summary>1 closed, 2 open. Added when the pact began to wait for the third boss: 0 is an older save, opened by <see cref="PactRules.OpenForOldSave"/>.</summary>
        public int opened;
    }

    [Serializable]
    public sealed class SettingsRecord
    {
        public bool tutorialDone;
        /// <summary>The ending credits have rolled once. Added after v2 shipped: an older save reads false.</summary>
        public bool creditsSeen;

        /// <summary>
        /// Scenes of the story that have played, by name, and whether this save was written by a game that has them.
        /// Added in 1.0: an older save reads as not kept, and what its family has already done counts as seen.
        /// </summary>
        public List<string> scenesSeen = new List<string>();
        public bool scenesKept;
        public bool reducedMotion;
        public bool muted;

        /// <summary>How far the Music and Effects sliders are turned down, in percent. Stored as what is taken away, so a save from before the sliders reads as full.</summary>
        public int musicCut;
        public int effectsCut;

        /// <summary>Stored as "off" so a save from before phones existed reads as haptics on.</summary>
        public bool hapticsOff;

        /// <summary>"Visual sound cues": games played by ear show their beats on screen too. Added in v8: an older save reads false.</summary>
        public bool visualCues;

        /// <summary>Graphics: 0 Auto, 1 High, 2 Light. A save from before the setting reads as Auto.</summary>
        public int graphics;

        /// <summary>The game language as a code ("tr"); empty until one is chosen or read from the device.</summary>
        public string language = string.Empty;

        /// <summary>The Tips switch turned off: no first-time card interrupts play. Stored as "off" so older saves read as on.</summary>
        public bool tipsOff;

        /// <summary>The Hall's music: empty for its own track, "shuffle", or a track key. A device preference.</summary>
        public string hallMusic = string.Empty;

        /// <summary>Lessons that would have been shown while the tips were off (still unread in the Codex).</summary>
        public List<string> skippedLessons = new List<string>();

        /// <summary>Stored as "off" so a save from before the online boards reads as on (the default). A device preference: the boards and the cloud save.</summary>
        public bool onlineOff;

        /// <summary>The board has said once that the house name and score are shared online.</summary>
        public bool onlineNoticeSeen;
    }

    [Serializable]
    public sealed class StatsRecord
    {
        public int runs;
        public int escapes;
        public int falls;
        public int kills;
        public int perfects;
        public int parries;
        public int dodges;
        public int counters;
        public int longestPerfectStreak;
        public int bestScore;
        public int deepestFloor;
        public int goldBanked;
        public int bossKills;
        public int gauntletBestKills;
        public int bossRushBestScore;
        public List<string> bossesBeaten = new List<string>();
        public List<string> classesRun = new List<string>();
    }

    [Serializable]
    public sealed class ManorRecord
    {
        public List<BuildingLevelRecord> buildings = new List<BuildingLevelRecord>();
        public List<string> unlockedClasses = new List<string>();
    }

    [Serializable]
    public sealed class BuildingLevelRecord
    {
        public string building;
        public int level;
    }

    [Serializable]
    public sealed class BloodlineRecord
    {
        public string familyName;

        /// <summary>True while the family name is still the one rolled at founding; the game asks the player for it.</summary>
        public bool namePending;
        public int currentId;
        public int rerollsUsed;
        public List<HeirRecord> heirs = new List<HeirRecord>();

        /// <summary>Children on offer and not yet chosen; empty most of the time.</summary>
        public List<HeirRecord> offer = new List<HeirRecord>();

        /// <summary>Heir who beat the First Keeper; -1 while the saga goes on.</summary>
        public int sagaEndedById = -1;

        /// <summary>Descents the family had made when the First Keeper fell. Added in 1.0: 0 in older saves and until he falls.</summary>
        public int sagaDescents;

        /// <summary>
        /// 1 once the tree is a living family (ages, spouses, the calendar).
        /// 0 in older saves: they are migrated on load (<see cref="Lineage.FamilyMigration"/>).
        /// </summary>
        public int livingVersion;

        /// <summary>The house's calendar: "Year 37 of the House".</summary>
        public int year;

        /// <summary>Times new suitors were called since the years last passed.</summary>
        public int suitorCalls;

        /// <summary>The house's name when the years last passed, if it was renamed since; empty otherwise and in older saves.</summary>
        public string suitorHouse;

        /// <summary>The latest lines of "Meanwhile at the manor", oldest first. Missing in older saves: they load with an empty chronicle.</summary>
        public List<ChronicleRecord> chronicle = new List<ChronicleRecord>();
    }

    [Serializable]
    public sealed class ChronicleRecord
    {
        public string kind;
        public int year;
        public int person = -1;
        public int other = -1;
        public string text;
    }

    [Serializable]
    public sealed class HeirRecord
    {
        public int id;
        public int parentId;
        public int generation;
        public string name;
        public string heroClass;
        public List<string> genes = new List<string>();
        public List<string> inheritedGenes = new List<string>();
        public Look look;
        public string fate;
        public int fateFloor;
        public string killer;
        public int goldCarried;
        public int goldBanked;
        public List<string> bossesDefeated = new List<string>();
        public List<string> heirloomsFound = new List<string>();

        /// <summary>Title of the heir who laid this one's shade to rest; empty while it walks.</summary>
        public string laidToRestBy;

        // The living family; absent (zero) in older saves.

        /// <summary>"Blood", "MarriedIn" or "Cadet"; empty is Blood.</summary>
        public string kin;

        /// <summary>The parent who married in; 0 when none (ids start at 1).</summary>
        public int otherParentId;

        public List<string> fromOtherParent = new List<string>();
        public List<string> trueBred = new List<string>();

        /// <summary>A married-in spouse's house.</summary>
        public string house;

        public int birthYear;
        public int lifespan;

        /// <summary>True once the person died (below or of old age); <see cref="deathYear"/> says when.</summary>
        public bool dead;
        public int deathYear;

        /// <summary>The spouse; 0 while unwed.</summary>
        public int spouseId;
        public int descents;
        public int seasons;
        public int deepestFloor;
        public int bloodMight;
        public int renown;
        public int dowry;

        // Family choices; absent (empty, zero) in older saves.

        /// <summary>How the marriage came about ("Outsider", "House", "OnTheirOwn"); empty is unknown.</summary>
        public string match;

        /// <summary>True when <see cref="wedYear"/> holds the wedding's year.</summary>
        public bool wedKnown;
        public int wedYear;

        /// <summary>The teacher; 0 when none.</summary>
        public int teacherId;

        /// <summary>"Training", "Finished" or "CutShort"; empty is none.</summary>
        public string training;
        public int trainingDone;
        public int taughtMight;
        public string taughtClass;
        public int techniquePercent;

        /// <summary>The year the lessons ended; 0 while they run and in older saves.</summary>
        public int lessonsEnded;
    }

    [Serializable]
    public sealed class HeirloomRecord
    {
        public string heirloom;
        public int foundBy;
    }

    [Serializable]
    public sealed class CursesRecord
    {
        public bool unlocked;
        public List<string> active = new List<string>();
    }

    [Serializable]
    public sealed class CodexRecord
    {
        public List<string> enemies = new List<string>();
        public List<string> patterns = new List<string>();
        public List<string> taughtPatterns = new List<string>();
        public List<string> perfectedPatterns = new List<string>();
        public List<string> minigames = new List<string>();
        public List<string> perfectedMinigames = new List<string>();
        public List<SightingRecord> genes = new List<SightingRecord>();
        public List<SightingRecord> combos = new List<SightingRecord>();
        public List<string> elites = new List<string>();
        public List<string> heirlooms = new List<string>();
        public List<string> lessons = new List<string>();

        /// <summary>Read lessons and taught patterns waiting to be shown again after a tips reset; missing in old saves.</summary>
        public List<string> lessonsAgain = new List<string>();
        public List<string> patternsAgain = new List<string>();
        public List<CountRecord> meetings = new List<CountRecord>();

        /// <summary>Keys of the gear found; missing in old saves.</summary>
        public List<string> gear = new List<string>();

        /// <summary>Codex pages the player has opened (<see cref="Codex.ReadPages"/>); missing in old saves.</summary>
        public List<string> pages = new List<string>();

        /// <summary>False in a save written before <see cref="pages"/> existed: its known entries then count as read.</summary>
        public bool pagesKept;

        /// <summary>Tips shown for lessons not yet read (LessonPacer); missing in old saves.</summary>
        public List<CountRecord> tips = new List<CountRecord>();
    }

    /// <summary>How many times the family has met a Codex entry.</summary>
    [Serializable]
    public sealed class CountRecord
    {
        public string id;
        public int count;
    }

    /// <summary>A codex entry for a gene or combo and the heir who showed it first.</summary>
    [Serializable]
    public sealed class SightingRecord
    {
        /// <summary>The gene or combo, by name.</summary>
        public string id;

        /// <summary>The heir who showed it first, for the "NEW GENE" badge; -1 when unknown.</summary>
        public int heirId = -1;
    }

    /// <summary>The family's gear: owned items, what is worn, shards and the shrine's pity.</summary>
    [Serializable]
    public sealed class GearRecord
    {
        public List<GearItemRecord> stash = new List<GearItemRecord>();

        /// <summary>Keys ("base-id:Rarity") of the worn items.</summary>
        public List<string> equipped = new List<string>();

        public int shards;

        /// <summary>Pulls since the last Epic or Legendary.</summary>
        public int pullsSinceEpic;

        /// <summary>Pulls since the last Legendary.</summary>
        public int pullsSinceLegendary;

        public int totalPulls;

        /// <summary>Gear left on the bodies of fallen heirs; missing in old saves.</summary>
        public List<GearBodyRecord> bodies = new List<GearBodyRecord>();
    }

    [Serializable]
    public sealed class GearBodyRecord
    {
        public int heirId;
        public int floor;
        public List<GearItemRecord> items = new List<GearItemRecord>();
    }

    [Serializable]
    public sealed class GearItemRecord
    {
        public string baseId;
        public string rarity;
        public int level;

        /// <summary>Durability points lost; 0 (also in old saves) is a whole item.</summary>
        public int worn;

        /// <summary>A shiny item. Added with shiny items: an older save reads false.</summary>
        public bool shiny;
    }

    /// <summary>One entry of the daily-best map: a yyyymmdd date and the best score that day.</summary>
    [Serializable]
    public sealed class DailyBestRecord
    {
        public int date;
        public int score;
    }
}
