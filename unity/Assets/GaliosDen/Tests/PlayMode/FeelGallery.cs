using System;
using System.Collections;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Stills of a fight's feedback in a real descent, answered by hand: the
    /// count of a run of Perfects at its three steps and as it breaks, and TOO
    /// SOON. Written to unity/Gallery as feel-*. Only runs when GALIOS_GALLERY
    /// is set.
    /// </summary>
    public sealed class FeelGallery
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Row_at_390x844() => Row(780, 1688, "en");

        [UnityTest]
        public IEnumerator Row_at_390x664() => Row(780, 1328, "tr");

        [UnityTest]
        public IEnumerator Row_at_1080x1920() => Row(1080, 1920, "tr");

        private static IEnumerator Row(int width, int height, string language)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");
            string size = width + "x" + height + "-" + language;
            UiHarness.Language = language;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            c.Hall.DescendPage.Choose(GameModeId.Bloodline);
            c.Hall.PressDescend();

            yield return Answer(director, 0, 2);
            yield return Shot(director, "feel-row-3-" + size, 0.16f);
            yield return Answer(director, 0, 5);
            yield return Shot(director, "feel-row-6-" + size, 0.16f);
            yield return Answer(director, 0, 9);
            yield return Shot(director, "feel-row-10-" + size, 0.16f);
            yield return Answer(director, Balance.PerfectWindow + 0.03, 12);
            yield return Shot(director, "feel-row-broken-" + size, 0.22f);

            // The enemy squares up again: a finger that comes now is told so.
            var challenges = director.Challenges;
            float until = Time.realtimeSinceStartup + 40f;
            var words = challenges.GetComponentInChildren<JudgementPopups>(true);
            while (Time.realtimeSinceStartup < until && words.NoteShown == null)
            {
                if (!challenges.IsPlaying) challenges.Gestures.SimulateTap(new Vector2(60f, -300f));
                else if (!challenges.Paused) challenges.Rate = 4f;
                yield return null;
            }

            Assert.That(words.NoteShown, Is.EqualTo("TOO SOON"));
            challenges.Rate = 1f;
            yield return Shot(director, "feel-too-soon-" + size, 0.1f);
        }

        [UnityTest]
        public IEnumerator Numbers_at_390x844() => Numbers(780, 1688, "en");

        [UnityTest]
        public IEnumerator Numbers_at_390x664() => Numbers(780, 1328, "tr");

        [UnityTest]
        public IEnumerator Numbers_at_1080x1920() => Numbers(1080, 1920, "tr");

        /// <summary>The slash chain's numbers, and a stagger's as the finisher lands and as it has summed the row.</summary>
        private static IEnumerator Numbers(int width, int height, string language)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");
            string size = width + "x" + height + "-" + language;
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                family.Language = language;
                family.TutorialDone = true;
            };
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 1f, seed: 7);
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            yield return null;
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            int chain = 0;
            int finishers = 0;
            bool heard = false;
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until && finishers < 1)
            {
                if (!heard && director.Duel != null)
                {
                    heard = true;
                    director.Duel.EventRaised += e =>
                    {
                        if (e.Kind == DuelEventKind.EnemyHit && e.Source == BlowSource.Finisher) finishers++;
                    };
                }

                if (chain < 3 && director.Challenges.Current is AttackChain beats && beats.Verdicts.Count > chain)
                {
                    chain = beats.Verdicts.Count;
                    yield return Shot(director, "feel-chain-" + chain + "-" + size, 0.2f);
                }

                yield return null;
            }

            Assert.That(finishers, Is.GreaterThan(0), "no stagger came");
            yield return Shot(director, "feel-finisher-" + size, 0.38f);
            yield return Shot(director, "feel-finisher-sum-" + size, 0.35f);
        }

        /// <summary>Waits for a ring, sets the run's count and answers it <paramref name="early"/> seconds before the impact.</summary>
        private static IEnumerator Answer(GameDirector director, double early, int row)
        {
            var challenges = director.Challenges;
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && !(challenges.IsPlaying && challenges.Current is RingStrike s && s.Pattern == PatternId.Strike && s.Elapsed < 0.1))
            {
                if (director.Run != null)
                {
                    director.Run.CountJudgement(StrikeJudgement.Good);
                    for (int i = 0; i < row; i++) director.Run.CountJudgement(StrikeJudgement.Perfect);
                }

                challenges.Rate = challenges.IsPlaying ? 4f : 1f;
                yield return null;
            }

            challenges.Rate = 1f;
            var strike = challenges.Current as RingStrike;
            Assert.That(strike, Is.Not.Null, "no strike came");
            while (challenges.IsPlaying && strike.Elapsed < 0.4) yield return null;
            challenges.Paused = true;
            challenges.Step((float)(strike.ImpactTime - early - strike.Elapsed));
            challenges.Gestures.SimulateTap(new Vector2(60f, -300f));
            challenges.Paused = false;
        }

        private static IEnumerator Shot(GameDirector director, string name, float after)
        {
            yield return UiHarness.Wait(after);
            yield return UiHarness.Capture(name);
        }
    }
}
