using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Every minigame room, played in a real run by the autopilot, on two
    /// phone screens (390x844, and 390x664: what Safari shows with its bars),
    /// while the game plays and while its result shows:
    /// the heir is not drawn at all (the room's camera stands in the heir's
    /// place, so any part of the heir in view is a huge shape over the board);
    /// no board target (the room's named anchors: holes, lock, lanes, flasks,
    /// anvil, glyphs, table, niche, winch) is behind anything solid that is
    /// not the room's own, or under a HUD button.
    /// Each room is played by a different class so every weapon is seen.
    /// Stills go to unity/Gallery/rooms (gitignored).
    /// </summary>
    public sealed class MinigameRoomFramingTests
    {
        private static readonly Vector2Int[] Screens = { new Vector2Int(390, 844), new Vector2Int(390, 664) };
        private const int ProbeLayer = 31;

        /// <summary>Half a target's width as a share of the screen's width (about 22 points on a 390-point phone).</summary>
        private const float TargetShare = 0.055f;

        public static IEnumerable<MinigameId> Rooms => Enum.GetValues(typeof(MinigameId)).Cast<MinigameId>();

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator No_board_target_is_hidden_by_the_heir_or_a_HUD_button([ValueSource(nameof(Rooms))] MinigameId id)
        {
            var heroClass = HeroClassCatalog.All[(int)id % HeroClassCatalog.All.Count].Id;
            if (id == MinigameId.RatChase) heroClass = HeroClassId.Duelist; // the owner's report: a Duelist in the rat holes
            ulong seed = 0;
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                family.TutorialDone = true;
                family.Record(new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 3000 });
                if (!family.Manor.IsUnlocked(heroClass)) family.TryUnlock(heroClass);
                family.SendDown(family.Candidates.First(p => p.Class == heroClass));
                seed = RoomSeed(family, id);
            };
            var options = LaunchOptions.Create("perfect", speed: 2f, seed: 3);
            // The owner's heir: Armand the Collector, a Duelist; the Brew room's heir is a ghost, glows and all.
            options.Genes = id == MinigameId.RatChase ? "Collector" : id == MinigameId.Brew ? "GhostTouched" : null;
            LaunchOptions.Override = options;
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
            Assert.That(seed, Is.Not.EqualTo(0UL), $"no seed opens with {id} on floor 1");
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "rooms")));

            var director = GameDirector.Current;
            var c = UiHarness.Context;
            director.Autopilot.Policy.TargetFloor = 1;
            director.NextRunSeed = seed;
            yield return UiHarness.Resolution(Screens[0].x, Screens[0].y);
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);

            var problems = new List<string>();
            bool played = false, resulted = false;
            float until = Time.realtimeSinceStartup + 240f;
            while (Time.realtimeSinceStartup < until && !resulted)
            {
                var run = director.Run;
                bool inRoom = run != null && run.Phase == RunPhase.EventRoom && c.Dungeon.Rooms != null && c.Dungeon.Rooms.Showing;
                var current = director.Challenges.Current;
                if (!played && inRoom && director.Challenges.IsPlaying && current.Elapsed > 0.45)
                {
                    played = true;
                    yield return Check(director, c, id, "play", problems);
                }
                else if (played && c.Dungeon.Rooms != null && c.Dungeon.Rooms.Showing && !director.Challenges.IsPlaying)
                {
                    yield return new WaitForSecondsRealtime(0.35f);
                    resulted = true;
                    yield return Check(director, c, id, "result", problems);
                }

                yield return null;
            }

            // Leaving: the camera draws back through the heir's place, and the heir is seen only once it is behind them.
            bool seen = false;
            float seenAt = 0f;
            float nearest = float.MaxValue;
            float leave = Time.realtimeSinceStartup + 12f;
            while (resulted && Time.realtimeSinceStartup < leave && (!seen || Time.realtimeSinceStartup < seenAt + 0.8f))
            {
                yield return null;
                if (c.Hero == null || c.Hero.Hidden) continue;
                if (!seen) seenAt = Time.realtimeSinceStartup;
                seen = true;
                nearest = Mathf.Min(nearest, Vector3.Distance(c.Camera.Camera.transform.position, c.Hero.Focus));
            }

            if (resulted && !seen) problems.Add($"{id}: the heir never came back into sight");
            if (seen && nearest < 1.4f) problems.Add($"{id}: the camera passes {nearest:0.00} m from the heir while they are drawn");
            Assert.That(played && resulted, Is.True, $"{id}: the room was not reached (played {played}, result {resulted})");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>Freezes the room, looks at it on each screen, writes a still of each.</summary>
        private static IEnumerator Check(GameDirector director, GameContext c, MinigameId id, string moment, List<string> problems)
        {
            director.Challenges.Paused = true;
            c.Time.Paused = true;
            foreach (var screen in Screens)
            {
                yield return UiHarness.Resolution(screen.x, screen.y);
                director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
                yield return UiHarness.Wait(0.1f);
                string label = $"{id} {moment} {screen.x}x{screen.y}";
                problems.AddRange(Hidden(c, label));
                yield return UiHarness.Capture($"rooms/{id}-{moment}-{screen.x}x{screen.y}");
            }

            yield return UiHarness.Resolution(Screens[0].x, Screens[0].y);
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            c.Time.Paused = false;
            director.Challenges.Paused = false;
        }

        /// <summary>The heir drawn over the room, and board targets that something solid or a shown HUD button hides.</summary>
        private static List<string> Hidden(GameContext c, string label)
        {
            var problems = new List<string>();
            var camera = c.Camera.Camera;
            var targets = c.Dungeon.Rooms.Anchors.Where(a => a.Value != null).ToList();
            Assert.That(targets, Is.Not.Empty, label + ": the room names no anchors");

            int heir = HeirPixels(c, out string parts);
            if (heir > 0) problems.Add($"{label}: the heir is drawn over the room ({heir} pixels: {parts})");

            var probes = SolidProbes(c);
            Physics.SyncTransforms();
            var buttons = HudButtons(c);
            try
            {
                foreach (var pair in targets)
                {
                    var point = pair.Value.position;
                    var screen = camera.WorldToScreenPoint(point);
                    if (screen.z <= camera.nearClipPlane || screen.x < 0 || screen.y < 0 || screen.x > camera.pixelWidth || screen.y > camera.pixelHeight) continue;
                    var from = camera.transform.position;
                    var to = point - from;
                    if (Physics.Raycast(from, to.normalized, out var hit, to.magnitude - 0.03f, 1 << ProbeLayer))
                    {
                        problems.Add($"{label}: {pair.Key} is hidden behind {hit.collider.name} ({hit.distance:F2} m from the camera)");
                    }

                    // A target is a finger's width across, not a point: the owner's RIPOSTE button sat on the rim of the sixth hole.
                    float reach = camera.pixelWidth * TargetShare;
                    var spot = new Rect(screen.x - reach, screen.y - reach, reach * 2f, reach * 2f);
                    foreach (var button in buttons)
                    {
                        if (button.Value.Overlaps(spot)) problems.Add($"{label}: {pair.Key} is under the HUD's {button.Key}");
                    }
                }
            }
            finally
            {
                foreach (var probe in probes) UnityEngine.Object.Destroy(probe);
            }

            return problems;
        }

        /// <summary>
        /// Pixels the heir covers in the world camera's picture, drawn alone (its renderers moved to the probe layer
        /// for one render, with whatever the game does to draw them or not); and the names of the parts that showed.
        /// </summary>
        private static int HeirPixels(GameContext c, out string parts)
        {
            var camera = c.Camera.Camera;
            var renderers = c.Hero.Mover.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
            var layers = renderers.Select(r => r.gameObject.layer).ToList();
            var target = new RenderTexture(camera.pixelWidth, camera.pixelHeight, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousMask = camera.cullingMask;
            var previousClear = camera.clearFlags;
            var previousColor = camera.backgroundColor;
            var shown = new List<string>();
            int count = 0;
            try
            {
                foreach (var r in renderers) r.gameObject.layer = ProbeLayer;
                camera.targetTexture = target;
                camera.cullingMask = 1 << ProbeLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                count = Covered(camera, target);
                if (count > 0)
                {
                    // Which parts: each alone.
                    foreach (var r in renderers)
                    {
                        foreach (var other in renderers) other.gameObject.layer = other == r ? ProbeLayer : 0;
                        if (Covered(camera, target) > 0) shown.Add(r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name);
                    }
                }
            }
            finally
            {
                for (int i = 0; i < renderers.Count; i++) renderers[i].gameObject.layer = layers[i];
                camera.targetTexture = previousTarget;
                camera.cullingMask = previousMask;
                camera.clearFlags = previousClear;
                camera.backgroundColor = previousColor;
                target.Release();
                UnityEngine.Object.Destroy(target);
            }

            parts = string.Join(", ", shown.Distinct());
            return count;
        }

        private static int Covered(Camera camera, RenderTexture target)
        {
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            int count = texture.GetPixels32().Count(p => p.a > 8 || p.r > 8 || p.g > 8 || p.b > 8);
            UnityEngine.Object.Destroy(texture);
            return count;
        }

        /// <summary>
        /// A collider on the probe layer for every solid mesh in view that is neither the room's own nor the heir's
        /// (the heir is checked by its pixels): the corridor around the room. Haze, glows and particles are see-through.
        /// </summary>
        private static List<GameObject> SolidProbes(GameContext c)
        {
            var probes = new List<GameObject>();
            var camera = c.Camera.Camera;
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var room = c.Dungeon.Rooms.Origin;
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy || renderer.gameObject.layer == ProbeLayer) continue;
                if (renderer.GetComponentInParent<Canvas>() != null) continue;
                if (room != null && renderer.transform.IsChildOf(room)) continue;
                if (renderer.transform.IsChildOf(c.Hero.Mover)) continue;
                if (renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue >= 2500) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                if (!renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                var probe = new GameObject("Scene:" + PathOf(renderer.transform)) { layer = ProbeLayer };
                probe.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                probe.transform.localScale = renderer.transform.lossyScale;
                probe.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                probes.Add(probe);
            }

            return probes;
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

        /// <summary>The HUD's buttons that are shown, as rects in the render target's pixels.</summary>
        private static Dictionary<string, Rect> HudButtons(GameContext c)
        {
            var rects = new Dictionary<string, Rect>();
            var corners = new Vector3[4];
            foreach (var t in c.Hud.GetComponentsInChildren<RectTransform>(false))
            {
                if (t.name != "Ability" && t.name != "Trick" && t.name != "HealthPotion" && t.name != "RagePotion") continue;
                var group = t.GetComponentInParent<CanvasGroup>();
                if (group != null && group.alpha <= 0.01f) continue;
                t.GetWorldCorners(corners);
                var a = UiHarness.UiCamera.WorldToScreenPoint(corners[0]);
                var b = UiHarness.UiCamera.WorldToScreenPoint(corners[2]);
                rects[t.name] = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }

            return rects;
        }

        private static ulong RoomSeed(Progression family, MinigameId id)
        {
            for (ulong seed = 1; seed < 6000; seed++)
            {
                var run = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, seed, 1));
                run.Start();
                if (run.FloorPlan.HasEvent && run.FloorPlan.EventRoom == id) return seed;
            }

            return 0;
        }
    }
}
