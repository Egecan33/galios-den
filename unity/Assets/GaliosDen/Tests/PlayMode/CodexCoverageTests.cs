using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The coverage rule (unity/DESIGN.md, "Codex and lesson coverage"):
    /// every item of every catalog the player can meet, own, earn or choose
    /// has a Codex page, and its picture is its own: no two items of one
    /// catalog show the same picture unless they look the same in the game.
    /// A new catalog belongs in <see cref="Catalogs"/>; a new item of an old
    /// one is checked without touching this file.
    /// </summary>
    public sealed class CodexCoverageTests
    {
        private sealed class Catalog
        {
            public string Name;
            public List<string> Keys;
        }

        private static IEnumerable<Catalog> Catalogs()
        {
            Catalog Of(string name, IEnumerable<string> keys) => new Catalog { Name = name, Keys = keys.ToList() };

            yield return Of("creatures", CodexBook.Bestiary().Where(e => !BossCatalog.FromEnemyId(e.Id).HasValue).Select(e => CodexBook.EnemyKey(e.Id)));
            yield return Of("bosses", BossCatalog.All.Where(b => !BossCatalog.IsSecret(b.Id)).Select(b => CodexBook.EnemyKey(b.EnemyId)));
            yield return Of("attacks", Enum.GetValues(typeof(PatternId)).Cast<PatternId>().Select(p => CodexBook.LessonKey(LessonCatalog.For(p))));
            yield return Of("elite traits", Enum.GetValues(typeof(EliteTrait)).Cast<EliteTrait>().Select(t => CodexBook.LessonKey(LessonCatalog.For(t))));
            yield return Of("rooms", Enum.GetValues(typeof(MinigameId)).Cast<MinigameId>().Select(r => CodexBook.LessonKey(LessonCatalog.For(r))));
            yield return Of("modes", Enum.GetValues(typeof(GameModeId)).Cast<GameModeId>().Select(m => CodexBook.LessonKey(LessonCatalog.For(m))));
            yield return Of("biomes", BiomeCatalog.All.Select(b => CodexShelves.BiomeKey(b.Id)));
            yield return Of("classes", HeroClassCatalog.All.Select(c => CodexShelves.ClassKey(c.Id)));
            yield return Of("abilities", HeroClassCatalog.All.Where(c => c.Ability != AbilityId.None).Select(c => CodexShelves.AbilityKey(c.Ability)));
            // A class active without a first-use tip fails here: its key names no page.
            yield return Of("ability tips", HeroClassCatalog.All.Where(c => c.Ability != AbilityId.None)
                .Select(c => LessonCatalog.For(c.Ability) is Lesson tip ? CodexBook.LessonKey(tip) : "no tip for " + c.Ability));
            yield return Of("genes", GeneCatalog.All.Select(g => CodexBook.GeneKey(g.Id)));
            yield return Of("combos", GeneComboCatalog.All.Select(c => CodexBook.ComboKey(c.Id)));
            yield return Of("heirlooms", HeirloomCatalog.All.Select(h => CodexBook.HeirloomKey(h.Id)));
            yield return Of("gear bases", GearCatalog.All.Select(g => CodexBook.GearKey(g.Id)));
            yield return Of("den events", DenEventCatalog.All.Select(e => CodexBook.EventKey(e.Id)));
            yield return Of("ledger pages", GaliosDen.Core.Story.LedgerPages.All.Select(p => p.Key));
            yield return Of("family events", Enum.GetValues(typeof(ChronicleKind)).Cast<ChronicleKind>().Select(CodexShelves.FamilyEventKey));
            yield return Of("manor buildings", ManorCatalog.All.Select(b => CodexShelves.BuildingKey(b.Id)));
            yield return Of("the legacy", LegacyCatalog.All.Select(b => CodexLegacyShelf.BoonKey(b.Id)).Concat(new[] { CodexLegacyShelf.SpoilsKey }));
            yield return Of("curses", CurseCatalog.All.Select(c => CodexShelves.CurseKey(c.Id)));
            yield return Of("feats", FeatCatalog.All.Select(f => CodexShelves.FeatKey(f.Id)));
            yield return Of("pact conditions", PactCatalog.All.Select(c => CodexBook.PactKey(c.Id)));
            yield return Of("deeds", Enum.GetValues(typeof(DeedMetric)).Cast<DeedMetric>()
                .Where(m => DeedCatalog.DailyPool.Any(d => d.Metric == m) || DeedCatalog.WeeklyPool.Any(d => d.Metric == m))
                .Select(CodexShelves.DeedKey));
            yield return Of("rules of the day", Mutators.All.Select(r => CodexShelves.DayRuleKey(r.Id)));
        }

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest]
        public IEnumerator Every_catalog_item_has_a_page_with_a_picture_of_its_own()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                CodexPageTests.Fill(family);
                foreach (var feat in FeatCatalog.All) family.Feats.Earn(feat.Id);
            });
            yield return UiHarness.Resolution(1080, 1920);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            UiHarness.Context.Hall.Select(HallTab.Codex);
            yield return UiHarness.Wait(0.4f);
            var page = UiHarness.Context.Hall.CodexPage;
            page.Refresh();

            var problems = new List<string>();
            int items = 0, own = 0;
            foreach (var catalog in Catalogs())
            {
                Assert.That(catalog.Keys.Count, Is.GreaterThan(0), catalog.Name + " is empty");
                var bySignature = new Dictionary<string, List<string>>();
                foreach (var key in catalog.Keys)
                {
                    items++;
                    var entry = page.EntryFor(key);
                    if (entry == null)
                    {
                        problems.Add(catalog.Name + ": " + key + " has no page");
                        continue;
                    }

                    if (!entry.Known) problems.Add(catalog.Name + ": " + key + " is still sealed for a family that has everything");
                    if (entry.Facts.Count == 0) problems.Add(catalog.Name + ": " + key + " has an empty page");
                    string signature = entry.Picture.Signature;
                    if (!bySignature.TryGetValue(signature, out var keys)) bySignature[signature] = keys = new List<string>();
                    keys.Add(key);
                }

                foreach (var shared in bySignature)
                {
                    if (shared.Value.Count == 1)
                    {
                        own++;
                        continue;
                    }

                    // Gear cut from one model in one material is drawn the same on the hero too: the only kind of sharing the rule allows.
                    if (catalog.Name == "gear bases" && shared.Key.StartsWith("gear:", StringComparison.Ordinal))
                    {
                        own += shared.Value.Count;
                        continue;
                    }

                    problems.Add(catalog.Name + ": " + string.Join(", ", shared.Value) + " share the picture " + shared.Key);
                }
            }

            Debug.Log("[Codex coverage] " + items + " catalog items, " + own + " with a picture of their own (or one they share in the game too)");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void Gear_that_shares_a_photo_looks_the_same_on_the_hero()
        {
            // Two bases share a Codex photo only when the hero wears the same model in the same material.
            var groups = GearCatalog.All.GroupBy(g => g.ModelKey + ":" + GearLook.ToneOf(g.Id));
            foreach (var group in groups)
            {
                var slots = group.Select(g => g.Slot).Distinct().ToList();
                Assert.That(slots.Count, Is.EqualTo(1), group.Key + " is worn in more than one slot");
            }
        }

        [Test]
        public void Every_ability_mark_reads_against_its_face_in_its_class_colour()
        {
            foreach (var info in HeroClassCatalog.All.Where(c => c.Ability != AbilityId.None))
            {
                var color = Lexicon.ClassColor(info.Id);
                var ink = CodexShelves.AbilityInk(color);
                float contrast = CodexShelves.Contrast(ink, CodexShelves.AbilityFace(color));
                Assert.That(contrast, Is.GreaterThanOrEqualTo(CodexShelves.MarkContrast), info.AbilityName + " mark contrast");
                // Lifted toward white, never recoloured: the class colour stays recognisable.
                Color.RGBToHSV(color, out float hue, out float saturation, out _);
                Color.RGBToHSV(ink, out float inkHue, out float inkSaturation, out _);
                if (saturation > 0.15f)
                {
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(hue * 360f, inkHue * 360f)), Is.LessThan(6f), info.AbilityName + " hue");
                    Assert.That(inkSaturation, Is.GreaterThan(0.2f), info.AbilityName + " keeps some colour");
                }

                Debug.Log($"[Ability mark] {info.AbilityName}: contrast {contrast:F2}, ink #{ColorUtility.ToHtmlStringRGB(ink)}");
            }
        }

        [Test]
        public void Every_attack_has_its_own_sketch()
        {
            var kinds = Enum.GetValues(typeof(PatternId)).Cast<PatternId>().Select(GestureDemo.ForPattern).ToList();
            Assert.That(kinds.Distinct().Count(), Is.EqualTo(kinds.Count), "two attacks share a sketch");
        }
    }
}
