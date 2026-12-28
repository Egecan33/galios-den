using System;
using System.Collections;
using System.IO;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The 3D pictures inside the screens, each on its own: that every one of them can be built and drawn, that it
    /// is not a flat colour, that it stays inside its budget, and (into Gallery/stage) what it looks like.
    /// </summary>
    public sealed class StageGallery
    {
        private const int Width = 1080;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Motion.Reduced = false;
            UiHarness.Teardown();
            yield return null;
        }

        private static IEnumerator Home()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 4, false, 7);
            });
            yield return UiHarness.Resolution(780, 1688);
        }

        private static IEnumerator Shoot(string name, float height, Action<SceneStage, float> build, float seconds = 0.4f)
        {
            var stage = SceneStage.Create(UiHarness.Context.Ui.Overlay, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, height));
            build(stage, Width / height);
            Assert.That(stage.Built, Is.True, name + " was not built");
            float until = Time.realtimeSinceStartup + seconds;
            int frames = 0;
            while (Time.realtimeSinceStartup < until || frames < 6)
            {
                frames++;
                yield return null;
            }

            stage.Draw();
            var texture = (RenderTexture)stage.Image.texture;
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var shot = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            shot.Apply();
            RenderTexture.active = previous;

            var pixels = shot.GetPixels32();
            float low = 1f, high = 0f;
            for (int i = 0; i < pixels.Length; i += 97)
            {
                float luma = (pixels[i].r * 0.3f + pixels[i].g * 0.55f + pixels[i].b * 0.15f) / 255f;
                low = Mathf.Min(low, luma);
                high = Mathf.Max(high, luma);
            }

            int draws = 0;
            foreach (var r in stage.Root.GetComponentsInChildren<Renderer>()) if (r.enabled) draws++;
            Debug.Log($"[Stage] {name}: {draws} renderers, luma {low:0.00} to {high:0.00}, {texture.width}x{texture.height}");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "stage"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), shot.EncodeToPNG());
            UnityEngine.Object.Destroy(shot);
            UnityEngine.Object.Destroy(stage.gameObject);
            Assert.That(high - low, Is.GreaterThan(0.25f), name + " is flat: nothing was drawn, or nothing is lit");
            Assert.That(draws, Is.LessThanOrEqualTo(90), name + " costs too many draws");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryEndHasItsPicture()
        {
            yield return Home();
            var crest = Palette.Cape;
            yield return Shoot("grave-knight", 760f, (s, a) => { EndScenes.Grave(s, HeroClassId.Knight, null, null, crest); EndScenes.FrameGrave(s, a); });
            yield return Shoot("grave-brute-short", 480f, (s, a) => { EndScenes.Grave(s, HeroClassId.Brute, null, null, crest); EndScenes.FrameGrave(s, a); });
            yield return Shoot("grave-gear", 760f, (s, a) =>
            {
                EndScenes.Grave(s, HeroClassId.Duelist, new GearLook(GearSlot.Helm, "crown", GearRarity.Epic, false, 1), new GearLook(GearSlot.Weapon, "spear", GearRarity.Legendary, false, 1), Palette.HeroTunic);
                EndScenes.FrameGrave(s, a);
            });
            yield return Shoot("morning-knight", 760f, (s, a) => { EndScenes.Morning(s, HeroSpec.Default, null, 640, crest); EndScenes.FrameMorning(s, a); }, 3.4f);
            yield return Shoot("morning-walk", 760f, (s, a) => { EndScenes.Morning(s, new HeroSpec(HeroClassId.Bard, null, HeroLooks.Default), null, 60, crest); EndScenes.FrameMorning(s, a); }, 0.9f);
            yield return Shoot("morning-short", 480f, (s, a) => { EndScenes.Morning(s, new HeroSpec(HeroClassId.Brute, null, HeroLooks.Default), null, 2400, crest); EndScenes.FrameMorning(s, a); }, 3.4f);
        }

        [UnityTest]
        public IEnumerator TheHouseGrowsWithEveryStep()
        {
            yield return Home();
            yield return Shoot("manor-none", 700f, (s, a) => ManorScene.Build(s, House(0)).Frame(a));
            yield return Shoot("manor-first", 700f, (s, a) => ManorScene.Build(s, House(1)).Frame(a));
            yield return Shoot("manor-half", 700f, (s, a) => ManorScene.Build(s, House(3)).Frame(a));
            yield return Shoot("manor-whole", 700f, (s, a) => ManorScene.Build(s, House(8)).Frame(a), 1.2f);
            yield return Shoot("manor-short", 560f, (s, a) => ManorScene.Build(s, House(5)).Frame(a));
            yield return Shoot("manor-forge", 700f, (s, a) =>
            {
                var scene = ManorScene.Build(s, House(8));
                scene.Focus(BuildingId.Forge);
                scene.Frame(a);
            }, 0.8f);
        }

        [UnityTest]
        public IEnumerator TheGateAndEveryEventHaveTheirPicture()
        {
            yield return Home();
            yield return Shoot("gate-open", 420f, (s, a) => { DenScenes.Gate(s, BiomeId.OssuaryForge, null, false); DenScenes.Frame(s, 3.2f, 1.45f); });
            yield return Shoot("gate-boss", 420f, (s, a) => { DenScenes.Gate(s, BiomeId.HexLibrary, Palette.Hex(0xD08BFF), true); DenScenes.Frame(s, 3.2f, 1.45f); });
            foreach (DenEventId id in Enum.GetValues(typeof(DenEventId)))
            {
                var which = id;
                yield return Shoot("event-" + which, 420f, (s, a) => DenScenes.Event(s, which));
            }
        }

        [UnityTest]
        public IEnumerator TheHearthBurnsByTheStreak()
        {
            yield return Home();
            var crest = Palette.Cape;
            yield return Shoot("hearth-cold", 330f, (s, a) => HearthScene.Build(s, 0, new bool[7], 2, true, crest));
            yield return Shoot("hearth-three", 330f, (s, a) => HearthScene.Build(s, 3, new[] { true, true, true, false, false, false, false }, 2, false, crest), 1f);
            yield return Shoot("hearth-week", 250f, (s, a) => HearthScene.Build(s, 12, new[] { true, true, true, true, true, true, false }, 6, true, Palette.HeroTunic), 1f);
        }

        /// <summary>A house with every building at <paramref name="level"/>, or whole where it has fewer steps.</summary>
        private static ManorState House(int level)
        {
            var state = new ManorState { Legacy = level * 2 };
            foreach (var info in ManorCatalog.All) if (info.Id != BuildingId.Barracks) state.Levels[(int)info.Id] = Mathf.Min(level, info.MaxLevel);
            for (int i = 0; i < 5; i++) state.Classes[i] = i <= level;
            return state;
        }
    }
}
