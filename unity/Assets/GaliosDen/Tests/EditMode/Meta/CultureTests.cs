using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The rules on a phone set to another language: saves, seeds, ids and lines
    /// come out letter for letter as they do under the invariant culture. The
    /// fixture starts under Turkish, so run alone it also catches catalogs that
    /// write their lines as they load.
    /// </summary>
    public sealed class CultureTests
    {
        private CultureInfo _before;

        [OneTimeSetUp]
        public void OnATurkishPhone()
        {
            _before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        }

        [OneTimeTearDown]
        public void GiveThePhoneBack() => CultureInfo.CurrentCulture = _before;

        [TestCase("tr-TR")]
        [TestCase("de-DE")]
        [TestCase("sv-SE")]
        public void Saves_seeds_and_runs_are_the_same_in_every_culture(string culture) =>
            Assert.That(Under(culture, FamilyAndRuns), Is.EqualTo(Under(string.Empty, FamilyAndRuns)));

        [Test]
        public void Catalog_ids_are_found_again_on_a_Turkish_phone()
        {
            Under("tr-TR", () =>
            {
                foreach (var gear in GearCatalog.All) Assert.That(GearCatalog.Get(gear.Id), Is.SameAs(gear), gear.Id);
                foreach (var enemy in EnemyCatalog.All()) Assert.That(EnemyCatalog.Find(enemy.Id), Is.SameAs(enemy), enemy.Id);
                foreach (var lesson in LessonCatalog.All) Assert.That(LessonCatalog.Get(lesson.Id), Is.SameAs(lesson), lesson.Id);
                return string.Empty;
            });
        }

        [Test]
        public void No_catalog_line_has_a_decimal_comma()
        {
            var bad = new List<string>();
            int lines = 0;
            foreach (var type in typeof(PactCatalog).Assembly.GetTypes().Where(t => t.IsAbstract && t.IsSealed && t.Name.EndsWith("Catalog", StringComparison.Ordinal)))
            {
                var all = type.GetProperty("All", BindingFlags.Public | BindingFlags.Static);
                if (all == null || !(all.GetValue(null) is IEnumerable entries)) continue;
                foreach (var entry in entries)
                {
                    foreach (string line in Lines(entry))
                    {
                        lines++;
                        // "1,000" is a thousand; "1,5" is a Turkish one and a half.
                        if (Regex.IsMatch(line, @"\d,\d(?!\d\d)")) bad.Add(type.Name + ": " + line);
                    }
                }
            }

            Assert.That(lines, Is.GreaterThan(200), "the catalogs were not read");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        [Test]
        public void The_game_runs_in_one_culture_whatever_the_phone_says()
        {
            var phone = CultureInfo.CurrentCulture;
            var threads = CultureInfo.DefaultThreadCurrentCulture;
            var screens = CultureInfo.DefaultThreadCurrentUICulture;
            var ui = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                DenCulture.Fix();
                Assert.That($"score x{1.5:0.0}", Is.EqualTo("score x1.5"));
                Assert.That("title".ToUpper(), Is.EqualTo("TITLE"));
                Assert.That((-3).ToString(), Is.EqualTo("-3"));
            }
            finally
            {
                CultureInfo.DefaultThreadCurrentCulture = threads;
                CultureInfo.DefaultThreadCurrentUICulture = screens;
                CultureInfo.CurrentUICulture = ui;
                CultureInfo.CurrentCulture = phone;
            }
        }

        [Test]
        public void A_Turkish_parent_is_named_in_Turkish_capitals()
        {
            Assert.That(LangRules.Upper("ilk ısırık", Languages.Turkish), Is.EqualTo("İLK ISIRIK"));
            Assert.That(LangRules.Lower("İLK ISIRIK", Languages.Turkish), Is.EqualTo("ilk ısırık"));
            Assert.That(FamilyWords.From("Elif", Languages.Turkish), Is.EqualTo("FROM ELİF"));
            Assert.That(FamilyWords.From("İnci", Languages.English), Is.EqualTo("FROM İNCİ"));
            Assert.That(FamilyWords.From("Edwin", Languages.English), Is.EqualTo("FROM EDWIN"));
        }

        private static T Under<T>(string culture, Func<T> work)
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            try { return work(); }
            finally { CultureInfo.CurrentCulture = before; }
        }

        /// <summary>A geared, sworn family saved and loaded twice, then a run of it in every mode, written out and read back.</summary>
        private static string FamilyAndRuns()
        {
            var text = new StringBuilder();
            var family = Progression.NewGame(new SeededRandom(1907));
            family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Rare, 2));
            family.Receive(GearItem.Create("gravemoss-mail", GearRarity.Uncommon, 1));
            family.EquipBest();
            family.PlaytestPact = PactRules.Standard(6);
            foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, 1);
            var save = family.ToSaveData();
            save.live.playerId = "00c0ffee00c0ffee"; // drawn at random for every new family
            var loaded = new Progression(save);
            Dump(loaded.ToSaveData(), text);
            loaded.PlaytestPact = PactRules.Standard(6);
            foreach (var mode in new[] { GameModeId.Bloodline, GameModeId.BossRush, GameModeId.Gauntlet, GameModeId.Classic })
            {
                var run = new Run(RunSetup.ForFamily(loaded, mode, 77));
                run.Start();
                Clear(run, 3);
                text.Append('\n').Append(mode).Append(' ').Append(run.Phase).Append(' ');
                if (run.IsOver) continue;
                var saved = run.Snapshot();
                Dump(saved, text);
                var again = Run.Resume(RunSetup.Resume(loaded, saved), saved);
                Dump(again.Snapshot(), text);
            }

            Dump(RunSetup.ForDaily(loaded, 2026, 12, 9).Seed, text);
            return text.ToString();
        }

        /// <summary>Plays a perfect hand through the next slots and stops where a run may be saved.</summary>
        private static void Clear(Run run, int slots)
        {
            var duel = new Duel(run);
            var pilot = new ChallengePilot(PilotSkill.Perfect, new SeededRandom(5));
            for (int guard = 0; guard < 5000 && !run.IsOver; guard++)
            {
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        pilot.Play(duel.NextChallenge().Challenge);
                        duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        run.ResolveRoom(pilot.Play(run.OpenRoom())[0]);
                        break;
                    case RunPhase.Crossroads:
                        run.Choose(DenEventBot.Choose(run, PilotSkill.Perfect, BotPolicy.Sensible()));
                        break;
                    case RunPhase.FloorCleared: return;
                    default:
                        if (--slots <= 0) return;
                        run.NextEncounter();
                        break;
                }
            }
        }

        private static IEnumerable<string> Lines(object entry)
        {
            foreach (var property in entry.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0) continue;
                object value;
                try { value = property.GetValue(entry); }
                catch (TargetInvocationException) { continue; }
                if (value is string line) yield return line;
                else if (value is IEnumerable<string> many) foreach (string one in many) if (one != null) yield return one;
            }
        }

        private static void Dump(object value, StringBuilder text)
        {
            if (value == null) return;
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string)
            {
                text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
            }
            else if (value is IList list)
            {
                foreach (var element in list)
                {
                    Dump(element, text);
                    text.Append(',');
                }
            }
            else
            {
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    text.Append(field.Name).Append('=');
                    Dump(field.GetValue(value), text);
                    text.Append(';');
                }
            }
        }
    }
}
