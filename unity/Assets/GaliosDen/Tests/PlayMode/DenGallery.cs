using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Pictures of the den events and of everything that came with them: each
    /// event's card, a result, the new lesson cards with their pictures and
    /// the Codex shelves that list them. Written to unity/Gallery at a phone's
    /// proportions. Only runs when GALIOS_GALLERY is set, so CI stays fast.
    /// </summary>
    public sealed class DenGallery
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_the_den_events()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");

            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;

                // A family that has met most events and taken some of their choices, so the shelf shows both kinds of entry.
                foreach (var info in DenEventCatalog.All.Take(7))
                {
                    family.Codex.AddMeetings(DenEventCatalog.Key(info.Id), 1);
                    family.Codex.AddMeetings(DenEventCatalog.Key(info.Id, 0), 1);
                    if ((int)info.Id % 2 == 0) family.Codex.AddMeetings(DenEventCatalog.Key(info.Id, 1), 1);
                }

                foreach (GeneId gene in Enum.GetValues(typeof(GeneId)))
                {
                    if (gene >= GeneId.ThickSkull || DenLessons.Senses.Contains(gene)) family.Codex.See(gene);
                }

                foreach (var combo in new[] { GeneComboId.Dreamwalker, GeneComboId.BloodFeud, GeneComboId.HighRoller, GeneComboId.Saint }) family.Codex.See(combo);
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            yield return UiHarness.Resolution(1080, 2337);
            yield return UiHarness.Wait(1.2f);
            var c = UiHarness.Context;

            // Every event's card, as a run four floors down would see it.
            Run shown = null;
            foreach (var info in DenEventCatalog.All)
            {
                var run = CardRun(info.Id, 4);
                if (run == null)
                {
                    Debug.Log("DenGallery: no card for " + info.Id);
                    continue;
                }

                c.Events.Show(run.CurrentEvent);
                yield return UiHarness.Wait(1.1f);
                yield return UiHarness.Capture("event-" + info.Id);
                if (info.Id == DenEventId.HoodedTrader) shown = run;
            }

            if (shown != null)
            {
                var card = shown.CurrentEvent;
                c.Events.Show(card);
                yield return UiHarness.Wait(0.3f);
                int choice = Enumerable.Range(0, card.Options.Count).First(i => card.Options[i].Available);
                c.Events.ShowResult(card, shown.Choose(choice));
                yield return UiHarness.Wait(1.1f);
                yield return UiHarness.Capture("event-result");
            }

            c.Events.Close();
            yield return null;

            // The new lesson cards, each with its picture.
            var lessons = new[]
            {
                DenLessons.Events,
                DenLessons.For(GeneId.Fanged), DenLessons.For(GeneId.Gambler), DenLessons.For(GeneId.Sleepwalker),
                DenLessons.For(GeneId.Colorblind), DenLessons.For(GeneId.Nearsighted), DenLessons.For(GeneId.WordBlind), DenLessons.For(GeneId.TopsyTurvy),
                DenLessons.For(GeneId.ToneDeaf), DenLessons.For(GeneId.Seasick), DenLessons.For(GeneId.NightBlind),
                LessonCatalog.For(EliteTrait.Warded), LessonCatalog.For(EliteTrait.Frenzied), LessonCatalog.For(EliteTrait.Thieving), LessonCatalog.For(EliteTrait.Deathless),
            };
            var lessonCard = LessonCard.Create(c.Ui);
            foreach (var lesson in lessons)
            {
                GameDirector.Current.StartCoroutine(lessonCard.Show(lesson, null));
                yield return UiHarness.Wait(LessonCard.MinRead + 0.5f);
                yield return UiHarness.Capture("lesson-" + lesson.Id.Replace(':', '-'));
                foreach (var button in lessonCard.GetComponentsInChildren<Button>(true))
                {
                    if (button.name == "Tap") button.onClick.Invoke();
                }

                float closing = Time.realtimeSinceStartup + 5f;
                while (lessonCard.Showing && Time.realtimeSinceStartup < closing) yield return null;
            }

            UnityEngine.Object.Destroy(lessonCard.gameObject);
            yield return null;

            // The Codex shelves that list them.
            c.Hall.Select(HallTab.Codex);
            yield return null;
            var page = UnityEngine.Object.FindFirstObjectByType<CodexPage>(FindObjectsInactive.Include);
            foreach (string section in new[] { CodexBook.Events, CodexBook.Genes, CodexBook.Combos, CodexBook.Traits })
            {
                if (page == null || page.Header(section) == null) continue;
                page.SetOpen(section, true);
                for (int i = 0; i < 120 && !page.Settled; i++) yield return null;
                page.Scroll.content.anchoredPosition = new Vector2(0f, -((RectTransform)page.Header(section).transform).anchoredPosition.y);
                yield return UiHarness.Wait(0.6f);
                yield return UiHarness.Capture("codex-" + section);
            }
        }

        /// <summary>
        /// The heirs the later genes and combos make, four to a row from the
        /// front, in the order of <see cref="NewLooks"/>: one picture to check
        /// that each trait can be seen on its heir.
        /// </summary>
        [UnityTest]
        public IEnumerator Capture_the_new_heirs()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");

            var art = Resources.Load<GaliosDen.Game.Art.GameArt>("GameArt");
            var factory = new GaliosDen.Game.Characters.HeroModelFactory(new GaliosDen.Game.Art.ModelKit(art));
            var stage = new GameObject("HeirStage").transform;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
            sun.intensity = 1.1f;
            RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.6f);

            const int columns = 4;
            const float gap = 2.6f;
            int rows = (NewLooks.Length + columns - 1) / columns;
            for (int i = 0; i < NewLooks.Length; i++)
            {
                // Each heir gets a spot of its own to stand on: a model keeps itself at its parent's origin.
                var spot = new GameObject("Spot" + i).transform;
                spot.SetParent(stage, false);
                spot.localPosition = new Vector3(((columns - 1) * 0.5f - i % columns) * gap, -(i / columns) * 3.4f, 0f);
                factory.Build(spot, HeroClassId.Knight, NewLooks[i], new Look(2, 2, 0, 0, 1, 0));
            }

            // Heirs face the enemy up the corridor (+z), so the camera stands there and looks back.
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.orthographic = true;
            eye.orthographicSize = rows * 1.7f;
            eye.transform.position = new Vector3(0f, -(rows - 1) * 1.7f + 1.2f, 12f);
            eye.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.16f, 0.13f, 0.22f);
            var target = new RenderTexture(1600, 1600 * rows * 34 / (columns * 26), 24, RenderTextureFormat.ARGB32);
            eye.targetTexture = target;
            for (int i = 0; i < 20; i++) yield return null;
            eye.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Gallery"));
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "heirs-new.png"), picture.EncodeToPNG());

            eye.targetTexture = null;
            target.Release();
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(picture);
            UnityEngine.Object.Destroy(eye.gameObject);
            UnityEngine.Object.Destroy(sun.gameObject);
            UnityEngine.Object.Destroy(stage.gameObject);
        }

        /// <summary>A plain heir, then the twelve later genes and the four later combos.</summary>
        private static readonly GeneId[][] NewLooks =
        {
            new GeneId[0],
            new[] { GeneId.ThickSkull }, new[] { GeneId.Grudge }, new[] { GeneId.Hiccups }, new[] { GeneId.StageFright },
            new[] { GeneId.Sleepwalker }, new[] { GeneId.Pacifist }, new[] { GeneId.NightOwl }, new[] { GeneId.Fanged },
            new[] { GeneId.Gambler }, new[] { GeneId.Loudmouth }, new[] { GeneId.WordBlind }, new[] { GeneId.TopsyTurvy },
            new[] { GeneId.Sleepwalker, GeneId.Sleepy }, new[] { GeneId.Grudge, GeneId.Hothead },
            new[] { GeneId.Gambler, GeneId.Lucky }, new[] { GeneId.Pacifist, GeneId.Gentle },
            new[] { GeneId.Nearsighted }, new[] { GeneId.Colorblind }, new[] { GeneId.NightBlind },
        };

        /// <summary>A plain run started at <paramref name="floor"/> and stopped at this event's card, or null when the den will not deal it there.</summary>
        private static Run CardRun(DenEventId id, int floor)
        {
            for (ulong seed = 5; seed < 25; seed++)
            {
                var profile = new HeroProfileBuilder().WithParentName("Kaan").Build();
                var run = new Run(new RunSetup(profile, seed) { StartFloor = floor });
                var duel = new Duel(run);
                var pilot = new ChallengePilot(PilotSkill.Perfect, new SeededRandom(seed + 100));
                run.ForceEvent(id);
                run.Start();
                for (int guard = 0; run.Phase == RunPhase.Fighting && guard < 3000; guard++)
                {
                    pilot.Play(duel.NextChallenge().Challenge);
                    duel.Complete();
                }

                if (run.Phase != RunPhase.EnemyDefeated) continue;
                run.NextEncounter();
                if (run.Phase == RunPhase.Crossroads && run.CurrentEvent != null && run.CurrentEvent.Id == id) return run;
            }

            return null;
        }
    }
}
