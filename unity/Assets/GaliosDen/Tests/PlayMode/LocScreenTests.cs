using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The languages on the real screens: every letter of every table drawn
    /// by the game's own faces, a switch that redraws the Hall, an open sheet
    /// and a fight at once, Word-Blind over translated words, and a family
    /// saved in one language read in another.
    /// </summary>
    public sealed class LocScreenTests
    {
        private static readonly string[] Translated = { Languages.Turkish, Languages.German, Languages.Spanish, Languages.Italian, Languages.Portuguese, Languages.French };

        [TearDown]
        public void TearDown()
        {
            if (Loc.Pinned == null) Loc.Use(Languages.English);
            UiHarness.Teardown();
        }

        [TestCase("Nur 25 % Gold", "Nur 25\u00A0% Gold")]
        [TestCase("+15 % und <color=#fff>30</color> %", "+15\u00A0% und <color=#fff>30</color>\u00A0%")]
        [TestCase("ein % allein", "ein % allein")]
        [TestCase("% vorn", "% vorn")]
        public void A_percent_sign_stays_on_the_line_of_its_number(string text, string shown) =>
            Assert.That(TextPipe.PercentTogether(text), Is.EqualTo(shown));

        [TestCase("Yenildi. 4. kattan 356 altın", "Yenildi. 4.\u00A0kattan 356 altın")]
        [TestCase("Im 12. Stock, danach", "Im 12.\u00A0Stock, danach")]
        [TestCase("Bitti. Sonra", "Bitti. Sonra")]
        [TestCase(". 4", ". 4")]
        public void An_ordinal_stays_on_the_line_of_its_word(string text, string shown) =>
            Assert.That(TextPipe.OrdinalTogether(text), Is.EqualTo(shown));

        [TestCase("Kötü bir vuruş bütün aralığını epeyce daraltır.", "Kötü bir vuruş bütün aralığını epeyce\u00A0daraltır.")]
        [TestCase("Halkayı izle ve tam dolduğunda dokun: o an iner.", "Halkayı izle ve tam dolduğunda dokun: o\u00A0an\u00A0iner.")]
        [TestCase("Kısa bir satır\nKötü bir vuruş bütün aralığını epeyce daraltır.", "Kısa bir satır\nKötü bir vuruş bütün aralığını epeyce\u00A0daraltır.")]
        [TestCase("Unvorhersehbarkeitstheorie Schwierigkeitsgradanpassung", "Unvorhersehbarkeitstheorie Schwierigkeitsgradanpassung")]
        [TestCase("Kurz und gut", "Kurz und gut")]
        [TestCase("", "")]
        public void The_last_words_of_a_paragraph_stay_together(string text, string shown) =>
            Assert.That(TextPipe.TieLastWords(text), Is.EqualTo(shown));

        [UnityTest]
        public IEnumerator The_game_fonts_draw_every_letter_of_every_table()
        {
            yield return Boot();
            var type = UiHarness.Context.Ui.Type;
            Assert.That(type.HasFamilies, Is.True, "the type families did not load");
            var problems = new List<string>();
            foreach (string code in Translated)
            {
                var asset = Resources.Load<TextAsset>("Loc/" + code);
                Assert.That(asset, Is.Not.Null, "no table for " + code);
                var table = LocTable.Parse(code, asset.text);
                var letters = new HashSet<char>();
                foreach (var entry in table.Entries)
                {
                    foreach (char ch in entry.Text + LangRules.Upper(entry.Text, code))
                    {
                        // A soft hyphen is a place to break, drawn only when the line breaks there.
                        if (ch == '­' || char.IsControl(ch) || char.IsWhiteSpace(ch)) continue;
                        letters.Add(ch);
                    }
                }

                foreach (char ch in letters.OrderBy(ch => ch))
                {
                    string missing = type.Missing(ch.ToString());
                    if (missing != null) problems.Add(code + ": " + missing + " (U+" + ((int)ch).ToString("X4") + ")");
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator Every_item_name_fits_its_card_in_every_language()
        {
            if (Loc.Pinned != null) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return Boot();
            var c = UiHarness.Context;
            var card = GearCard.Create(c.Ui, c.Hall.transform, "Probe", new Vector2(0.5f, 0.5f), Vector2.zero, null);
            var name = card.transform.Find("Name").GetComponent<TMP_Text>();
            var wrong = new List<string>();
            foreach (string code in Translated.Concat(new[] { Languages.English }))
            {
                c.Progression.Language = code;
                yield return null;
                foreach (var info in GearCatalog.All)
                {
                    card.Show(new GearItem(info, GearRarity.Rare));
                    name.ForceMeshUpdate(true, true);
                    var shown = name.textInfo;
                    string text = new string(shown.characterInfo.Take(shown.characterCount).Select(ch => ch.character).ToArray());
                    if (name.isTextTruncated || name.isTextOverflowing) wrong.Add(code + ": \"" + text + "\" is cut");
                    for (int i = 0; i + 1 < shown.lineCount; i++)
                    {
                        char last = text[shown.lineInfo[i].lastCharacterIndex];
                        if (!char.IsWhiteSpace(last) && last != '-' && last != '\u00AD') wrong.Add(code + ": \"" + text + "\" breaks inside a word");
                    }
                }
            }

            c.Progression.Language = Languages.English;
            Object.Destroy(card.gameObject);
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator Choosing_a_language_redraws_the_hall_and_the_open_sheets_at_once()
        {
            if (Loc.Pinned != null) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return Boot();
            var c = UiHarness.Context;
            var hall = UiHarness.Find("Hall").transform;
            Assert.That(Translated.Count(code => Loc.HasTable(code)), Is.EqualTo(Loc.Offered.Length - 1), "every offered language has its table");
            var wrong = new List<string>();

            // English first: each Hall label shows what it holds.
            Assert.That(Mismatches(hall), Is.Empty);

            c.Settings.Show(true, false);
            yield return null;
            c.Settings.OpenLanguages();
            yield return null;
            Assert.That(c.Settings.Languages.Open, Is.True);
            foreach (string code in Translated.Concat(new[] { Languages.English }))
            {
                c.Settings.Languages.Choose(code);
                yield return null;
                yield return null;
                Assert.That(c.Progression.Language, Is.EqualTo(code), "the choice is the family's saved language");
                Assert.That(Loc.Language, Is.EqualTo(code));
                var root = c.Settings.transform.root;
                wrong.AddRange(Mismatches(root).Select(m => code + " " + m));
                if (code != Languages.English)
                {
                    Assert.That(Translations(hall), Is.GreaterThan(5), code + ": the Hall reads in the new language");
                    Assert.That(Translations(c.Settings.transform), Is.GreaterThan(3), code + ": the open Settings sheet reads in the new language");
                }

                if (!c.Settings.Languages.Open) c.Settings.OpenLanguages();
            }

            c.Settings.Languages.Close();
            c.Settings.Close();
            Assert.That(wrong, Is.Empty, "every label redrawn in each new language");
        }

        [UnityTest]
        public IEnumerator Switching_in_a_fight_redraws_the_hud_and_its_prompts()
        {
            if (Loc.Pinned != null) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return Boot();
            var c = UiHarness.Context;
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current.ScreenName != "Playing") yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Playing"));
            yield return UiHarness.Wait(1.5f);

            c.Progression.Language = Languages.Turkish;
            yield return null;
            yield return null;
            var hud = c.Hud.transform;
            Assert.That(Mismatches(hud), Is.Empty);
            var floor = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.text.StartsWith("FLOOR "));
            Assert.That(floor, Is.Not.Null, "the floor line");
            Assert.That(WordScramble.Shown(floor), Does.Contain("KAT"), "the floor line reads in Turkish");

            c.Progression.Language = Languages.Spanish;
            yield return null;
            yield return null;
            Assert.That(Mismatches(hud), Is.Empty);
            Assert.That(WordScramble.Shown(floor), Is.Not.EqualTo(floor.text));
        }

        [UnityTest]
        public IEnumerator A_word_blind_heir_reads_translated_words_as_gibberish_and_numbers_stay()
        {
            if (Loc.Pinned != null && Loc.Pinned != Languages.Turkish) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            c.Progression.Language = Languages.Turkish;
            const string choice = "Clear 15 floors with the week's class";
            var label = c.Ui.Type.Text(c.Hall.transform, "Probe", choice, TextStyle.Body, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 200f));
            yield return null;
            string turkish = WordScramble.Shown(label);
            Assert.That(turkish, Is.Not.EqualTo(choice), "the sentence is translated");
            Assert.That(turkish, Is.EqualTo(TextPipe.On(label).Shown(choice)));

            senses.Set(new[] { GeneId.WordBlind }, false);
            float until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until && !senses.Settled) yield return null;
            yield return null;
            yield return null;
            string shown = WordScramble.Shown(label);
            Assert.That(label.text, Is.EqualTo(choice), "what the label holds is untouched");
            Assert.That(shown, Is.Not.EqualTo(turkish), "the heir cannot read the Turkish either");
            Assert.That(shown.Length, Is.EqualTo(turkish.Length), "letters are swapped, not added");
            Assert.That(shown, Does.Contain("15"), "numbers stay true");
            for (int i = 0; i < turkish.Length; i++)
            {
                bool known = shown[i] == turkish[i] || WordScramble.Letters.IndexOf(shown[i]) >= 0;
                Assert.That(known, Is.True, "unexpected character at " + i + " of \"" + shown + "\"");
            }
            senses.Clear();
        }

        [UnityTest]
        public IEnumerator A_family_saved_in_one_language_reads_in_another()
        {
            if (Loc.Pinned != null) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Language = Languages.Turkish;
                UiHarness.SeedHistory(family, 4, false);
            });
            yield return UiHarness.Wait(0.6f);
            var c = UiHarness.Context;
            Assert.That(Loc.Language, Is.EqualTo(Languages.Turkish), "the saved language is used at start");

            // What the save keeps is the English source, which the Turkish table reads as English.
            var lines = c.Progression.Bloodline.Chronicle.Concat(c.Progression.Bloodline.History).Select(e => e.Text).ToList();
            Assert.That(lines, Is.Not.Empty);
            var turkish = Loc.TranslatorFor(Languages.Turkish);
            foreach (string line in lines) Assert.That(turkish.Translate(line), Is.Not.EqualTo(line), "saved in English: " + line);

            // Read in German, the same lines come out German, and none falls back to English whole.
            c.Progression.Language = Languages.German;
            var english = new List<string>();
            foreach (string line in lines)
            {
                string german = Loc.Translate(line);
                if (german == line) english.Add(line);
            }

            Assert.That(english, Is.Empty, "lines left in English: " + string.Join(" | ", english));
            c.Progression.Language = Languages.English;
        }

        [UnityTest]
        public IEnumerator A_longer_word_in_another_language_stays_on_the_screen()
        {
            if (Loc.Pinned != null) Assert.Ignore("the run is pinned to " + Loc.Pinned);
            yield return Boot();
            var c = UiHarness.Context;
            c.Progression.Language = Languages.German;
            yield return null;
            var root = (RectTransform)c.Popups.transform;
            foreach (string text in new[] { "ELITE SLAIN", "<size=60%>UNCOMMON BOOTS</size>\nMuddy Boots" })
            {
                // Beside the right edge, where a fallen foe stands.
                c.Popups.Float(text, c.Camera.Camera.ViewportToWorldPoint(new Vector3(0.95f, 0.55f, 5f)), Color.white, 64f, 40f, 1.5f);
                yield return UiHarness.Wait(0.5f);
                var label = c.Popups.GetComponentsInChildren<TMP_Text>().First(t => t.text == text);
                label.ForceMeshUpdate();
                Assert.That(WordScramble.Shown(label), Is.Not.EqualTo(text), "the word reads in German");
                float right = root.InverseTransformPoint(label.transform.TransformPoint(label.textBounds.max)).x;
                Assert.That(right, Is.LessThanOrEqualTo(root.rect.xMax), text + " is cut on the right");
            }
        }

        // ---------- Helpers ----------

        private static IEnumerator Boot()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current?.ScreenName, Is.EqualTo("Hall"));
        }

        /// <summary>Visible labels whose mesh does not show what their pipe would show now (a label not redrawn).</summary>
        private static List<string> Mismatches(Transform root)
        {
            var wrong = new List<string>();
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!text.isActiveAndEnabled || string.IsNullOrWhiteSpace(text.text)) continue;
                if (!(text.textPreprocessor is TextPipe pipe) || pipe.Scramble != null) continue;
                string want = Plain(pipe.Shown(text.text)).ToUpperInvariant();
                string have = Plain(WordScramble.Shown(text)).ToUpperInvariant();
                if (want != have) wrong.Add(text.name + ": \"" + have + "\" for \"" + want + "\"");
            }

            return wrong;
        }

        /// <summary>How many visible labels show something other than their English text.</summary>
        private static int Translations(Transform root) =>
            root.GetComponentsInChildren<TMP_Text>(false).Count(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text)
                && Plain(WordScramble.Shown(t)) != Plain(t.text) && Plain(WordScramble.Shown(t)).ToUpperInvariant() != Plain(t.text).ToUpperInvariant());

        private static string Plain(string text)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '<')
                {
                    int close = text.IndexOf('>', i);
                    if (close > i) { i = close; continue; }
                }

                if (!char.IsWhiteSpace(text[i]) && text[i] != '­') sb.Append(text[i]);
            }

            return sb.ToString();
        }
    }
}
