using System;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// Display names that changed after saves were written. A save keeps the
    /// words it was written with (a heir's killer, a chronicle line), so they
    /// are brought up to date as the save is read. Only whole names change:
    /// ids, keys and the save's own place never do.
    /// </summary>
    public static class Renames
    {
        private static readonly string[,] Names =
        {
            { "Gatekeeper Galio", "Gatekeeper Gabalio" },
            { "Servant of Galio", "Servant of Gabalio" },
            { "Ultimate Galio", "Ultimate Gabalio" },
            { "Galio's Den", "Gabalio's Den" },
        };

        /// <summary><paramref name="text"/> with every old name in it replaced by today's; null and empty pass through.</summary>
        public static string Current(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            for (int i = 0; i < Names.GetLength(0); i++)
            {
                if (text.IndexOf(Names[i, 0], StringComparison.Ordinal) >= 0) text = text.Replace(Names[i, 0], Names[i, 1]);
            }

            return text;
        }
    }
}
