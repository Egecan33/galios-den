using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Challenges.Lab;
using GaliosDen.Game.Gestures;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// Every fight pattern, the chains, the stagger and every event room,
    /// answered with keys alone and with a pad alone, by hands as slow and as
    /// inexact as a person's.
    /// </summary>
    public sealed class KeyFightTests
    {
        private GameObject _cameraGo;
        private ChallengePresenter _presenter;
        private FakeKeys _keys;
        private FakePad _pad;
        private int _rate;
        private int _sync;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return NoGame.Left();
            var art = Resources.Load<GameArt>("GameArt");
            _cameraGo = new GameObject("TestCamera");
            var camera = _cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            _presenter = ChallengePresenter.Create(art, camera);
            _rate = Application.targetFrameRate;
            _sync = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            Controls.Reset();
            _keys = new FakeKeys();
            _pad = new FakePad();
            Controls.Keys = _keys;
            Controls.Pad = _pad;
            // Sixty even frames a second, as fast as the machine makes them: minutes of fighting in seconds.
            Time.captureDeltaTime = 1f / 60f;
            Controls.Clock = () => Time.time;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Application.targetFrameRate = _rate;
            QualitySettings.vSyncCount = _sync;
            Controls.Reset();
            if (_presenter != null) Object.Destroy(_presenter.gameObject);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_pattern_and_room_is_answered_at_least_Good([Values] Hands hands)
        {
            var failures = new StringBuilder();
            float real = Time.realtimeSinceStartup, clock = Time.time;
            foreach (int depth in new[] { 1, 10 })
            {
                foreach (var entry in LabCatalog.All)
                {
                    int played = 0;
                    for (ulong seed = 1; seed <= 24 && played < 2; seed++)
                    {
                        System.Func<Challenge> make = () => LabCatalog.Create(entry, depth, TimingProfile.Default, 1, new SeededRandom(seed * 31 + (ulong)depth));
                        if (!KeyPlayer.AFingerLandsIt(make, seed * 7 + 1)) continue;
                        played++;
                        var challenge = make();
                        _presenter.Begin(challenge, new ChallengeViewContext { RuleLine = entry.Rule });
                        var player = new KeyPlayer(hands, _keys, _pad, seed * 7 + 1);
                        var gestures = _presenter.Gestures;
                        player.Meet(challenge, _presenter.CurrentView, () => gestures.KeySpot, () => gestures.KeyCursor(out var at) ? at : Vector2.zero);
                        float until = Time.time + 40f;
                        while (_presenter.IsPlaying && Time.time < until)
                        {
                            player.Play();
                            yield return null;
                        }

                        if (_presenter.IsPlaying) _presenter.Stop();
                        player.LetGo();
                        float rest = Time.time + 0.12f;
                        while (Time.time < rest) yield return null;
                        if (challenge.Verdicts.Count == 0 || challenge.Verdicts.Any(v => !v.Landed))
                            failures.AppendLine($"{entry.Name} at depth {depth}, seed {seed}: {string.Join(" ", challenge.Verdicts.Select(v => v.Judgement))}");
                    }

                    if (played < 2) failures.AppendLine($"{entry.Name} at depth {depth}: only {played} fair ones found");
                }
            }

            Debug.Log($"KeyFight {hands}: {Time.time - clock:0} s of fights in {Time.realtimeSinceStartup - real:0} s");
            Assert.That(failures.ToString(), Is.Empty);
        }
    }
}
