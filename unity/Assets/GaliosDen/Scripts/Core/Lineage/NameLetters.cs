using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// The letters a name may be written with, and how names are upper-cased
    /// and folded to plain ASCII.
    /// <para>
    /// Names are shown in every game font: Cinzel (cards, banners), IM Fell
    /// English and its italic (the Hall's house line, stories) and Inter in
    /// three weights (kickers, labels, lists). <see cref="Drawn"/> is what all
    /// six draw, read from their cmap tables; the glyph tests read the TTF
    /// files again and fail if a font ever loses one of these letters.
    /// </para>
    /// </summary>
    public static class NameLetters
    {
        /// <summary>
        /// Letters beyond A to Z that every game font draws. Each has its
        /// capital and its small form here, except ß: the fonts have no capital
        /// sharp s, so <see cref="Upper(string, string)"/> writes it "SS".
        /// </summary>
        public const string Drawn =
            "ÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖØÙÚÛÜÝÞßàáâãäåæçèéêëìíîïðñòóôõöøùúûüýþÿ" +
            "ĀāĂăĄąĆćČčĎďĐđĒēĖėĘęĚěĞğĢģĪīĮįİıĶķĹĺĻļĽľŁłŃńŅņŇňŌōŐőŒœŔŕŖŗŘřŚśŞşŠšŢţŤťŪūŮůŰűŲųŴŵŶŷŸŹźŻżŽž" +
            "ȘșȚțẀẁẂẃẄẅỲỳ";

        // A letter with a mark, and the plain letter it folds to (same position in both strings).
        private const string Marked =
            "ÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖØÙÚÛÜÝàáâãäåçèéêëìíîïðñòóôõöøùúûüýÿĀāĂ" +
            "ăĄąĆćĈĉĊċČčĎďĐđĒēĔĕĖėĘęĚěĜĝĞğĠġĢģĤĥĦħĨĩĪīĬĭĮįİıĴĵĶķĸĹĺĻļĽľĿŀ" +
            "ŁłŃńŅņŇňŉŊŋŌōŎŏŐőŔŕŖŗŘřŚśŜŝŞşŠšŢţŤťŦŧŨũŪūŬŭŮůŰűŲųŴŵŶŷŸŹźŻżŽž" +
            "ſƠơƯưǍǎǏǐǑǒǓǔǕǖǗǘǙǚǛǜǞǟǠǡǦǧǨǩǪǫǬǭǰǴǵǸǹǺǻȀȁȂȃȄȅȆȇȈȉȊȋȌȍȎȏȐȑȒȓ" +
            "ȔȕȖȗȘșȚțȞȟȦȧȨȩȪȫȬȭȮȯȰȱȲȳḀḁḂḃḄḅḆḇḈḉḊḋḌḍḎḏḐḑḒḓḔḕḖḗḘḙḚḛḜḝḞḟḠḡḢḣ" +
            "ḤḥḦḧḨḩḪḫḬḭḮḯḰḱḲḳḴḵḶḷḸḹḺḻḼḽḾḿṀṁṂṃṄṅṆṇṈṉṊṋṌṍṎṏṐṑṒṓṔṕṖṗṘṙṚṛṜṝṞṟ" +
            "ṠṡṢṣṤṥṦṧṨṩṪṫṬṭṮṯṰṱṲṳṴṵṶṷṸṹṺṻṼṽṾṿẀẁẂẃẄẅẆẇẈẉẊẋẌẍẎẏẐẑẒẓẔẕẖẗẘẙẠạ" +
            "ẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờ" +
            "ỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        private const string Plain =
            "AAAAAACEEEEIIIIDNOOOOOOUUUUYaaaaaaceeeeiiiidnoooooouuuuyyAaA" +
            "aAaCcCcCcCcDdDdEeEeEeEeEeGgGgGgGgHhHhIiIiIiIiIiJjKkkLlLlLlLl" +
            "LlNnNnNnnNnOoOoOoRrRrRrSsSsSsSsTtTtTtUuUuUuUuUuUuWwYyYZzZzZz" +
            "sOoUuAaIiOoUuUuUuUuUuAaAaGgKkOoOojGgNnAaAaAaEeEeIiIiOoOoRrRr" +
            "UuUuSsTtHhAaEeOoOoOoOoYyAaBbBbBbCcDdDdDdDdDdEeEeEeEeEeFfGgHh" +
            "HhHhHhHhIiIiKkKkKkLlLlLlLlMmMmMmNnNnNnNnOoOoOoOoPpPpRrRrRrRr" +
            "SsSsSsSsSsTtTtTtTtUuUuUuUuUuVvVvWwWwWwWwWwXxXxYyZzZzZzhtwyAa" +
            "AaAaAaAaAaAaAaAaAaAaAaEeEeEeEeEeEeEeEeIiIiOoOoOoOoOoOoOoOoOo" +
            "OoOoOoUuUuUuUuUuUuUuYyYyYyYy";

        // Letters only Turkish (and its sister languages) writes: a name that has one is cased the Turkish way.
        private const string TurkishOnly = "ıİğĞşŞ";

        private static readonly HashSet<char> DrawnSet = new HashSet<char>(Drawn);
        private static readonly Dictionary<char, char> PlainOf = BuildPlain();

        /// <summary>A to Z in either case, or one of <see cref="Drawn"/>.</summary>
        public static bool IsDrawn(char c) => IsAscii(c) || DrawnSet.Contains(c);

        /// <summary>
        /// The plain ASCII spelling of a letter ("ğ" gives "g", "ß" gives
        /// "ss", "Æ" gives "AE"). False for anything that is not a Latin
        /// letter (a digit, a Cyrillic letter, a symbol).
        /// </summary>
        public static bool TryFold(char c, out string plain)
        {
            if (IsAscii(c))
            {
                plain = c.ToString();
                return true;
            }

            switch (c)
            {
                case 'ß': plain = "ss"; return true;
                case 'ẞ': plain = "SS"; return true;
                case 'Æ': plain = "AE"; return true;
                case 'æ': plain = "ae"; return true;
                case 'Œ': plain = "OE"; return true;
                case 'œ': plain = "oe"; return true;
                case 'Þ': plain = "Th"; return true;
                case 'þ': plain = "th"; return true;
                case 'Ĳ': plain = "IJ"; return true;
                case 'ĳ': plain = "ij"; return true;
            }

            if (PlainOf.TryGetValue(c, out char letter))
            {
                plain = letter.ToString();
                return true;
            }

            plain = null;
            return false;
        }

        /// <summary>
        /// The text with every marked Latin letter written plain ("Rüzgar"
        /// gives "Ruzgar", "Weißdorn" gives "Weissdorn"). Other characters
        /// stay as they are.
        /// </summary>
        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            StringBuilder folded = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (IsAscii(c) || !TryFold(c, out string plain))
                {
                    folded?.Append(c);
                    continue;
                }

                if (folded == null) folded = new StringBuilder(text, 0, i, text.Length + 4);
                folded.Append(plain);
            }

            return folded == null ? text : folded.ToString();
        }

        /// <summary>
        /// A name in capitals, for banners and kickers. "ß" becomes "SS"
        /// (the display fonts have no capital sharp s). In Turkish, and for
        /// any name that carries a Turkish-only letter, "i" becomes "İ" and
        /// "ı" becomes "I", so "İnci" reads "İNCİ" and "Yıldız" "YILDIZ".
        /// </summary>
        public static string Upper(string text, string language)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            bool turkish = WritesTurkish(text, language);
            var upper = new StringBuilder(text.Length + 2);
            foreach (char c in text)
            {
                if (c == 'ß') upper.Append("SS");
                else upper.Append(Upper(c, turkish));
            }

            return upper.ToString();
        }

        /// <summary>One letter in capitals; "ß" stays (see <see cref="Upper(string, string)"/> for whole names).</summary>
        public static char Upper(char c, bool turkish)
        {
            // The dotless i is spelled out: runtimes disagree on its invariant capital.
            if (c == 'ı') return 'I';
            if (c == 'i') return turkish ? 'İ' : 'I';
            return char.ToUpperInvariant(c);
        }

        /// <summary>True when <paramref name="language"/> is Turkish or the text has a letter only Turkish writes.</summary>
        public static bool WritesTurkish(string text, string language)
        {
            if (Languages.Normalize(language) == Languages.Turkish) return true;
            if (text == null) return false;
            foreach (char c in text)
            {
                if (TurkishOnly.IndexOf(c) >= 0) return true;
            }

            return false;
        }

        /// <summary>The same name whatever its marks and capitals: "Ruzgar" and "Rüzgar", "INES" and "Inès".</summary>
        public static bool Same(string a, string b) =>
            string.Equals(Fold(a), Fold(b), System.StringComparison.OrdinalIgnoreCase);

        private static bool IsAscii(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

        private static Dictionary<char, char> BuildPlain()
        {
            var map = new Dictionary<char, char>(Marked.Length);
            for (int i = 0; i < Marked.Length && i < Plain.Length; i++) map[Marked[i]] = Plain[i];
            return map;
        }
    }
}
