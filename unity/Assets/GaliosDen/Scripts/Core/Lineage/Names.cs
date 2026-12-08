using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Anatolian given and family names, written in plain ASCII because the
    /// game font has no Turkish-only letters (so "Ruzgar", not "Rüzgar").
    /// </summary>
    public static class Names
    {
        private static readonly string[] GivenNames =
        {
            "Aras", "Defne", "Kaan", "Selin", "Bora", "Ece", "Deniz", "Mert",
            "Ada", "Emir", "Nehir", "Tuna", "Ozan", "Arda", "Elif", "Zeynep",
            "Cem", "Derin", "Toprak", "Ilgaz", "Umay", "Batu", "Alp", "Ayla",
            "Bilge", "Lale", "Mira", "Peri", "Yaz", "Doruk", "Eren", "Kuzey",
            "Sarp", "Asya", "Ela", "Nil", "Inci", "Ruzgar", "Ekin", "Kerem",
            "Duru", "Tolga",
        };

        private static readonly string[] FamilyNames =
        {
            "Demir", "Kaya", "Yildiz", "Aydin", "Arslan", "Kurt", "Tekin", "Erdem",
            "Karaca", "Uzun", "Ates", "Tan", "Bayrak", "Akin", "Sezer", "Oral",
        };

        public static IReadOnlyList<string> Given => GivenNames;

        public static IReadOnlyList<string> Families => FamilyNames;

        /// <summary>A given name that is not in <paramref name="taken"/>, so siblings never share one.</summary>
        public static string PickGiven(IRandom random, ICollection<string> taken = null) => Pick(GivenNames, random, taken);

        public static string PickFamily(IRandom random) => Pick(FamilyNames, random, null);

        private static string Pick(string[] pool, IRandom random, ICollection<string> taken)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var free = new List<string>(pool.Length);
            foreach (var name in pool)
            {
                if (taken == null || !taken.Contains(name)) free.Add(name);
            }

            if (free.Count == 0) throw new InvalidOperationException("Every name in the pool is taken.");
            return free[random.Range(0, free.Count - 1)];
        }
    }
}
