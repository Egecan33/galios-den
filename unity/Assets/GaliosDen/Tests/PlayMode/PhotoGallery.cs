using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The photographs themselves, on sheets: faces of every class, hair and beard, faces with genes on them, and
    /// every item model in a rarity. Written to unity/Gallery/photos (gitignored). Only runs when GALIOS_GALLERY is set.
    /// </summary>
    public sealed class PhotoGallery
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(120000)]
        public IEnumerator Sheet([Values("faces", "genes", "gear", "large", "rarity", "treasure")] string what)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the photographs.");
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Wait(0.6f);
            var photos = CodexPhotos.Shared;
            photos.Release();
            photos.ForgetTimes();
            var subjects = Subjects(what).Take(CodexPhotos.Columns * CodexPhotos.Rows * (what == "gear" ? 2 : 1)).ToList();
            var asked = subjects.Select(photos.Request).ToList();
            photos.Flush();
            yield return null;
            Assert.That(asked.All(p => p.Ready && !p.Failed), Is.True, "a photo failed");
            Debug.Log("PHOTOS " + what + ": " + asked.Count + " in " + photos.TotalMs + " ms");

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "photos"));
            Directory.CreateDirectory(folder);
            int n = 0;
            foreach (var page in asked.Select(p => (RenderTexture)p.Texture).Distinct())
            {
                var previous = RenderTexture.active;
                RenderTexture.active = page;
                var copy = new Texture2D(page.width, page.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, page.width, page.height), 0, 0);
                RenderTexture.active = previous;
                // Over the plate the screens put behind it.
                var pixels = copy.GetPixels();
                var plate = new Color(0.12f, 0.09f, 0.16f);
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.Lerp(plate, pixels[i], pixels[i].a);
                    pixels[i].a = 1f;
                }

                copy.SetPixels(pixels);
                copy.Apply();
                File.WriteAllBytes(Path.Combine(folder, what + (n++ > 0 ? "-" + n : string.Empty) + ".png"), copy.EncodeToPNG());
                UnityEngine.Object.Destroy(copy);
            }
        }

        /// <summary>
        /// The ceremony beat by beat, and the packs' shelf, at the phone sizes: unity/Gallery/ceremony. The items are chosen,
        /// not rolled, so every rarity, a shiny and a copy are seen.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Ceremony([Values("shrine", "pack", "single", "shelf")] string what, [Values("en-844", "en-664", "tr-664", "en-1920", "reduced-844")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the ceremony.");
            bool reduced = at.StartsWith("reduced");
            UiHarness.Language = reduced ? "en" : at.Substring(0, 2);
            yield return UiHarness.Load(family =>
            {
                ArmoryTests.Stock(family, 0);
                ArmoryTests.Bank(family, 20000, boss: BossId.Galio);
            });
            if (at.EndsWith("1920")) yield return UiHarness.Resolution(1080, 1920);
            else yield return UiHarness.Resolution(780, int.Parse(at.Substring(at.Length - 3)) * 2);
            Motion.Reduced = reduced;
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "ceremony")));
            var hall = UiHarness.Context.Hall;
            hall.Select(HallTab.Armory);
            hall.ArmoryPage.Pick(what == "pack" || what == "shelf" ? ArmoryPage.Shelf.Packs : ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(1.2f);
            string name = "ceremony/" + what + "-" + at + "-";
            if (what == "shelf")
            {
                yield return UiHarness.Capture(name + "packs");
                yield break;
            }

            var reveal = hall.ArmoryPage.Reveal;
            var items = new List<GearItem>
            {
                ArmoryTests.Item("gravemoss-mail", GearRarity.Common), ArmoryTests.Item("rusted-barbute", GearRarity.Uncommon),
                ArmoryTests.Item("mud-caked-boots", GearRarity.Rare), ArmoryTests.Item("bone-handled-axe", GearRarity.Epic),
                GearItem.Create("signet-of-dust", GearRarity.Legendary, 0, true),
            };
            if (what == "single") items.RemoveRange(0, 3);
            if (what == "single") items.RemoveRange(1, 1);
            if (what == "shrine") items.AddRange(items.ToList());
            reveal.Stage(items, what == "pack" ? PackId.RoyalCoffer : (PackId?)null, i => i == 1);
            for (int shot = 0; shot < (what == "shrine" ? 26 : 16) && !reveal.InSummary; shot++)
            {
                yield return UiHarness.Wait(reduced ? 0.1f : 0.24f);
                yield return UiHarness.Capture(name + shot.ToString("00"));
            }

            reveal.Skip();
            yield return UiHarness.Wait(1.2f);
            yield return UiHarness.Capture(name + "summary");
        }

        private static IEnumerable<PhotoSubject> Subjects(string what)
        {
            var classes = (HeroClassId[])Enum.GetValues(typeof(HeroClassId));
            int n = 0;
            switch (what)
            {
                case "faces":
                    for (int i = 0; i < 32; i++)
                        yield return PhotoSubject.Face(Somebody(classes[i % classes.Length], new Look(i % 8, (i * 5 + 1) % 8, i / 5 % 6, i % 4, i % 5, i * 3 % 8)));
                    break;
                case "large":
                    for (int i = 0; i < 8; i++)
                        yield return PhotoSubject.Face(Somebody(classes[i % classes.Length], new Look(i * 3 % 8, (i * 5 + 1) % 8, i % 6, (i + 1) % 4, i % 5, i * 3 % 8)), true);
                    break;
                case "genes":
                    foreach (var gene in GeneCatalog.All.Where(g => GeneCatalog.CanJoin(g.Id, new GeneId[0], false)))
                        yield return PhotoSubject.Face(Somebody(classes[n++ % classes.Length], new Look(n % 8, n * 3 % 8, n % 6, n % 4, n % 5, n % 8), gene.Id));
                    break;
                case "treasure":
                    yield return PhotoSubject.Shrine();
                    foreach (var pack in PackCatalog.All) yield return PhotoSubject.Of(pack, true);
                    break;
                case "gear":
                    foreach (var info in GearCatalog.All)
                        yield return PhotoSubject.Of(new GearLook(info.Slot, info.ModelKey, (GearRarity)(n++ % 5), false, GearLook.ToneOf(info.Id)));
                    break;
                default:
                    foreach (var info in GearCatalog.All.Where(g => g.Slot == GearSlot.Weapon).Take(1).Concat(GearCatalog.All.Where(g => g.Slot == GearSlot.Helm).Take(1)))
                    {
                        for (int r = 0; r < 5; r++) yield return PhotoSubject.Of(new GearLook(info.Slot, info.ModelKey, (GearRarity)r, false, GearLook.ToneOf(info.Id)));
                        yield return PhotoSubject.Of(new GearLook(info.Slot, info.ModelKey, GearRarity.Epic, true, GearLook.ToneOf(info.Id)));
                        yield return PhotoSubject.Of(new GearLook(info.Slot, info.ModelKey, GearRarity.Rare, false, GearLook.ToneOf(info.Id), true));
                        yield return PhotoSubject.Of(new GearLook(info.Slot, info.ModelKey, GearRarity.Legendary, false, GearLook.ToneOf(info.Id), true));
                    }

                    break;
            }
        }

        internal static Heir Somebody(HeroClassId heroClass, Look look, params GeneId[] genes) =>
            new Heir(1, Heir.NoParent, 1, "Somebody", heroClass, genes, new GeneId[0], look);
    }
}
