using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace GaliosDen.Core.Meta
{
    /// <summary>What is wrong with a backup code.</summary>
    public enum BackupProblem
    {
        None,

        /// <summary>The text holds no code of this game.</summary>
        NotACode,

        /// <summary>The end is missing.</summary>
        Cut,

        /// <summary>It is long enough, but not what was written.</summary>
        Changed,

        /// <summary>Written by a later version of the game.</summary>
        Newer,

        /// <summary>The code is whole, but its house cannot be read.</summary>
        Unreadable,

        /// <summary>A developer house brought to a player's game, or the other way round.</summary>
        OtherSlot,
    }

    /// <summary>What <see cref="BackupCode.Read"/> found: the text that was written, or the problem.</summary>
    public readonly struct BackupRead
    {
        internal BackupRead(BackupProblem problem, string text, string slot)
        {
            Problem = problem;
            Text = text;
            Slot = slot ?? string.Empty;
        }

        public BackupProblem Problem { get; }

        /// <summary>The save as it was written; null with any problem.</summary>
        public string Text { get; }

        /// <summary>The save slot the code was written from (<see cref="BackupCode.SlotName"/>); empty for a player's own house.</summary>
        public string Slot { get; }
    }

    /// <summary>
    /// The text a whole house travels in, from one browser, phone or computer
    /// to another: <c>GABALIO1-house-length-checksum-letters</c>. The letters
    /// are the save, compressed (deflate) and written in base 64. The length
    /// comes first so a code that lost its end is told from one that was
    /// changed. Spaces, line breaks and words around the code are ignored: a
    /// message may wrap it and a file may carry a line above it. It uses no
    /// sign a chat app takes for formatting or for a web address.
    /// </summary>
    public static class BackupCode
    {
        /// <summary>The layout of the code itself; the save inside has its own version.</summary>
        public const int Version = 1;

        /// <summary>How every code begins.</summary>
        public const string Mark = "GABALIO";

        private const string PlayersSlot = "house";

        /// <summary>No house comes near this many letters: a code that unpacks to more is not one of ours.</summary>
        private const int LongestText = 32 * 1024 * 1024;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>The code for <paramref name="text"/> (a save's JSON). <paramref name="slot"/> names a save slot other than the player's own.</summary>
        public static string Write(string text, string slot = null)
        {
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("There is nothing to write.", nameof(text));
            byte[] packed;
            using (var output = new MemoryStream())
            {
                using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, true))
                {
                    byte[] bytes = Utf8.GetBytes(text);
                    deflate.Write(bytes, 0, bytes.Length);
                }

                packed = output.ToArray();
            }

            string name = SlotName(slot);
            if (name.Length == 0) name = PlayersSlot;
            string letters = Convert.ToBase64String(packed).TrimEnd('=');
            return Mark + Version + "-" + name + "-" + letters.Length + "-" + Checksum(name, letters) + "-" + letters;
        }

        /// <summary>A slot's name as a code carries it: small letters and digits only, empty for the player's own.</summary>
        public static string SlotName(string slot)
        {
            var name = new StringBuilder();
            foreach (char c in slot ?? string.Empty)
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) name.Append(c);
                else if (c >= 'A' && c <= 'Z') name.Append((char)(c + 32));
            }

            return name.ToString();
        }

        /// <summary>Reads the first code in <paramref name="text"/>.</summary>
        public static BackupRead Read(string text)
        {
            string bare = WithoutSpaces(text);
            int at = -1;
            do
            {
                at = bare.IndexOf(Mark, at + 1, StringComparison.Ordinal);
            }
            while (at >= 0 && !(at + Mark.Length < bare.Length && IsDigit(bare[at + Mark.Length])));

            if (at < 0) return Problem(BackupProblem.NotACode);
            int next = at + Mark.Length;
            if (!Number(bare, ref next, out int version)) return Problem(BackupProblem.Cut);
            if (version > Version) return Problem(BackupProblem.Newer);

            int slotEnd = bare.IndexOf('-', next);
            if (slotEnd < 0) return Problem(BackupProblem.Cut);
            string name = bare.Substring(next, slotEnd - next);
            next = slotEnd + 1;
            if (!Number(bare, ref next, out int length)) return Problem(next >= bare.Length ? BackupProblem.Cut : BackupProblem.Changed);
            int sumEnd = next + 8;
            if (bare.Length <= sumEnd) return Problem(BackupProblem.Cut);
            if (bare[sumEnd] != '-') return Problem(BackupProblem.Changed);
            string sum = bare.Substring(next, 8);
            next = sumEnd + 1;
            if (bare.Length - next < length) return Problem(BackupProblem.Cut);
            string letters = bare.Substring(next, length);
            if (version != Version || !string.Equals(sum, Checksum(name, letters), StringComparison.Ordinal)) return Problem(BackupProblem.Changed);

            try
            {
                string whole = Unpack(Convert.FromBase64String(letters.PadRight((letters.Length + 3) / 4 * 4, '=')));
                return whole == null ? Problem(BackupProblem.Changed) : new BackupRead(BackupProblem.None, whole, name == PlayersSlot ? string.Empty : name);
            }
            catch (Exception e) when (e is FormatException || e is InvalidDataException || e is ArgumentException || e is IOException)
            {
                return Problem(BackupProblem.Changed);
            }
        }

        /// <summary>The one sentence a player reads about <paramref name="problem"/>; null for none.</summary>
        public static string Sentence(BackupProblem problem)
        {
            switch (problem)
            {
                case BackupProblem.None: return null;
                case BackupProblem.NotACode: return "There is no house code in this text.";
                case BackupProblem.Cut: return "The end of this code is missing. Copy all of it and try again.";
                case BackupProblem.Changed: return "Some letters of this code were changed on the way. Copy it again.";
                case BackupProblem.Newer: return "This code is from a newer version of the game. Update this one first.";
                case BackupProblem.OtherSlot: return "Developer houses and players' houses do not mix.";
                default: return "The house in this code cannot be read.";
            }
        }

        private static BackupRead Problem(BackupProblem problem) => new BackupRead(problem, null, null);

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        /// <summary>Reads digits and the '-' after them; false when there is no whole number there.</summary>
        private static bool Number(string text, ref int at, out int value)
        {
            value = 0;
            int from = at;
            while (at < text.Length && IsDigit(text[at]) && at - from < 9) value = value * 10 + (text[at++] - '0');
            if (at == from || at >= text.Length || text[at] != '-') return false;
            at++;
            return true;
        }

        /// <summary>The text without the spaces, line breaks and invisible marks a message or an editor adds.</summary>
        private static string WithoutSpaces(string text)
        {
            var bare = new StringBuilder((text ?? string.Empty).Length);
            foreach (char c in text ?? string.Empty)
            {
                if (char.IsWhiteSpace(c) || c == '\u00AD' || (c >= '\u200B' && c <= '\u200F') || c == '\u2060' || c == '\uFEFF') continue;
                bare.Append(c);
            }

            return bare.ToString();
        }

        private static string Unpack(byte[] packed)
        {
            using (var deflate = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                var buffer = new byte[16 * 1024];
                int read;
                while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    if (output.Length > LongestText) return null;
                }

                return output.Length == 0 ? null : Utf8.GetString(output.ToArray());
            }
        }

        /// <summary>CRC-32 of the slot's name and the letters, as eight hex digits.</summary>
        private static string Checksum(string name, string letters)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (char c in name) crc = Step(crc, c);
            foreach (char c in letters) crc = Step(crc, c);
            return (~crc).ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static uint Step(uint crc, char c)
        {
            crc ^= (byte)c;
            for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            return crc;
        }
    }

    /// <summary>What a player knows a house by: its name, its year, the generation of its heir and its gold.</summary>
    public readonly struct HouseCard
    {
        private HouseCard(string name, int year, int generation, int gold)
        {
            Name = name;
            Year = year;
            Generation = generation;
            Gold = gold;
        }

        public string Name { get; }

        public int Year { get; }

        public int Generation { get; }

        public int Gold { get; }

        public static HouseCard Of(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            return new HouseCard(family.Bloodline.FamilyName, family.Year, family.Bloodline.Current.Generation, family.Wallet);
        }
    }
}
