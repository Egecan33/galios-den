using System;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// Turkish case endings for the few places a template cannot avoid one:
    /// after a number ("3'üncü kata" is avoided by "3. kat", but "3'ten fazla"
    /// is not) or after a proper name ("Ayşe'nin"). The ending follows the
    /// last vowel the word is <em>said</em> with, so a number is read aloud
    /// first (12 → "on iki" → 12'yi, 40 → "kırk" → 40'ı). Names and numbers
    /// take an apostrophe; common nouns never come here (templates are
    /// written around them).
    /// </summary>
    public static class TurkishSuffix
    {
        /// <summary>The endings a template may ask for with <c>{slot|gen}</c> and the like.</summary>
        public enum Case
        {
            /// <summary>-ın/-in/-un/-ün (-nın after a vowel): Ayşe'nin, 3'ün.</summary>
            Genitive,

            /// <summary>-ı/-i/-u/-ü (-yı after a vowel): Ayşe'yi, 5'i.</summary>
            Accusative,

            /// <summary>-a/-e (-ya after a vowel): Ayşe'ye, 3'e.</summary>
            Dative,

            /// <summary>-da/-de, -ta/-te after a voiceless consonant: Ayşe'de, 3'te.</summary>
            Locative,

            /// <summary>-dan/-den, -tan/-ten: Ayşe'den, 4'ten.</summary>
            Ablative,

            /// <summary>-la/-le (-yla after a vowel): Ayşe'yle, 3'le.</summary>
            Instrumental,
        }

        /// <summary>The case named in a template ("gen", "acc", "dat", "loc", "abl", "ins").</summary>
        public static bool TryParse(string name, out Case result)
        {
            switch (name)
            {
                case "gen": result = Case.Genitive; return true;
                case "acc": result = Case.Accusative; return true;
                case "dat": result = Case.Dative; return true;
                case "loc": result = Case.Locative; return true;
                case "abl": result = Case.Ablative; return true;
                case "ins": result = Case.Instrumental; return true;
                default: result = Case.Genitive; return false;
            }
        }

        /// <summary><paramref name="word"/> (a number or a proper name) with an apostrophe and the ending.</summary>
        public static string Attach(string word, Case kind)
        {
            if (string.IsNullOrEmpty(word)) return word;
            return word + "'" + Ending(Spoken(word), kind);
        }

        /// <summary>The ending alone, for a word as it is spoken.</summary>
        public static string Ending(string spoken, Case kind)
        {
            char vowel = LastVowel(spoken);
            bool back = "aıou".IndexOf(vowel) >= 0;
            bool round = "ouöü".IndexOf(vowel) >= 0;
            char last = spoken.Length > 0 ? char.ToLowerInvariant(spoken[spoken.Length - 1]) : 'a';
            bool endsInVowel = IsVowel(last);
            bool voiceless = "fstkçşhp".IndexOf(last) >= 0;
            char a = back ? 'a' : 'e';
            char i = back ? (round ? 'u' : 'ı') : (round ? 'ü' : 'i');
            switch (kind)
            {
                case Case.Genitive: return (endsInVowel ? "n" : string.Empty) + i + "n";
                case Case.Accusative: return (endsInVowel ? "y" : string.Empty) + i;
                case Case.Dative: return (endsInVowel ? "y" : string.Empty) + a;
                case Case.Locative: return (voiceless ? "t" : "d") + a;
                case Case.Ablative: return (voiceless ? "t" : "d") + a + "n";
                case Case.Instrumental: return (endsInVowel ? "y" : string.Empty) + "l" + a;
                default: return string.Empty;
            }
        }

        /// <summary>How the word is said: a number in words, a name in Turkish lower case.</summary>
        public static string Spoken(string word)
        {
            string digits = word.Replace(".", string.Empty).Replace(",", string.Empty);
            if (digits.Length > 0 && long.TryParse(digits, out long n)) return NumberWord(n);
            return LangRules.Lower(word, Languages.Turkish);
        }

        private static readonly string[] Ones = { "sıfır", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz" };
        private static readonly string[] Tens = { "", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan" };

        /// <summary>The last word a number is read with: 12 → "iki", 40 → "kırk", 300 → "yüz", 2000 → "bin".</summary>
        public static string NumberWord(long n)
        {
            n = Math.Abs(n);
            if (n == 0) return Ones[0];
            if (n % 10 != 0) return Ones[n % 10];
            if (n % 100 != 0) return Tens[(n / 10) % 10];
            if (n % 1000 != 0) return "yüz";
            if (n % 1000000 != 0) return "bin";
            if (n % 1000000000 != 0) return "milyon";
            return "milyar";
        }

        private static bool IsVowel(char c) => "aeıioöuü".IndexOf(c) >= 0;

        private static char LastVowel(string word)
        {
            for (int k = word.Length - 1; k >= 0; k--)
            {
                char c = char.ToLowerInvariant(word[k]);
                if (c == 'I') c = 'ı';
                if (IsVowel(c)) return c;
                if (c == 'â') return 'a';
                if (c == 'û') return 'u';
                if (c == 'î') return 'i';
            }

            return 'e';
        }
    }
}
