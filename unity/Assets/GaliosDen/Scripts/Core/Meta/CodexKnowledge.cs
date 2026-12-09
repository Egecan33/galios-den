using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>One thing the Codex knows, or will know, about an entry.</summary>
    public sealed class KnowledgeFact
    {
        internal KnowledgeFact(int tier, string label, string text, bool known)
        {
            Tier = tier;
            Label = label;
            Text = text;
            Known = known;
        }

        /// <summary>1 to 4: the knowledge tier that reveals it.</summary>
        public int Tier { get; }

        public string Label { get; }

        /// <summary>The fact, or empty while it is still sealed.</summary>
        public string Text { get; }

        public bool Known { get; }
    }

    /// <summary>
    /// The Codex learns by meeting (DESIGN, "Codex"): every fight with an enemy adds a little.
    /// Tier 1 on the first meeting (what it is), tier 2 its traits explained, tier 3 its moves,
    /// tier 4 the way to beat it and its words. A common is fully known after 8 meetings, a boss after 5.
    /// </summary>
    public static class CodexKnowledge
    {
        public const int CommonMeetings = 8;
        public const int BossMeetings = 5;
        public const int MaxTier = 4;

        public static string EnemyKey(string enemyId) => "enemy:" + enemyId;

        public static int Needed(EnemyDefinition enemy)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            return BossCatalog.FromEnemyId(enemy.Id).HasValue ? BossMeetings : CommonMeetings;
        }

        /// <summary>
        /// Whether the bestiary has a row for the enemy. Every enemy has one,
        /// sealed until it is met; a secret boss (<see cref="BossCatalog.IsSecret"/>)
        /// has none, and is left out of the count, until the family has met it.
        /// </summary>
        public static bool IsListed(EnemyDefinition enemy, Codex codex)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            if (codex == null) throw new ArgumentNullException(nameof(codex));
            var boss = BossCatalog.FromEnemyId(enemy.Id);
            if (!boss.HasValue || !BossCatalog.IsSecret(boss.Value)) return true;
            return codex.HasMet(enemy.Id) || codex.Meetings(EnemyKey(enemy.Id)) > 0;
        }

        /// <summary>
        /// The lessons the Codex has a row for, in its order: every lesson of
        /// <see cref="LessonCatalog.All"/>, sealed or read, then each of
        /// <see cref="LessonCatalog.Secrets"/> the family has read.
        /// </summary>
        public static IReadOnlyList<Lesson> ListedLessons(Codex codex)
        {
            if (codex == null) throw new ArgumentNullException(nameof(codex));
            var listed = new List<Lesson>(LessonCatalog.All);
            foreach (var lesson in LessonCatalog.Secrets)
            {
                if (codex.HasLearned(lesson.Id) || codex.TipsShown(lesson.Id) > 0) listed.Add(lesson);
            }

            return listed;
        }

        /// <summary>0 unmet, then 1 to 4; 4 is fully known.</summary>
        public static int Tier(int meetings, int needed)
        {
            if (needed < 1) throw new ArgumentOutOfRangeException(nameof(needed));
            if (meetings <= 0) return 0;
            if (meetings >= needed) return MaxTier;
            if (meetings >= (int)Math.Ceiling(needed * 0.7)) return 3;
            if (meetings >= (int)Math.Ceiling(needed * 0.35)) return 2;
            return 1;
        }

        /// <summary>Meetings still needed to reach <paramref name="tier"/>.</summary>
        public static int MeetingsFor(int tier, int needed)
        {
            switch (tier)
            {
                case 1: return 1;
                case 2: return (int)Math.Ceiling(needed * 0.35);
                case 3: return (int)Math.Ceiling(needed * 0.7);
                default: return needed;
            }
        }

        /// <summary>The kind of creature with its article, for the Seen line: "an undead", "a humanoid".</summary>
        public static string Kind(Archetype archetype)
        {
            string kind = archetype.ToString().ToLowerInvariant();
            return ("aeiou".IndexOf(kind[0]) >= 0 ? "an " : "a ") + kind;
        }

        /// <summary>Everything the Codex shows for an enemy met <paramref name="meetings"/> times, sealed facts included.</summary>
        public static IReadOnlyList<KnowledgeFact> Facts(EnemyDefinition enemy, int meetings)
        {
            int needed = Needed(enemy);
            int tier = Tier(meetings, needed);
            var traits = enemy.Traits;
            var moves = Moves(enemy);
            var facts = new List<KnowledgeFact>();

            // The variant is the model's key ("gravedigger", "hex"), never words for the page: say what was seen.
            string seen = enemy.Name + ", " + Kind(enemy.Archetype) + " of the den.";
            var secret = BossCatalog.FromEnemyId(enemy.Id);
            if (secret.HasValue && BossCatalog.IsSecret(secret.Value)) seen = enemy.Name + ", woken by the First Keeper's fall.";
            facts.Add(Fact(1, "Seen", seen, tier));

            var traitText = new List<string>();
            if (traits != null && !string.IsNullOrEmpty(traits.Trait)) traitText.Add(traits.Trait + ": " + (traits.Tell ?? string.Empty).TrimEnd('.') + ".");
            if (traits != null)
                foreach (var lesson in LessonCatalog.TraitsOf(traits)) traitText.Add(lesson.Title + ": " + lesson.Lines[0]);
            facts.Add(Fact(2, "Traits", traitText.Count > 0 ? string.Join(" ", traitText) : "No tricks beyond its blows.", tier));

            string moveText = moves.Count > 0
                ? string.Join(", ", moves.Select(p => PatternCatalog.Info(p).Name + " (" + PatternCatalog.Info(p).Verb + ")"))
                : "Its blows are plain strikes.";
            facts.Add(Fact(3, "Moves", moveText, tier));

            string tip = moves.Count > 0
                ? "Against its " + PatternCatalog.Info(moves[0]).Name + ": " + LessonCatalog.For(moves[0]).Lines[1]
                : "Parry on the ring and slash on your turn.";
            if (traits != null && !string.IsNullOrEmpty(traits.Quote)) tip += " It says: “" + traits.Quote + "”";
            facts.Add(Fact(4, "Mastery", tip, tier));
            return facts;
        }

        /// <summary>The enemy's moves, signature first; a boss's every phase.</summary>
        public static IReadOnlyList<PatternId> Moves(EnemyDefinition enemy)
        {
            var boss = BossCatalog.FromEnemyId(enemy.Id);
            if (boss.HasValue)
            {
                var all = new List<PatternId>();
                for (int phase = 1; phase <= BossCatalog.FullPhases; phase++)
                    foreach (var move in BossCatalog.Moves(boss.Value, phase))
                        if (!all.Contains(move)) all.Add(move);
                return all;
            }

            try
            {
                return BiomeCatalog.AllMoves(enemy.Id);
            }
            catch (ArgumentException)
            {
                return Array.Empty<PatternId>();
            }
        }

        private static KnowledgeFact Fact(int factTier, string label, string text, int tier) =>
            new KnowledgeFact(factTier, label, tier >= factTier ? text ?? string.Empty : string.Empty, tier >= factTier);
    }
}
