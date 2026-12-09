using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// The names of one language: given names for heirs and family names for
    /// houses. Every pick takes exactly one roll from the random source,
    /// whatever the pack, so the same seed breeds the same heirs in every
    /// language and only their names differ.
    /// </summary>
    public sealed class NamePack
    {
        private readonly string[] _given;
        private readonly string[] _families;

        internal NamePack(string language, string[] given, string[] families)
        {
            Language = language ?? string.Empty;
            _given = given ?? throw new ArgumentNullException(nameof(given));
            _families = families ?? throw new ArgumentNullException(nameof(families));
        }

        /// <summary>The language code ("tr"), or empty for the classic pack used when no language is set.</summary>
        public string Language { get; }

        public IReadOnlyList<string> Given => _given;

        /// <summary>House names: each reads well after "The House of".</summary>
        public IReadOnlyList<string> Families => _families;

        /// <summary>
        /// A given name that is not in <paramref name="taken"/>, so siblings
        /// never share one. Names that differ only by marks or capitals count
        /// as the same ("Ruzgar" takes "Rüzgar").
        /// </summary>
        public string PickGiven(IRandom random, ICollection<string> taken = null) => Pick(_given, random, taken);

        /// <summary>A house name; never <paramref name="not"/>, so asking for another suggestion always changes it.</summary>
        public string PickFamily(IRandom random, string not = null) =>
            Pick(_families, random, string.IsNullOrEmpty(not) ? null : new[] { not });

        /// <summary>Where a given name stands in this pack, or -1.</summary>
        public int IndexOfGiven(string name) => Array.IndexOf(_given, name);

        /// <summary>Where a house name stands in this pack, or -1.</summary>
        public int IndexOfFamily(string name) => Array.IndexOf(_families, name);

        private static string Pick(string[] pool, IRandom random, ICollection<string> taken)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            HashSet<string> spoken = null;
            if (taken != null && taken.Count > 0)
            {
                spoken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var name in taken)
                {
                    if (name != null) spoken.Add(NameLetters.Fold(name));
                }
            }

            var free = new List<string>(pool.Length);
            foreach (var name in pool)
            {
                if (spoken == null || !spoken.Contains(NameLetters.Fold(name))) free.Add(name);
            }

            if (free.Count == 0) throw new InvalidOperationException("Every name in the pool is taken.");
            return free[random.Range(0, free.Count - 1)];
        }
    }
}
