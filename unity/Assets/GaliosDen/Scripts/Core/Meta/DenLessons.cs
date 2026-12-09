using System.Collections.Generic;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The first-meeting cards of the den events, of the later genes
    /// (51-60), whose effects show up in a fight by themselves, and of the
    /// senses, which change the whole picture for the whole descent. Each is
    /// worth a word the first time an heir carries one.
    /// <see cref="LessonCatalog"/> lists them after the rooms.
    /// </summary>
    public static class DenLessons
    {
        /// <summary>The one card about den events, shown when the family meets its first.</summary>
        public const string EventsId = "event:Choice";

        /// <summary>How the den events work.</summary>
        public static Lesson Events => LessonCatalog.Get(EventsId);

        public static string GeneLessonId(GeneId gene) => "gene:" + gene;

        /// <summary>The gene's card, or null for a gene that has none.</summary>
        public static Lesson For(GeneId gene) => LessonCatalog.Get(GeneLessonId(gene));

        /// <summary>The cards of the genes an heir carries, in gene order.</summary>
        public static IEnumerable<Lesson> GenesOf(IReadOnlyList<GeneId> genes)
        {
            if (genes == null) yield break;
            for (int i = 0; i < genes.Count; i++)
            {
                var lesson = For(genes[i]);
                if (lesson != null) yield return lesson;
            }
        }

        internal static IEnumerable<Lesson> Build()
        {
            yield return new Lesson(EventsId, LessonKind.Event, "Den Events", "CHOOSE",
                "Between fights the den sometimes offers a choice.",
                "Every choice shows its price, its prize and its odds. Nothing is hidden.",
                "There is always a way to walk on.");

            yield return Gene(GeneId.ThickSkull,
                "The first blow that lands on you in every fight does half damage.",
                "It will not save you twice: answer the second one.");
            yield return Gene(GeneId.Grudge,
                "When a blow lands on you, your next slash deals double.",
                "Being hit is never wasted. Make the answer a PERFECT.");
            yield return Gene(GeneId.Hiccups,
                "Every fourth slash is hiccuped away, however well you time it.",
                "Count your slashes: the fourth never lands.",
                "The family is paid 20% more gold for the trouble.");
            yield return Gene(GeneId.StageFright,
                "In front of a boss or an elite your nerve goes: the PERFECT window is 30% smaller.",
                "GOOD still works. Take what you can get.",
                "The family is paid 30% more gold for the trouble.");
            yield return Gene(GeneId.Sleepwalker,
                "You start every fight asleep: its first attack is parried for you.",
                "But your first slash of the fight swings at nothing.");
            yield return Gene(GeneId.Pacifist,
                "On your first turn of a fight your slashes do no damage.",
                "Every fight starts with 2 Focus instead: open with your ability.");
            yield return Gene(GeneId.NightOwl,
                "Even floors are your night: you deal 25% more damage there.",
                "On odd floors you are half asleep and deal 15% less.");
            yield return Gene(GeneId.Fanged,
                "Every kill heals you for 8% of your max HP.",
                "Potions sit badly with you: they heal 30% less.");
            yield return Gene(GeneId.Gambler,
                "Every kill's gold is a toss: double or a quarter, at even odds.",
                "Over a run it pays a little more. On one floor it may not.");
            yield return Gene(GeneId.Loudmouth,
                "They hear you coming: an elite is twice as likely on a floor's fourth slot.",
                "Elites hit harder, pay triple and always drop a potion.");

            // The senses last the whole descent, in the Hall and in the den, and each pays the family for the trouble.
            yield return Gene(GeneId.ToneDeaf,
                "This heir hears the world through wool: every sound is muffled, the whole descent.",
                "There is no beat and no chant to time by. Watch the rings instead.",
                "The family is paid 25% more gold for the trouble.");
            yield return Gene(GeneId.NightBlind,
                "The edges of the world stay dark for this heir, the whole descent.",
                "In a fight every ring fades halfway in: count the rest of the way.",
                "The family is paid 45% more gold for the trouble.");
            yield return Gene(GeneId.Colorblind,
                "This heir sees no colour, in the Hall or in the den, the whole descent.",
                "Shapes still tell attacks apart: a spiked ring is heavy, a striped bar is a charge.",
                "The family is paid 20% more gold for the trouble.");
            yield return Gene(GeneId.Nearsighted,
                "A rare one. Everything is a blur for this heir, the whole descent.",
                "Rings, arrows and markers only show in the last part of a windup.",
                "The family is paid 40% more gold for the trouble.");
            yield return Gene(GeneId.Seasick,
                "The world sways for this heir the whole descent, and the strike line drifts.",
                "Reduced motion in Settings calms it.",
                "The family is paid 20% more gold for the trouble.");
            yield return Gene(GeneId.WordBlind,
                "A rare one. Words turn to gibberish for this heir, most of all where you choose.",
                "Numbers stay true, and so do Settings and the Codex. Read the odds, not the story.",
                "The family is paid 45% more gold for the trouble.");
            yield return Gene(GeneId.TopsyTurvy,
                "A rare one. This heir sees the whole world upside down, the whole descent.",
                "Turn the phone around and it all comes right. Touches turn with the picture.",
                "The family is paid 50% more gold for the trouble.");
        }

        /// <summary>The genes that change what the player sees or hears on every screen, for as long as the heir lives.</summary>
        public static IReadOnlyList<GeneId> Senses { get; } = new[]
        {
            GeneId.ToneDeaf, GeneId.NightBlind, GeneId.Colorblind, GeneId.Nearsighted, GeneId.Seasick, GeneId.WordBlind, GeneId.TopsyTurvy,
        };

        private static Lesson Gene(GeneId gene, params string[] lines)
        {
            var info = GeneCatalog.Get(gene);
            return new Lesson(GeneLessonId(gene), LessonKind.Gene, info.Name, info.Kind.ToString().ToUpperInvariant(), lines);
        }
    }
}
