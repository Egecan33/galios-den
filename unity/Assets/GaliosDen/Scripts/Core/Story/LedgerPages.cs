using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Story
{
    /// <summary>What a family has done, as far as the ledger's pages ask. All of it only ever grows.</summary>
    public sealed class LedgerFacts
    {
        public int Descents { get; set; }

        public int Fallen { get; set; }

        public int Escapes { get; set; }

        public int Weddings { get; set; }

        public int LaidToRest { get; set; }

        public int DeepestFloor { get; set; }

        public int GoldBanked { get; set; }

        /// <summary>Times this house has beaten Gabalio, and the Hexmother.</summary>
        public int GalioBeaten { get; set; }

        public int HexmotherBeaten { get; set; }

        public HashSet<BossId> Met { get; } = new HashSet<BossId>();

        public HashSet<BossId> Beaten { get; } = new HashSet<BossId>();

        /// <summary>Other pages already found.</summary>
        public int PagesFound { get; set; }

        public static LedgerFacts Of(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var facts = new LedgerFacts
            {
                Escapes = family.Stats.Escapes,
                DeepestFloor = family.Stats.DeepestFloor,
                GoldBanked = family.Stats.GoldBanked,
                PagesFound = family.Story.Pages.Count,
            };

            foreach (var person in family.Bloodline.All)
            {
                if (StoryFacts.WentDown(person)) facts.Descents += Math.Max(1, person.Descents);
                if (person.Fate == HeirFate.Fell) facts.Fallen++;
                if (person.IsLaidToRest) facts.LaidToRest++;
                // The founder's own wedding is older than the house.
                if (person.IsBlood && person.WedYear > FamilyTuning.FoundingYear) facts.Weddings++;
                foreach (var boss in person.BossesDefeated)
                {
                    if (boss == BossId.Galio) facts.GalioBeaten++;
                    if (boss == BossId.Hexmother) facts.HexmotherBeaten++;
                }
            }

            foreach (var boss in BossCatalog.All)
            {
                if (family.Stats.HasBeaten(boss.Id)) facts.Beaten.Add(boss.Id);
                if (family.Codex.HasMet(boss.EnemyId)) facts.Met.Add(boss.Id);
            }

            return facts;
        }
    }

    /// <summary>A page torn from the Hexmother's ledger.</summary>
    public sealed class LedgerPage
    {
        private readonly Func<LedgerFacts, bool> _due;

        internal LedgerPage(int number, string title, string hint, string text, Func<LedgerFacts, bool> due)
        {
            Number = number;
            Title = title;
            Hint = hint;
            Text = text;
            _due = due;
        }

        /// <summary>Its place in the ledger, from 1.</summary>
        public int Number { get; }

        public string Title { get; }

        /// <summary>What the gap on the shelf says: when the page turns up.</summary>
        public string Hint { get; }

        /// <summary>Her words, two to four sentences.</summary>
        public string Text { get; }

        /// <summary>What every page's Codex key begins with.</summary>
        public const string KeyPrefix = "ledger:";

        /// <summary>"ledger:07": the Codex's key.</summary>
        public string Key => KeyPrefix + Number.ToString("00", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>"ledger.07": the id of its recording, like every spoken line's.</summary>
        public string VoiceId => Key.Replace(':', '.');

        public bool IsDue(LedgerFacts facts) => _due(facts);

        public override string ToString() => Key;
    }

    /// <summary>
    /// The twenty-four pages, in the ledger's order. One is found at the end of
    /// a descent, the earliest that is due; what else is due waits for the next
    /// ones. The late pages change what the early ones said: who she counts,
    /// why she laughs, who the boy at the gate is, and who left the pages on
    /// the stairs.
    /// </summary>
    public static class LedgerPages
    {
        private static readonly LedgerPage[] Pages =
        {
            new LedgerPage(1, "The Count", "After the first descent",
                "I write down everyone who comes through the gate. Name, height, what they carried. Somebody should. If you are reading this, I already have you.",
                f => f.Descents >= 1),
            new LedgerPage(2, "Good Manners", "After the first of the house falls",
                "The den does not give people back. I asked it nicely, and then I asked it the other way. They lie down, and after a while they get up again. They are very polite. They are not well.",
                f => f.Fallen >= 1),
            new LedgerPage(3, "The One at the Gate", "After meeting the boss of floor 3",
                "The one at the gate asked me again today what he is guarding. The gate, I said. He thought about it and said that made sense.",
                f => f.Met.Contains(BossId.Galio)),
            new LedgerPage(4, "The Laugh", "After meeting the boss of floor 6",
                "The laugh took me a whole winter to learn. My own was no use, people came closer. With this one, four in ten turn round on the stairs.",
                f => f.Met.Contains(BossId.Hexmother)),
            new LedgerPage(5, "Birds", "After the first escape",
                "One went home today with full pockets and never looked back. I have no line for that, so I drew a small bird. There are eleven birds in this book. I look at them when it is late.",
                f => f.Escapes >= 1),
            new LedgerPage(6, "The Drum", "After a wedding at home",
                "There is a wedding up in the valley. You can hear the drum through the rock. I was married to that drum.",
                f => f.Weddings >= 1),
            new LedgerPage(7, "One Hand Between Them", "After meeting the boss of floor 9",
                "The ones who reach the forge do not lie down like the rest. They lean on each other. Yesterday they had one hand between them. Today they have two.",
                f => f.Met.Contains(BossId.Colossus)),
            new LedgerPage(8, "That Chin", "After five descents",
                "That is the fifth with the same chin. I measured. I went back through the old lines with a candle, and the chin is there too, every time the harvest fails.",
                f => f.Descents >= 5),
            new LedgerPage(9, "At Supper", "After beating the boss of floor 6",
                "My husband asks at supper how many came in. He never asks how many went home. I used to think he was being kind to me.",
                f => f.Beaten.Contains(BossId.Hexmother)),
            new LedgerPage(10, "With a Ruler", "After laying one of your own to rest",
                "Someone came down and put their own dead to bed. I did not know that was allowed. I have crossed out one line, very straight, with a ruler.",
                f => f.LaidToRest >= 1),
            new LedgerPage(11, "Two Boys", "After ten descents",
                "I had two boys. The little one loved doors and would stand in them all day. The big one was always hungry.",
                f => f.Descents >= 10),
            new LedgerPage(12, "The Empty Line", "After meeting the boss of floor 12",
                "The first line in this book is empty. The knight would not give me a name. No need, he said, they will remember it at home.",
                f => f.Met.Contains(BossId.ShadeKnight)),
            new LedgerPage(13, "One Evening", "After beating the boss of floor 9",
                "They came apart today, and for one evening I could count them. By morning they had found each other again. People think it is anger. I think they are cold.",
                f => f.Beaten.Contains(BossId.Colossus)),
            new LedgerPage(14, "The Gold", "After bringing home 5,000 gold in all",
                "I weigh the gold every spring. They carry it out by the sack, and it never gets any less. I asked my husband how. You do not count the cheese in a trap, he said.",
                f => f.GoldBanked >= 5000),
            new LedgerPage(15, "A Chair at Court", "After beating the boss of floor 12",
                "The knight was offered a chair at court. He asked what it cost. Nothing, said my husband, you only have to stay. He has been teaching the dark to fence ever since.",
                f => f.Beaten.Contains(BossId.ShadeKnight)),
            new LedgerPage(16, "Bread", "After meeting the boss of floor 15",
                "The night he sent our eldest away I packed bread for him. My husband took it out again. A boy who has eaten, he said, does not come back.",
                f => f.Met.Contains(BossId.FirstKeeper)),
            new LedgerPage(17, "What It Is For", "After twenty descents",
                "I asked him what the den is for. He said he is waiting to see who can get all the way in. And then, I said. He put his arm round me. He is a very warm man.",
                f => f.Descents >= 20),
            new LedgerPage(18, "Soon", "After beating the boss of floor 3 five times",
                "Every winter the one at the gate asks me when he will be called inside. Soon, I say. He goes back and polishes the key. I have been saying soon since before the valley had a road.",
                f => f.GalioBeaten >= 5),
            new LedgerPage(19, "Ours", "After beating the boss of floor 15",
                "It is our chin. My husband has it, and our eldest had it. I have been writing down my own grandchildren, and asking them how they spell their names.",
                f => f.Beaten.Contains(BossId.FirstKeeper)),
            new LedgerPage(20, "Louder", "After beating the boss of floor 6 three times and the boss of floor 15 once",
                "I laugh louder now. It is all I have to give them. Four in ten turn round. I would like it to be five.",
                f => f.HexmotherBeaten >= 3 && f.Beaten.Contains(BossId.FirstKeeper)),
            new LedgerPage(21, "The Chair", "After reaching floor 18",
                "Whoever beats my husband may have his chair. He says it the way you offer a child a sweet. I have sat beside that chair for a long time. I have never seen anyone get up from it.",
                f => f.DeepestFloor >= 18),
            new LedgerPage(22, "Red Eyes", "After meeting what wakes past floor 15",
                "The lantern went out, and the one at the gate came all the way down to ask me who the house had been for. I did not laugh. He went back up with his eyes red.",
                f => f.Met.Contains(BossId.UltimateGalio)),
            new LedgerPage(23, "The Stairs", "After beating what wakes past floor 15",
                "He gave the key away. My little one would have done the same. I tore these pages out myself, you know. I left them on the stairs, one at a time, where you would step.",
                f => f.Beaten.Contains(BossId.UltimateGalio)),
            new LedgerPage(24, "For You", "After every other page is found",
                "This page is yours, so I have left it nearly empty. Write your name, or draw a bird. I would like the bird.",
                f => f.PagesFound >= 23),
        };

        public static IReadOnlyList<LedgerPage> All => Pages;

        public static int Count => Pages.Length;

        /// <summary>The page with this number, or null.</summary>
        public static LedgerPage Find(int number) => number >= 1 && number <= Pages.Length ? Pages[number - 1] : null;

        /// <summary>The page behind a Codex key ("ledger:07"), or null.</summary>
        public static LedgerPage WithKey(string key)
        {
            foreach (var page in Pages)
                if (page.Key == key) return page;
            return null;
        }

        /// <summary>The earliest page that is due and not found yet, or null.</summary>
        public static LedgerPage Next(LedgerFacts facts, StoryBook book)
        {
            foreach (var page in Pages)
            {
                if (!book.HasPage(page.Number) && page.IsDue(facts)) return page;
            }

            return null;
        }
    }
}
