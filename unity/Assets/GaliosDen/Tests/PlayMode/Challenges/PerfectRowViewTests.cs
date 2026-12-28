using System.Collections;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>
    /// What the presenter says about a run of Perfects and about a touch that
    /// comes too soon. No world: the words and marks alone.
    /// </summary>
    public sealed class PerfectRowViewTests
    {
        private GameObject _cameraGo;
        private ChallengePresenter _presenter;
        private JudgementPopups _words;

        [SetUp]
        public void SetUp()
        {
            _cameraGo = new GameObject("TestCamera");
            _presenter = ChallengePresenter.Create(Resources.Load<GameArt>("GameArt"), _cameraGo.AddComponent<Camera>());
            _presenter.Paused = true;
            _words = _presenter.GetComponentInChildren<JudgementPopups>(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null) Object.Destroy(_presenter.gameObject);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
            Time.timeScale = 1f;
        }

        private static RingStrike Strike(PatternId pattern = PatternId.Strike) =>
            (RingStrike)PatternFactory.Create(pattern, PatternContext.Basic(1.0), new SeededRandom(1));

        private void Tap() => _presenter.Gestures.SimulateTap(new Vector2(0f, -300f));

        /// <summary>One strike, answered <paramref name="early"/> seconds before its impact.</summary>
        private void Answer(double early, int? row = null)
        {
            var strike = Strike();
            var context = ChallengeViewContext.Bare();
            context.PerfectsInARow = row;
            _presenter.Begin(strike, context);
            _presenter.Step((float)(strike.ImpactTime - early));
            _presenter.Gestures.Inject(PlayerAction.Press(0, -0.3));
            _presenter.Gestures.Inject(PlayerAction.Release(0, -0.3));
            Assert.That(strike.Verdicts.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator The_count_shows_from_the_third_Perfect_on_and_breaks_with_the_next_Good()
        {
            Answer(0);
            Answer(0);
            Assert.That(_words.RowShown, Is.EqualTo(0), "two in a row are not a run yet");
            Answer(0);
            Assert.That(_words.RowShown, Is.EqualTo(3));
            Assert.That(_words.RowBroken, Is.False);
            yield return null;
            Answer(0);
            Assert.That(_words.RowShown, Is.EqualTo(4));

            Answer(Balance.PerfectWindow + 0.02);
            Assert.That(_words.RowShown, Is.EqualTo(4), "the broken count is the one the row had reached");
            Assert.That(_words.RowBroken, Is.True);
            Answer(0);
            Assert.That(_words.RowShown, Is.EqualTo(0), "a new row starts from one");
        }

        [UnityTest]
        public IEnumerator The_run_s_own_count_goes_on_from_one_fight_to_the_next()
        {
            Answer(0, row: 9);
            Assert.That(_words.RowShown, Is.EqualTo(10));
            yield return null;
            Answer(0, row: 0);
            Assert.That(_words.RowShown, Is.EqualTo(0), "a run that counts none shows none");
        }

        [UnityTest]
        public IEnumerator A_touch_while_the_tell_is_up_says_too_soon_once_and_costs_nothing()
        {
            var strike = Strike();
            var context = ChallengeViewContext.Bare();
            context.TellLead = 0.3f; // worn gear: the tell shows earlier
            _presenter.Begin(strike, context);
            _presenter.Step(0.1f);
            Assert.That(strike.Elapsed, Is.EqualTo(0), "the tell is up, the attack has not started");
            Tap();
            Assert.That(_words.NoteShown, Is.EqualTo("TOO SOON"));
            _words.Clear();
            Tap();
            Assert.That(_words.NoteShown, Is.Null, "once for an attack is enough");
            Assert.That(strike.Verdicts.Count, Is.EqualTo(0));

            _presenter.Step(0.21f);
            _presenter.Step((float)(strike.ImpactTime - strike.Elapsed));
            Tap();
            Assert.That(strike.Verdicts[0].Judgement, Is.EqualTo(StrikeJudgement.Perfect), "the early touch cost nothing");
            yield return null;
        }

        [UnityTest]
        public IEnumerator A_touch_between_the_rings_of_a_Twin_Strike_says_too_soon()
        {
            var twin = Strike(PatternId.Twin);
            _presenter.Begin(twin, ChallengeViewContext.Bare());
            _presenter.Step((float)twin.ImpactTime);
            Tap();
            Assert.That(twin.Verdicts.Count, Is.EqualTo(1));
            Assert.That(twin.IsBetweenRings, Is.True);
            Assert.That(_words.NoteShown, Is.Null);
            Tap();
            Assert.That(_words.NoteShown, Is.EqualTo("TOO SOON"));
            Assert.That(twin.Verdicts.Count, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator A_touch_before_the_attack_begins_says_too_soon_and_nothing_else()
        {
            Tap();
            Assert.That(_words.NoteShown, Is.Null, "between fights a touch says nothing");
            _presenter.HearEarly(true, null, null);
            Tap();
            Assert.That(_words.NoteShown, Is.EqualTo("TOO SOON"));
            _presenter.HearEarly(false, null, null);
            Assert.That(_presenter.Gestures.Listening, Is.False);
            yield return null;
        }
    }
}
