using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// What the family has seen and learned: the bestiary (elites apart),
    /// patterns, rooms, genes, gene combos and heirlooms, plus which patterns
    /// were already taught with the first-sight card. Entries are only ever
    /// added.
    /// <para>
    /// Genes and combos remember the heir who showed them first, so a child's
    /// card can say "NEW GENE" for as long as the offer stands, across saves.
    /// </para>
    /// </summary>
    public sealed class Codex
    {
        private readonly HashSet<string> _enemies = new HashSet<string>();
        private readonly HashSet<string> _elites = new HashSet<string>();
        private readonly HashSet<PatternId> _patterns = new HashSet<PatternId>();
        private readonly HashSet<PatternId> _taught = new HashSet<PatternId>();
        private readonly HashSet<PatternId> _taughtAgain = new HashSet<PatternId>();
        private readonly HashSet<string> _lessonsAgain = new HashSet<string>();
        private readonly Dictionary<string, int> _tips = new Dictionary<string, int>();
        private readonly HashSet<PatternId> _perfectedPatterns = new HashSet<PatternId>();
        private readonly HashSet<MinigameId> _minigames = new HashSet<MinigameId>();
        private readonly HashSet<MinigameId> _perfectedMinigames = new HashSet<MinigameId>();
        private readonly Dictionary<GeneId, int> _genes = new Dictionary<GeneId, int>();
        private readonly Dictionary<GeneComboId, int> _combos = new Dictionary<GeneComboId, int>();
        private readonly HashSet<HeirloomId> _heirlooms = new HashSet<HeirloomId>();
        private readonly HashSet<string> _lessons = new HashSet<string>();
        private readonly Dictionary<string, int> _meetings = new Dictionary<string, int>();
        private readonly HashSet<string> _gear = new HashSet<string>();
        private readonly HashSet<string> _pages = new HashSet<string>();

        /// <summary>Heir id for an entry whose first sighting has no heir (an old save, a test).</summary>
        public const int NoHeir = -1;

        public IReadOnlyCollection<string> Enemies => _enemies;

        /// <summary>Enemies met as an elite; the elite entry is its own page.</summary>
        public IReadOnlyCollection<string> Elites => _elites;

        public IReadOnlyCollection<PatternId> Patterns => _patterns;

        public IReadOnlyCollection<PatternId> TaughtPatterns => _taught;

        /// <summary>Lesson ids (<see cref="LessonCatalog"/>) whose first-meeting card the family has read.</summary>
        public IReadOnlyCollection<string> Lessons => _lessons;

        public bool HasLearned(string lessonId) => _lessons.Contains(lessonId) && !_lessonsAgain.Contains(lessonId);

        /// <summary>
        /// Tips shown for a good-to-know lesson not yet read (<see cref="LessonPacer"/>). Its Codex page opens and is
        /// marked new; reading it there, or tapping a tip, reads the lesson.
        /// </summary>
        public int TipsShown(string lessonId) => lessonId != null && _tips.TryGetValue(lessonId, out int n) ? n : 0;

        /// <summary>Every lesson that has had a tip, with how many.</summary>
        public IReadOnlyDictionary<string, int> Tips => _tips;

        /// <summary>A tip for <paramref name="lessonId"/> has shown (or a save is loading one).</summary>
        public void Tip(string lessonId, int count = 1)
        {
            if (string.IsNullOrEmpty(lessonId) || count <= 0) return;
            _tips[lessonId] = TipsShown(lessonId) + count;
        }

        /// <summary>Lessons already read that will show once more, because the tips were reset.</summary>
        public IReadOnlyCollection<string> LessonsToShowAgain => _lessonsAgain;

        /// <summary>Patterns already taught whose first-sight card will show once more.</summary>
        public IReadOnlyCollection<PatternId> PatternsToShowAgain => _taughtAgain;

        /// <summary>
        /// Reset tips: every first-time card the family has read shows again, as if
        /// never seen. The Codex keeps its record (<see cref="Lessons"/>,
        /// <see cref="TaughtPatterns"/>). Returns how many cards will show again.
        /// </summary>
        public int ShowAllAgain()
        {
            _lessonsAgain.UnionWith(_lessons);
            _taughtAgain.UnionWith(_taught);
            _tips.Clear();
            return _lessonsAgain.Count + _taughtAgain.Count;
        }

        /// <summary>Loading a save: a read lesson that is waiting to be shown again.</summary>
        public void MarkShowAgain(string lessonId)
        {
            if (_lessons.Contains(lessonId)) _lessonsAgain.Add(lessonId);
        }

        /// <summary>Loading a save: a taught pattern that is waiting to be shown again.</summary>
        public void MarkShowAgain(PatternId pattern)
        {
            if (_taught.Contains(pattern)) _taughtAgain.Add(pattern);
        }

        /// <summary>Fights the family has had with a Codex key (<see cref="CodexKnowledge.EnemyKey"/>).</summary>
        public int Meetings(string key) => _meetings.TryGetValue(key, out int n) ? n : 0;

        public IReadOnlyDictionary<string, int> AllMeetings => _meetings;

        /// <summary>Adds meetings (a run's, or a save's on load).</summary>
        public void AddMeetings(string key, int count)
        {
            if (string.IsNullOrEmpty(key) || count <= 0) return;
            _meetings[key] = Meetings(key) + count;
        }

        /// <summary>Marks a lesson read; false when it already was.</summary>
        public bool Learn(string lessonId)
        {
            if (string.IsNullOrEmpty(lessonId)) throw new ArgumentException("A lesson needs an id.", nameof(lessonId));
            bool again = _lessonsAgain.Remove(lessonId);
            bool added = _lessons.Add(lessonId);
            _tips.Remove(lessonId);
            return added || again;
        }

        public IReadOnlyCollection<PatternId> PerfectedPatterns => _perfectedPatterns;

        public IReadOnlyCollection<MinigameId> Minigames => _minigames;

        public IReadOnlyCollection<MinigameId> PerfectedMinigames => _perfectedMinigames;

        public IReadOnlyCollection<GeneId> Genes => _genes.Keys;

        /// <summary>Combos found so far; the codex draws the rest as silhouettes.</summary>
        public IReadOnlyCollection<GeneComboId> Combos => _combos.Keys;

        public IReadOnlyCollection<HeirloomId> Heirlooms => _heirlooms;

        public bool HasMet(string enemyId) => enemyId != null && _enemies.Contains(enemyId);

        public bool HasMetElite(string enemyId) => enemyId != null && _elites.Contains(enemyId);

        public bool HasSeen(PatternId pattern) => _patterns.Contains(pattern);

        public bool HasSeen(MinigameId minigame) => _minigames.Contains(minigame);

        public bool HasSeen(GeneId gene) => _genes.ContainsKey(gene);

        public bool HasSeen(GeneComboId combo) => _combos.ContainsKey(combo);

        public bool HasFound(HeirloomId heirloom) => _heirlooms.Contains(heirloom);

        /// <summary>The first-sight card for this pattern was shown; it plays at full speed from now on.</summary>
        public bool IsTaught(PatternId pattern) => _taught.Contains(pattern) && !_taughtAgain.Contains(pattern);

        public bool HasPerfected(PatternId pattern) => _perfectedPatterns.Contains(pattern);

        public bool HasPerfected(MinigameId minigame) => _perfectedMinigames.Contains(minigame);

        /// <summary>The heir who showed the gene first, <see cref="NoHeir"/> when unknown, or null when unseen.</summary>
        public int? FirstSeenBy(GeneId gene) => _genes.TryGetValue(gene, out int heir) ? heir : (int?)null;

        public int? FirstSeenBy(GeneComboId combo) => _combos.TryGetValue(combo, out int heir) ? heir : (int?)null;

        /// <summary>The genes this heir brought into the family first: the card's "NEW GENE" badges.</summary>
        public IReadOnlyList<GeneId> NewGenesOf(Heir heir)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            var fresh = new List<GeneId>();
            foreach (var gene in heir.Genes)
            {
                if (FirstSeenBy(gene) == heir.Id) fresh.Add(gene);
            }

            return fresh;
        }

        /// <summary>The combos this heir formed first.</summary>
        public IReadOnlyList<GeneComboId> NewCombosOf(Heir heir)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            var fresh = new List<GeneComboId>();
            foreach (var combo in heir.Combos)
            {
                if (FirstSeenBy(combo) == heir.Id) fresh.Add(combo);
            }

            return fresh;
        }

        /// <summary>Each returns true when the entry is new.</summary>
        public bool Meet(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) throw new ArgumentException("An enemy id is needed.", nameof(enemyId));
            return _enemies.Add(enemyId);
        }

        /// <summary>An elite has been met; the plain enemy counts as met too.</summary>
        public bool MeetElite(string enemyId)
        {
            Meet(enemyId);
            return _elites.Add(enemyId);
        }

        public bool See(PatternId pattern) => _patterns.Add(pattern);

        public bool See(MinigameId minigame) => _minigames.Add(minigame);

        public bool See(GeneId gene, int heirId = NoHeir)
        {
            if (_genes.ContainsKey(gene)) return false;
            _genes.Add(gene, heirId);
            return true;
        }

        public bool See(GeneComboId combo, int heirId = NoHeir)
        {
            if (_combos.ContainsKey(combo)) return false;
            _combos.Add(combo, heirId);
            return true;
        }

        /// <summary>An heir has been seen by the family (a child on offer): its genes and combos enter the codex.</summary>
        public void SeeHeir(Heir heir)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            foreach (var gene in heir.Genes) See(gene, heir.Id);
            foreach (var combo in heir.Combos) See(combo, heir.Id);
        }

        public bool Find(HeirloomId heirloom) => _heirlooms.Add(heirloom);

        /// <summary>Gear the family has found: keys ("base-id:Rarity") of every item it has held, even after it was sold or lost.</summary>
        public IReadOnlyCollection<string> FoundGear => _gear;

        public bool HasFound(GearItem item) => item != null && _gear.Contains(item.Key);

        public bool HasFoundGear(string key) => _gear.Contains(key);

        /// <summary>Lists an item as found; true the first time. A shiny also lists its plain rarity, so the page's rarities stay whole.</summary>
        public bool FindGear(GearItem item)
        {
            if (item == null) return false;
            bool plain = _gear.Add(GearItem.KeyOf(item.Base.Id, item.Rarity));
            bool shiny = item.IsShiny && _gear.Add(item.Key);
            return plain || shiny;
        }

        /// <summary>True when the family has held a shiny of this base (any rarity).</summary>
        public bool HasFoundShiny(string baseId)
        {
            foreach (var key in _gear)
            {
                if (key.StartsWith(baseId + ":", StringComparison.Ordinal) && key.EndsWith(":Shiny", StringComparison.Ordinal)) return true;
            }

            return false;
        }

        /// <summary>How many different shiny items (base and rarity) the family has held.</summary>
        public int ShinyFound
        {
            get
            {
                int count = 0;
                foreach (var key in _gear)
                {
                    if (key.EndsWith(":Shiny", StringComparison.Ordinal)) count++;
                }

                return count;
            }
        }

        /// <summary>How many different shiny items of <paramref name="rarity"/> the family has held.</summary>
        public int ShinyFoundOf(GearRarity rarity)
        {
            string suffix = ":" + rarity + ":Shiny";
            int count = 0;
            foreach (var key in _gear)
            {
                if (key.EndsWith(suffix, StringComparison.Ordinal)) count++;
            }

            return count;
        }

        internal bool FindGear(string key) => !string.IsNullOrEmpty(key) && _gear.Add(key);

        /// <summary>
        /// Codex pages the player has opened, by the page's key ("enemy:gravedigger",
        /// "gene:Lucky", "lesson:attack:Strike"). A known entry whose page was never
        /// opened wears a NEW mark on its tile.
        /// </summary>
        public IReadOnlyCollection<string> ReadPages => _pages;

        /// <summary>
        /// True for a family saved before the Codex kept <see cref="ReadPages"/>:
        /// everything it knew then counts as read the first time the Codex opens
        /// (see <see cref="ReadAll"/>), so an old family is not buried in NEW marks.
        /// </summary>
        public bool PagesPredateTracking { get; internal set; }

        public bool HasRead(string page) => page != null && _pages.Contains(page);

        /// <summary>Records that the player opened a page; true the first time.</summary>
        public bool Read(string page)
        {
            if (string.IsNullOrEmpty(page) || !_pages.Add(page)) return false;
            // A lesson's page read in the Codex after its tip: the lesson is read.
            const string lessonPage = "lesson:";
            if (page.StartsWith(lessonPage, StringComparison.Ordinal))
            {
                string id = page.Substring(lessonPage.Length);
                if (_tips.ContainsKey(id)) Learn(id);
            }

            return true;
        }

        /// <summary>Marks every page in <paramref name="pages"/> read and ends the old-save grace. Returns how many were new.</summary>
        public int ReadAll(IEnumerable<string> pages)
        {
            if (pages == null) throw new ArgumentNullException(nameof(pages));
            int added = 0;
            foreach (var page in pages)
            {
                // A ledger page is found after the marks began, however old the family is: it stays new.
                if (page != null && page.StartsWith(Story.LedgerPage.KeyPrefix, StringComparison.Ordinal)) continue;
                if (Read(page)) added++;
            }

            PagesPredateTracking = false;
            return added;
        }

        /// <summary>Marks a pattern taught; a taught pattern has been seen too.</summary>
        public bool Teach(PatternId pattern)
        {
            _patterns.Add(pattern);
            bool again = _taughtAgain.Remove(pattern);
            return _taught.Add(pattern) || again;
        }

        public bool Perfect(PatternId pattern)
        {
            _patterns.Add(pattern);
            return _perfectedPatterns.Add(pattern);
        }

        public bool Perfect(MinigameId minigame)
        {
            _minigames.Add(minigame);
            return _perfectedMinigames.Add(minigame);
        }

        /// <summary>Folds a run's sightings in.</summary>
        public void Absorb(RunStats stats)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            foreach (var id in stats.EnemiesMet) Meet(id);
            foreach (var pair in stats.Meetings) AddMeetings(pair.Key, pair.Value);
            foreach (var id in stats.EnemiesDefeated) Meet(id);
            foreach (var id in stats.ElitesMet) MeetElite(id);
            foreach (var pattern in stats.PatternsMet) See(pattern);
            foreach (var pattern in stats.PatternsPerfected) Perfect(pattern);
            foreach (var minigame in stats.MinigamesPlayed) See(minigame);
            foreach (var minigame in stats.MinigamesPerfected) Perfect(minigame);
        }
    }
}
