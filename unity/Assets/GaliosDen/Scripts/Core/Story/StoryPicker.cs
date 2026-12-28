using System;

namespace GaliosDen.Core.Story
{
    /// <summary>
    /// Who says what now. Pure: it reads the facts and the book and changes
    /// neither, and it never rolls a die, so a seed gives the same run whatever
    /// was said in it. The rules, in order:
    /// <list type="number">
    /// <item>Only lines that are true in this meeting.</item>
    /// <item>A line for once in the life of a house, if one has just become true.</item>
    /// <item>Then what the speaker remembers of the family, then what they
    /// notice, then what they say to anyone. A remembered line rests for a few
    /// meetings before it comes again.</item>
    /// <item>Of what is left, the line said longest ago; never the same one
    /// twice in a row while there is another.</item>
    /// </list>
    /// </summary>
    public static class StoryPicker
    {
        /// <summary>The line to say, or null when the speaker has nothing for this moment. Say it with <see cref="StoryBook.Say"/>.</summary>
        public static StoryLine Pick(StorySpeaker speaker, StoryMoment moment, StoryFacts facts, StoryBook book)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            if (book == null) throw new ArgumentNullException(nameof(book));
            StoryLine best = null;
            StoryLine last = LastOf(speaker, moment, book);
            bool lastFits = false;
            foreach (var line in WardenLines.All)
            {
                if (line.Speaker != speaker || line.Moment != moment || !line.Fits(facts)) continue;
                if (line.Tier == StoryTier.Once && book.HasSaid(line.Id)) continue;
                if (line == last)
                {
                    lastFits = true;
                    continue;
                }

                if (Resting(line, book)) continue;
                if (best == null || line.Tier > best.Tier || (line.Tier == best.Tier && book.LastSaid(line.Id) < book.LastSaid(best.Id))) best = line;
            }

            return best ?? (lastFits ? last : null);
        }

        /// <summary>
        /// Whether a boss speaks when it enters <paramref name="phase"/>. The
        /// First Keeper and Gabalio with the red eyes speak at every turn of
        /// the fight. The others speak once: early to a house that has never
        /// beaten them, for it may not see the end, and at the last turn to one
        /// that has.
        /// </summary>
        public static bool SpeaksAt(StorySpeaker speaker, StoryFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            if (facts.Phase < 2) return false;
            if (speaker == StorySpeaker.FirstKeeper || speaker == StorySpeaker.UltimateGalio) return true;
            return facts.Phase == (facts.Beaten == 0 ? 2 : Math.Max(2, facts.Phases));
        }

        private static StoryLine LastOf(StorySpeaker speaker, StoryMoment moment, StoryBook book)
        {
            StoryLine last = null;
            foreach (var line in WardenLines.All)
            {
                if (line.Speaker != speaker || line.Moment != moment || !book.HasSaid(line.Id)) continue;
                if (last == null || book.LastSaid(line.Id) > book.LastSaid(last.Id)) last = line;
            }

            return last;
        }

        /// <summary>Fewer than <see cref="StoryLine.Rest"/> other lines have been said here since.</summary>
        private static bool Resting(StoryLine line, StoryBook book)
        {
            if (line.Rest <= 0 || !book.HasSaid(line.Id)) return false;
            int at = book.LastSaid(line.Id), since = 0;
            foreach (var other in WardenLines.All)
            {
                if (other.Speaker == line.Speaker && other.Moment == line.Moment && book.LastSaid(other.Id) > at) since++;
            }

            return since < line.Rest;
        }
    }
}
