using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Given and family names, one <see cref="NamePack"/> per game language
    /// (the lists are in Names.Packs.cs). New heirs and new houses take their
    /// names from the pack of the language the game is played in; heirs who
    /// already live keep theirs.
    /// <para>
    /// With no language set the names come from <see cref="Classic"/>: the
    /// first edition's Anatolian lists in plain ASCII ("Ruzgar"). Simulations
    /// and tests use it, so their families never change. The Turkish pack is
    /// the same lists with their true spelling ("Rüzgar"), now that the fonts
    /// are known to draw every letter (see <see cref="NameLetters"/>).
    /// </para>
    /// </summary>
    public static partial class Names
    {
        /// <summary>The pack used when no language is set: Anatolian names in plain ASCII.</summary>
        public static NamePack Classic => ClassicPack;

        /// <summary>One pack per language, in the order of <see cref="Languages.All"/>.</summary>
        public static IReadOnlyList<NamePack> Packs => PackTable;

        /// <summary>The pack of a language code; <see cref="Classic"/> when the code is empty or unknown.</summary>
        public static NamePack For(string language)
        {
            string code = Languages.Normalize(language);
            if (code.Length > 0)
            {
                foreach (var pack in PackTable)
                {
                    if (pack.Language == code) return pack;
                }
            }

            return ClassicPack;
        }

        /// <summary>The classic pack's given names.</summary>
        public static IReadOnlyList<string> Given => ClassicPack.Given;

        /// <summary>The classic pack's family names.</summary>
        public static IReadOnlyList<string> Families => ClassicPack.Families;

        /// <summary>A classic given name that is not in <paramref name="taken"/>, so siblings never share one.</summary>
        public static string PickGiven(IRandom random, ICollection<string> taken = null) => ClassicPack.PickGiven(random, taken);

        public static string PickFamily(IRandom random) => ClassicPack.PickFamily(random);

        /// <summary>
        /// A name in capitals for banners and kickers, cased the way its
        /// language does ("İnci" reads "İNCİ", "Weißdorn" "WEISSDORN"). Use it
        /// instead of ToUpperInvariant wherever a name is shown in capitals.
        /// </summary>
        public static string Upper(string name, string language) => NameLetters.Upper(name, language);
    }
}
