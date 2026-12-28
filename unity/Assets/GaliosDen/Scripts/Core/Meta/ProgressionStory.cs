using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Story;

namespace GaliosDen.Core.Meta
{
    /// <summary>The story's part of the family: what has been said in the den, and the pages of the ledger found.</summary>
    public sealed partial class Progression
    {
        /// <summary>Lines said and ledger pages found. The game writes a line into it as it is said; it is saved with the family's next change.</summary>
        public StoryBook Story => _state.Story;

        /// <summary>
        /// The line <paramref name="speaker"/> says now, written into the book;
        /// null when there is none. Nothing is saved here: a save in the middle
        /// of a fight would be felt, and a run left halfway is met again anyway.
        /// </summary>
        public StoryLine Speak(StorySpeaker speaker, StoryMoment moment, StoryFacts facts)
        {
            var line = StoryPicker.Pick(speaker, moment, facts, Story);
            if (line != null) Story.Say(line);
            return line;
        }

        /// <summary>The descent's page: the earliest one due. One at a time, so a house that is ahead of its ledger still reads it in order.</summary>
        private LedgerPage FindPage()
        {
            var page = LedgerPages.Next(LedgerFacts.Of(this), Story);
            return page != null && Story.AddPage(page.Number) ? page : null;
        }

        /// <summary>
        /// A family saved before the story: every page it has earned is found
        /// at once, unread in the Codex. The wardens know it from the tree and
        /// the Codex (<see cref="StoryFacts.Of"/>), so they do not introduce themselves.
        /// </summary>
        private void BeginStory()
        {
            if (Story.Begun) return;
            Story.Begun = true;
            while (FindPage() != null)
            {
            }
        }

        private int FallenBefore(Heir person)
        {
            int count = 0;
            foreach (var other in Bloodline.All)
            {
                if (other.Id != person.Id && other.Fate == HeirFate.Fell) count++;
            }

            return count;
        }

        /// <summary>A playtest house has every page it has earned (or all of them), and has read them.</summary>
        internal void FindPagesForDevHouse(bool all)
        {
            while (FindPage() != null)
            {
            }

            foreach (var page in LedgerPages.All)
            {
                if (all) Story.AddPage(page.Number);
                if (Story.HasPage(page.Number)) Codex.Read(page.Key);
            }
        }
    }
}
