using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>
    /// What a blow sounds like. The steel speaks; the oud does not ring on
    /// every answer: a Good one has no note, a row of Perfects a quiet one on
    /// every third, and the tick of a parry stays under the blows.
    /// </summary>
    public sealed class BlowSoundTests
    {
        private const string Oud = "Oud";

        private GameObject _cameraGo;
        private GameObject _soundGo;
        private ChallengePresenter _presenter;
        private SoundBank _bank;

        [SetUp]
        public void SetUp()
        {
            _cameraGo = new GameObject("TestCamera");
            _presenter = ChallengePresenter.Create(Resources.Load<GameArt>("GameArt"), _cameraGo.AddComponent<Camera>());
            _presenter.Paused = true;
            _soundGo = new GameObject("Sound");
            _bank = _soundGo.AddComponent<SoundBank>();
            _bank.Initialise(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null) Object.Destroy(_presenter.gameObject);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
            if (_soundGo != null) Object.Destroy(_soundGo);
            AudioListener.volume = 1f;
            Time.timeScale = 1f;
        }

        /// <summary>The one-shots started since the last call, by name.</summary>
        private List<(string Name, float Volume)> Heard()
        {
            var heard = new List<(string, float)>();
            foreach (var source in _soundGo.GetComponents<AudioSource>())
            {
                if (source.loop || source.clip == null) continue;
                heard.Add((source.clip.name, source.volume));
                source.Stop();
                source.clip = null;
            }

            return heard;
        }

        private ChallengeViewContext Context(int row)
        {
            var context = ChallengeViewContext.Bare();
            context.Sound = _bank;
            context.PerfectsInARow = row;
            return context;
        }

        private List<(string Name, float Volume)> Parry(double early, int row)
        {
            var strike = (RingStrike)PatternFactory.Create(PatternId.Strike, PatternContext.Basic(1.0), new SeededRandom(1));
            _presenter.Begin(strike, Context(row));
            _presenter.Step((float)(strike.ImpactTime - early));
            Heard();
            _presenter.Gestures.Inject(PlayerAction.Press(0, -0.3));
            _presenter.Gestures.Inject(PlayerAction.Release(0, -0.3));
            Assert.That(strike.Verdicts.Count, Is.EqualTo(1));
            return Heard();
        }

        [UnityTest]
        public IEnumerator A_Good_parry_is_one_soft_tick_and_no_note()
        {
            yield return new WaitForSecondsRealtime(1f);
            var heard = Parry(Balance.PerfectWindow + 0.02, 0);
            Assert.That(heard.Count(h => h.Name == Oud), Is.EqualTo(0), "a normal answer has no note");
            var ticks = heard.Where(h => h.Name.StartsWith("Tink")).ToList();
            Assert.That(ticks.Count, Is.EqualTo(1));
            Assert.That(ticks[0].Volume, Is.LessThanOrEqualTo(0.42f), "the tick stays under the blows");
        }

        [UnityTest]
        public IEnumerator A_row_of_Perfects_sings_on_every_third_and_softly()
        {
            var sung = new List<int>();
            for (int row = 0; row < 9; row++)
            {
                yield return new WaitForSecondsRealtime(0.5f); // the room the sounds share is empty again
                foreach (var (name, volume) in Parry(0, row))
                {
                    if (name != Oud) continue;
                    sung.Add(row + 1);
                    Assert.That(volume, Is.LessThanOrEqualTo(0.4f), "a row's note is an accent, not a bell");
                }
            }

            Assert.That(sung, Is.EqualTo(new[] { 3, 6, 9 }));
        }

        [UnityTest]
        public IEnumerator A_chain_of_Good_slashes_has_no_notes()
        {
            var chain = new AttackChain(AttackChainStyle.Light, PatternContext.Basic(1.0), new SeededRandom(3));
            _presenter.Begin(chain, Context(0));
            Heard();
            double late = (chain.Windows.PerfectLate + chain.Windows.GoodLate) * 0.5;
            var heard = new List<(string Name, float Volume)>();
            for (int beat = 0; beat < chain.BeatTimes.Count; beat++)
            {
                _presenter.Step((float)(chain.BeatTimes[beat] + late - chain.Elapsed));
                _presenter.Gestures.Inject(PlayerAction.Swipe(chain.ExpectedSwipes[beat]));
                Assert.That(chain.Results[beat], Is.EqualTo(StrikeJudgement.Good).Or.EqualTo(StrikeJudgement.Late));
                heard.AddRange(Heard());
                yield return null;
            }

            Assert.That(heard.Count(h => h.Name == Oud), Is.EqualTo(0), "blows in a row are steel, not a scale");
            Assert.That(heard.Count(h => h.Name.StartsWith("Hit")), Is.GreaterThan(0), "the steel is still heard");
        }
    }
}
