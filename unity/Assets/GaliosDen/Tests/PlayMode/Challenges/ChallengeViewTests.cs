using System.Collections;
using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Challenges.Lab;
using GaliosDen.Game.Challenges.Views;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>
    /// Every pattern, chain, stagger and minigame played once through the
    /// presenter and its real view, by the autopilot, through the same
    /// gesture path a finger uses. No world: the views must stand on their own.
    /// Any error logged by a view fails the test.
    /// </summary>
    public sealed class ChallengeViewTests
    {
        private GameObject _cameraGo;
        private ChallengePresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt asset missing.");
            _cameraGo = new GameObject("TestCamera");
            var camera = _cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.08f, 0.14f);
            _presenter = ChallengePresenter.Create(art, camera);
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null) Object.Destroy(_presenter.gameObject);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
            Time.timeScale = 1f;
        }

        [Test]
        public void Every_core_challenge_has_its_own_view()
        {
            var random = new SeededRandom(5);
            foreach (var entry in LabCatalog.All)
            {
                var challenge = LabCatalog.Create(entry, 1, TimingProfile.Default, 1, random);
                Assert.That(ChallengeViewRegistry.HasView(challenge.GetType()), Is.True, entry.Name + " falls back to the generic view.");
            }
        }

        [UnityTest]
        public IEnumerator Autopilot_plays_every_challenge_through_its_view()
        {
            yield return PlayAll(PilotSkill.Perfect, new GeneId[0], 4, 11);
        }

        [UnityTest]
        public IEnumerator Autopilot_plays_every_challenge_with_every_perception_gene()
        {
            yield return PlayAll(PilotSkill.Human, LabProfile.Perception, 9, 23);
        }

        [UnityTest]
        public IEnumerator A_novice_misses_without_errors_in_the_views()
        {
            yield return PlayAll(PilotSkill.Novice, new[] { GeneId.Clumsy, GeneId.Paranoid, GeneId.NightBlind }, 15, 37);
        }

        private IEnumerator PlayAll(PilotSkill skill, IReadOnlyList<GeneId> genes, int depth, ulong seed)
        {
            _presenter.Rate = 4f;
            var timing = LabProfile.For(genes);
            var failures = new StringBuilder();
            int judged = 0;
            _presenter.Judged += _ => judged++;
            foreach (var entry in LabCatalog.All)
            {
                var challenge = LabCatalog.Create(entry, depth, timing, LabProfile.Tempo(genes), new SeededRandom(seed++));
                var context = new ChallengeViewContext
                {
                    Genes = genes,
                    Timing = timing,
                    Autopilot = skill,
                    AutopilotRandom = new SeededRandom(seed * 7 + 1),
                    RuleLine = entry.Rule,
                };

                Challenge finished = null;
                System.Action<Challenge> onFinished = c => finished = c;
                _presenter.Finished += onFinished;
                judged = 0;
                float until = Time.realtimeSinceStartup + 20f;
                _presenter.Begin(challenge, context);
                Assert.That(_presenter.CurrentView, Is.Not.Null, entry.Name);
                Assert.That(_presenter.CurrentView, Is.Not.InstanceOf<GenericChallengeView>(), entry.Name);
                while (_presenter.IsPlaying && Time.realtimeSinceStartup < until) yield return null;
                _presenter.Finished -= onFinished;

                if (_presenter.IsPlaying)
                {
                    _presenter.Stop();
                    failures.AppendLine(entry.Name + ": did not finish in time");
                    continue;
                }

                if (finished != challenge) failures.AppendLine(entry.Name + ": Finished was not raised");
                if (!challenge.IsDone) failures.AppendLine(entry.Name + ": not done");
                if (challenge.Verdicts.Count == 0) failures.AppendLine(entry.Name + ": no verdict");
                if (judged != challenge.Verdicts.Count) failures.AppendLine(entry.Name + ": raised " + judged + " of " + challenge.Verdicts.Count + " verdicts");
                if (skill.MistakeChance == 0 && skill.TimingNoise == 0 && challenge.Verdicts.Count > 0 && !challenge.Verdicts[challenge.Verdicts.Count - 1].Landed && entry.Kind != LabKind.Stagger)
                    failures.AppendLine(entry.Name + ": the perfect pilot failed (" + challenge.Verdicts[challenge.Verdicts.Count - 1] + ")");
            }

            // Let the last view retire before the next test tears the presenter down.
            yield return Real(0.5f);
            Assert.That(failures.Length, Is.EqualTo(0), failures.ToString());
        }

        private static IEnumerator Real(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        [UnityTest]
        public IEnumerator A_tap_at_the_impact_parries_perfectly()
        {
            var challenge = (RingStrike)PatternFactory.Create(PatternId.Strike, PatternContext.Basic(1.0), new SeededRandom(1));
            var verdicts = new List<ChallengeVerdict>();
            _presenter.Judged += verdicts.Add;
            _presenter.Paused = true;
            _presenter.Begin(challenge, ChallengeViewContext.Bare());
            yield return null;

            while (challenge.Elapsed < challenge.ImpactTime - 1e-6)
            {
                _presenter.Step((float)System.Math.Min(1.0 / 60, challenge.ImpactTime - challenge.Elapsed));
                yield return null;
            }

            _presenter.Gestures.Inject(PlayerAction.Press(0, -0.3));
            _presenter.Step(0.04f);
            _presenter.Gestures.Inject(PlayerAction.Release(0, -0.3));
            yield return null;

            Assert.That(verdicts.Count, Is.EqualTo(1));
            Assert.That(verdicts[0].Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdicts[0].Defense, Is.EqualTo(DefenseKind.Parry));
            Assert.That(_presenter.IsPlaying, Is.False);
        }

        /// <summary>Holds a finger on the challenge, pauses as the pause sheet does, and comes back without the finger.</summary>
        private IEnumerator HoldPauseAndComeBackWithoutTheFinger(float hold)
        {
            yield return null;
            _presenter.Gestures.SimulateForgottenFinger(new Vector2(0f, -300f));
            _presenter.Gestures.Listening = false;
            _presenter.Step(hold);
            yield return null;
            yield return null;
            _presenter.Gestures.Listening = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator A_chain_held_when_the_game_paused_is_let_go_after_it()
        {
            var haul = new ChainHaul(new MinigameContext(1, 1.0, TimingProfile.Default), new SeededRandom(4));
            _presenter.Paused = true;
            _presenter.Begin(haul, ChallengeViewContext.Bare());
            yield return HoldPauseAndComeBackWithoutTheFinger(0.3f);

            Assert.That(haul.IsHolding, Is.False, "Nobody holds the chain after the pause.");
            double tension = haul.Tension;
            Assert.That(tension, Is.GreaterThan(0), "The chain was held before it.");
            _presenter.Step(0.1f);
            Assert.That(haul.Tension, Is.LessThan(tension));
        }

        [UnityTest]
        public IEnumerator A_pause_does_not_answer_a_braced_charge()
        {
            var charge = (ChargeAttack)PatternFactory.Create(PatternId.Charge, PatternContext.Basic(1.0), new SeededRandom(6));
            _presenter.Paused = true;
            _presenter.Begin(charge, ChallengeViewContext.Bare());
            yield return HoldPauseAndComeBackWithoutTheFinger(0.3f);

            Assert.That(charge.Verdicts.Count, Is.EqualTo(0), "Letting go is the parry; a call must not make it.");
            Assert.That(charge.IsHolding, Is.True);

            // The player takes hold again and lets go on the line.
            _presenter.Step((float)(charge.ImpactTime - charge.Elapsed));
            _presenter.Gestures.Inject(PlayerAction.Press());
            _presenter.Gestures.Inject(PlayerAction.Release());
            Assert.That(charge.Verdicts.Count, Is.EqualTo(1));
            Assert.That(charge.Verdicts[0].Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [UnityTest]
        public IEnumerator A_swipe_dodges_and_a_heavy_tap_is_a_whiff()
        {
            var heavy = PatternFactory.Create(PatternId.Heavy, PatternContext.Basic(1.0), new SeededRandom(2));
            _presenter.Paused = true;
            _presenter.Begin(heavy, ChallengeViewContext.Bare());
            _presenter.Step(0.98f);
            _presenter.Gestures.Inject(PlayerAction.Press());
            _presenter.Gestures.Inject(PlayerAction.Release());
            yield return null;
            Assert.That(heavy.Verdicts.Count, Is.EqualTo(1));
            Assert.That(heavy.Verdicts[0].Landed, Is.False, "A Heavy Slam cannot be parried.");

            var strike = PatternFactory.Create(PatternId.Strike, PatternContext.Basic(1.0), new SeededRandom(3));
            _presenter.Begin(strike, ChallengeViewContext.Bare());
            _presenter.Step(0.97f);
            _presenter.Gestures.Inject(PlayerAction.Swipe(SwipeDirection.Left, 0, -0.3));
            yield return null;
            Assert.That(strike.Verdicts.Count, Is.EqualTo(1));
            Assert.That(strike.Verdicts[0].Defense, Is.EqualTo(DefenseKind.Dodge));
            Assert.That(_presenter.CurrentView, Is.Null);
        }

        [UnityTest]
        public IEnumerator Views_are_pooled_per_challenge_type()
        {
            _presenter.Rate = 6f;
            var first = PatternFactory.Create(PatternId.Strike, PatternContext.Basic(0.6), new SeededRandom(4));
            _presenter.Begin(first, new ChallengeViewContext { Autopilot = PilotSkill.Perfect, AutopilotRandom = new SeededRandom(1) });
            var view = _presenter.CurrentView;
            while (_presenter.IsPlaying) yield return null;
            yield return Real(0.5f); // the view retires into the pool

            var second = PatternFactory.Create(PatternId.Twin, PatternContext.Basic(0.6), new SeededRandom(5));
            _presenter.Begin(second, new ChallengeViewContext { Autopilot = PilotSkill.Perfect, AutopilotRandom = new SeededRandom(2) });
            Assert.That(_presenter.CurrentView, Is.SameAs(view));
            while (_presenter.IsPlaying) yield return null;
            Assert.That(second.Verdicts.Count, Is.EqualTo(2));
        }
    }
}
