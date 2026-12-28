using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaliosDen.Core.Locale;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Locale
{
    /// <summary>
    /// The language tables against the game: every player-facing string has
    /// an entry in every offered language, and every entry keeps its source's
    /// slots, tags and the game's name. Also writes the inventory and the
    /// "missing in &lt;language&gt;" reports (to $LOC_REPORT, else unity/Temp/LocReport).
    /// </summary>
    public sealed class LocReportTests
    {
        private static readonly string[] Translated = Loc.Offered.Where(c => c != Languages.English).ToArray();

        private static List<LocInventory.Item> _items;

        private static List<LocInventory.Item> Items => _items ??= LocInventory.All();

        [OneTimeSetUp]
        public void Load()
        {
            Loc.Reset();
            foreach (string code in Translated) Loc.Register(LocInventory.Table(code));
            foreach (string code in Translated)
            {
                var t = Loc.TranslatorFor(code);
                if (t != null) t.Record = false;
            }
        }

        [OneTimeTearDown]
        public void Unload() => Loc.Reset();

        [Test]
        public void The_inventory_reads_the_whole_game()
        {
            Assert.That(Items.Count(i => i.Kind == LocInventory.Kind.Catalog), Is.GreaterThan(1000), "catalog texts");
            Assert.That(Items.Count(i => i.Kind != LocInventory.Kind.Catalog), Is.GreaterThan(800), "code literals");
            Assert.That(Items.Any(i => i.Text == "SETTINGS"), "a heading from the code");
            Assert.That(Items.Any(i => i.Text == "Gatekeeper Gabalio"), "a creature from a catalog");
        }

        // Writes reports and asserts nothing; it runs the missing check three times over the whole game, which took
        // 189 s in the Unity editor once the family tree and the legacy were in (30 s a language), past the default 180 s.
        [Test, Timeout(600000)]
        public void Writes_the_inventory_and_the_missing_reports()
        {
            string dir = Environment.GetEnvironmentVariable("LOC_REPORT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(LocInventory.Root, "unity", "Temp", "LocReport");
            Directory.CreateDirectory(dir);
            var tables = Translated.Select(Loc.TableFor).Where(t => t != null).ToList();
            File.WriteAllText(Path.Combine(dir, "inventory.tsv"), LocInventory.Report(Items, tables));
            foreach (var table in tables)
            {
                var missing = LocInventory.Missing(table, Items);
                File.WriteAllLines(Path.Combine(dir, "missing-" + table.Language + ".tsv"),
                    missing.Select(m => m.Kind + "\t" + m.Source + "\t" + LocInventory.Escape(m.Text)));
            }

            TestContext.WriteLine("Reports in " + dir);
        }

        [TestCaseSource(nameof(Translated))]
        public void Every_player_facing_string_has_an_entry(string code)
        {
            var table = Loc.TableFor(code);
            Assert.That(table, Is.Not.Null, "no table for " + code);
            var missing = LocInventory.Missing(table, Items);
            Assert.That(missing, Is.Empty, missing.Count + " missing in " + code + ":\n" +
                string.Join("\n", missing.Take(60).Select(m => m.Kind + "  " + m.Source + "  " + LocInventory.Escape(m.Text))));
        }

        /// <summary>Heir.Title is put together from the first gene's or the class's epithet, so the string scan cannot see it.</summary>
        [TestCaseSource(nameof(Translated))]
        public void Every_heir_title_has_an_entry(string code)
        {
            var table = Loc.TableFor(code);
            var keys = new HashSet<string>(table.Entries.Where(e => e.Translated).Select(e => e.Key));
            var titles = Lineage.GeneCatalog.All.Select(g => "{heir} " + g.Epithet).Concat(Lineage.HeroClassCatalog.All.Select(c => "{heir} the " + c.Name));
            Assert.That(titles.Where(k => !keys.Contains(k)), Is.Empty, "titles missing in " + code);
        }

        [TestCaseSource(nameof(Translated))]
        public void Every_entry_is_translated(string code)
        {
            var table = Loc.TableFor(code);
            var empty = table.Entries.Where(e => !e.Translated).Select(e => e.Key).ToList();
            Assert.That(empty, Is.Empty, empty.Count + " untranslated or fuzzy:\n" + string.Join("\n", empty.Take(40)));
        }

        private static readonly Regex Slot = new Regex(@"\{([A-Za-z0-9_]+)(?:\|[a-z|]+)?(?:,\s*plural)?", RegexOptions.CultureInvariant);
        private static readonly Regex TagPattern = new Regex(@"<[^<>]+>", RegexOptions.CultureInvariant);

        private static IEnumerable<string> Slots(string text) => Slot.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(s => s, StringComparer.Ordinal);

        private static IEnumerable<string> Tags(string text) => TagPattern.Matches(text).Cast<Match>().Select(m => m.Value).OrderBy(s => s, StringComparer.Ordinal);

        [TestCaseSource(nameof(Translated))]
        public void Translations_keep_the_slots_and_tags_of_their_source(string code)
        {
            var bad = new List<string>();
            foreach (var e in Loc.TableFor(code).Entries.Where(e => e.Translated))
            {
                if (!Slots(e.Key).SequenceEqual(Slots(e.Text))) bad.Add("slots: " + e.Key + " => " + e.Text);
                else if (!Tags(e.Key).SequenceEqual(Tags(e.Text))) bad.Add("tags: " + e.Key + " => " + e.Text);
            }

            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(40)));
        }

        [TestCaseSource(nameof(Translated))]
        public void The_game_is_always_called_Gabalios_Den(string code)
        {
            var bad = Loc.TableFor(code).Entries
                .Where(e => e.Text.IndexOf("galio", StringComparison.OrdinalIgnoreCase) >= 0 && e.Text.IndexOf("gabalio", StringComparison.OrdinalIgnoreCase) < 0)
                .Select(e => e.Text).ToList();
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
            foreach (var e in Loc.TableFor(code).Entries.Where(e => e.Key.Contains("Gabalio's Den") && e.Translated))
                Assert.That(e.Text, Does.Contain("Gabalio's Den").Or.Contain("Gabalio’s Den").Or.Contain("GABALIO'S DEN"), "the name stays untranslated: " + e.Text);
        }

        [TestCaseSource(nameof(Translated))]
        public void No_entry_is_left_in_English(string code)
        {
            // A translation the same as its source is fine for names and numbers, not for sentences.
            var same = Loc.TableFor(code).Entries
                .Where(e => e.Translated && e.Text == e.Key && e.Key.Count(char.IsWhiteSpace) >= 3 && e.Note?.Contains("same in") != true)
                .Select(e => e.Key).ToList();
            Assert.That(same, Is.Empty, string.Join("\n", same.Take(40)));
        }
    }
}
