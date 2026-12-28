using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Story
{
    /// <summary>
    /// What the family's save remembers of the story: which lines have been
    /// said and in what order (a counter, never a die), and which ledger pages
    /// have been found.
    /// </summary>
    public sealed class StoryBook
    {
        private readonly Dictionary<string, int> _said = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<int> _pages = new List<int>();

        /// <summary>Lines said since the house was founded; the counter the picker goes by.</summary>
        public int Spoken { get; private set; }

        /// <summary>Every line said, with the count it was last said at.</summary>
        public IReadOnlyDictionary<string, int> Said => _said;

        /// <summary>Numbers of the ledger pages found, in the order they were found.</summary>
        public IReadOnlyList<int> Pages => _pages;

        /// <summary>
        /// False only for a family saved before the story existed: the pages it
        /// has already earned are then handed over at once
        /// (<see cref="Meta.Progression"/> does it on load).
        /// </summary>
        public bool Begun { get; internal set; }

        public bool HasSaid(string id) => id != null && _said.ContainsKey(id);

        /// <summary>The count at which the line was last said; 0 for one never said.</summary>
        public int LastSaid(string id) => id != null && _said.TryGetValue(id, out int at) ? at : 0;

        /// <summary>The line has been said now.</summary>
        public void Say(StoryLine line)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            _said[line.Id] = ++Spoken;
        }

        public bool HasPage(int number) => _pages.Contains(number);

        /// <summary>Puts a page in the book; false when it is there already or there is no such page.</summary>
        public bool AddPage(int number)
        {
            if (LedgerPages.Find(number) == null || _pages.Contains(number)) return false;
            _pages.Add(number);
            return true;
        }

        /// <summary>Loading a save: a line said at that count. A line this build does not know is kept, so nothing is lost by going back a version.</summary>
        internal void Restore(string id, int at)
        {
            if (string.IsNullOrEmpty(id) || at <= 0) return;
            _said[id] = at;
            Spoken = Math.Max(Spoken, at);
        }
    }
}
