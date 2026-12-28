using System.Collections;
using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>
    /// The games that speak by sound (Chant, the Shadow's hidden ring, the
    /// anvil's count-in, Brew's flasks, the winch): the music and ambience step
    /// back while they listen and come back after, and each one can be won with
    /// the game muted by watching the cues' twins on screen alone.
    /// </summary>
    public sealed class SoundGameTests
    {
        private const double Frame = 1.0 / 120.0;

        private GameObject _cameraGo;
        private GameObject _soundGo;
        private ChallengePresenter _presenter;
        private SoundBank _bank;

        [SetUp]
        public void SetUp()
        {
            // A director left by an earlier test would answer SOUND ON for this class's own sound bank.
            if (GaliosDen.Game.Flow.GameDirector.Current != null) Object.DestroyImmediate(GaliosDen.Game.Flow.GameDirector.Current.gameObject);
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt asset missing.");
            _cameraGo = new GameObject("TestCamera");
            var camera = _cameraGo.AddComponent<Camera>();
            _presenter = ChallengePresenter.Create(art, camera);
            _soundGo = new GameObject("Sound");
            _bank = _soundGo.AddComponent<SoundBank>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null) Object.Destroy(_presenter.gameObject);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
            if (_soundGo != null) Object.Destroy(_soundGo);
            AudioListener.volume = 1f;
        }

        private ChallengeViewContext Context(params GeneId[] genes) =>
            new ChallengeViewContext { Sound = _bank, Timing = TimingProfile.Default, Genes = genes };

        // ---------- The duck ----------

        [UnityTest]
        public IEnumerator The_music_and_ambience_step_back_while_a_game_listens_and_return_after()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            if (!File.Exists(Path.Combine(folder, "crypt" + MusicPlayer.Extension))) Assert.Ignore("no crypt track in StreamingAssets/Music");

            _bank.Initialise(false);
            _bank.Music.Play(MusicKeys.For(Core.World.BiomeId.Crypt));
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !_bank.Music.Playing) yield return null;
            Assert.That(_bank.Music.Playing, Is.True, "the crypt track never arrived");
            yield return Real(MusicPlayer.FadeSeconds + 2.8f); // the track fades in, the ambience settles under it

            float music = MusicVolume(), ambience = AmbienceVolume();
            Assert.That(music, Is.EqualTo(MusicPlayer.Volume).Within(0.02f));

            var chant = PatternFactory.Create(PatternId.Chant, PatternContext.Basic(1.0), new SeededRandom(21));
            var context = Context();
            context.Autopilot = PilotSkill.Perfect;
            context.AutopilotRandom = new SeededRandom(3);
            _presenter.Begin(chant, context);
            yield return Real(SoundBank.DuckDownSeconds + 0.2f);
            Assert.That(_presenter.IsPlaying, Is.True, "the chant should still be playing");
            Assert.That(_bank.Listening, Is.True);
            Assert.That(MusicVolume(), Is.EqualTo(music * SoundBank.DuckLevel).Within(0.02f), "the music steps back to a quarter");
            Assert.That(AmbienceVolume(), Is.EqualTo(ambience * SoundBank.DuckLevel).Within(0.02f), "the ambience steps back to a quarter");

            while (_presenter.IsPlaying) yield return null;
            Assert.That(_bank.Listening, Is.False, "the game stopped listening when it ended");
            yield return Real(SoundBank.DuckUpSeconds + 0.3f);
            Assert.That(MusicVolume(), Is.EqualTo(music).Within(0.02f), "the music came back");
            Assert.That(AmbienceVolume(), Is.EqualTo(ambience).Within(0.02f), "the ambience came back");
        }

        [UnityTest]
        public IEnumerator A_plain_ring_does_not_duck_the_music()
        {
            _bank.Initialise(false);
            var strike = PatternFactory.Create(PatternId.Strike, PatternContext.Basic(1.0), new SeededRandom(2));
            _presenter.Paused = true;
            _presenter.Begin(strike, Context());
            yield return null;
            Assert.That(_bank.Listening, Is.False);
            _presenter.Stop();
        }

        private float MusicVolume()
        {
            float loudest = 0f;
            foreach (var source in _soundGo.GetComponents<AudioSource>())
                if (source.loop && source.clip != null && source.clip.name != "Cellar") loudest = Mathf.Max(loudest, source.volume);
            return loudest;
        }

        private float AmbienceVolume()
        {
            foreach (var source in _soundGo.GetComponents<AudioSource>())
                if (source.clip != null && source.clip.name == "Cellar") return source.volume;
            return 0f;
        }

        // ---------- Muted: won by the eyes ----------

        [UnityTest]
        public IEnumerator Chant_is_won_muted_by_watching_the_drums_flare()
        {
            _bank.Initialise(true);
            var chant = (ChantAttack)PatternFactory.Create(PatternId.Chant, PatternContext.Basic(1.0), new SeededRandom(11));
            Begin(chant, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True, "a muted sound game says so");
            var view = _presenter.CurrentView;

            while (chant.Phase == ChantPhase.Demo) yield return Tick();
            var pulses = new List<CuePulse>(view.CuePulses);
            Assert.That(pulses.Count, Is.EqualTo(chant.BeatCount), "every drum stroke showed");
            Assert.That(pulses[0].Kind, Is.EqualTo(1), "the opening dum is marked apart");

            yield return Until(chant, chant.Elapsed + 0.25);
            double anchor = chant.Elapsed;
            Tap();
            for (int i = 1; i < pulses.Count; i++)
            {
                yield return Until(chant, anchor + (pulses[i].At - pulses[0].At));
                Tap();
            }

            yield return Finish(chant);
            AssertWon(chant);
        }

        [UnityTest]
        public IEnumerator A_shadow_ring_is_parried_muted_on_the_fourth_ripple()
        {
            _bank.Initialise(true);
            var ring = (RingStrike)PatternFactory.Create(PatternId.Shadow, PatternContext.Basic(1.0), new SeededRandom(3));
            Assert.That(ring.HidesAfter.HasValue, Is.True);
            Begin(ring, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True);
            var view = _presenter.CurrentView;

            // Three teks ripple out of the target; the fourth beat, a beat later, is the impact.
            while (view.CuePulses.Count < 3 && _presenter.IsPlaying) yield return Tick();
            var p = view.CuePulses;
            double unit = (p[2].At - p[0].At) / 2.0;
            yield return Until(ring, p[2].At + unit);
            Tap();
            yield return Finish(ring);
            AssertWon(ring);
        }

        // ---------- Shadow Strike is a game for the ear ----------

        private int _lastCuePulses;

        /// <summary>Plays a Shadow ring to its impact; returns the beat ripples it drew (the presenter's view is a RingStrikeView).</summary>
        private IEnumerator ShadowRipples(ChallengeViewContext context, System.Action<int> result, System.Action<int> onBeat = null)
        {
            var ring = (RingStrike)PatternFactory.Create(PatternId.Shadow, PatternContext.Basic(1.0), new SeededRandom(3));
            Begin(ring, context);
            var view = (GaliosDen.Game.Challenges.Views.RingStrikeView)_presenter.CurrentView;
            int before = view.Ripples;
            int beats = 0;
            double unit = ring.RingWindup / 4.0;
            while (_presenter.IsPlaying && ring.Elapsed < ring.RingStartedAt + ring.RingWindup + 0.05)
            {
                yield return Tick();
                int now = ring.Elapsed < ring.RingStartedAt ? 0 : (int)((ring.Elapsed - ring.RingStartedAt) / unit);
                if (now > beats)
                {
                    beats = now;
                    onBeat?.Invoke(beats);
                }
            }

            result(view.Ripples - before);
            _lastCuePulses = view.CuePulses.Count;
            _presenter.Stop();
        }

        [UnityTest]
        public IEnumerator A_shadow_ring_with_the_sound_on_shows_no_ripples()
        {
            _bank.Initialise(false);
            AudioListener.volume = 1f;
            int ripples = -1;
            yield return ShadowRipples(Context(), n => ripples = n);
            Assert.That(ripples, Is.Zero, "with the sound on, no Tone-Deaf and the switch off the Shadow is played by ear");
            Assert.That(_lastCuePulses, Is.Zero);
        }

        [UnityTest]
        public IEnumerator A_shadow_ring_ripples_when_the_player_cannot_hear_it_or_asks_for_it()
        {
            _bank.Initialise(true);
            int muted = 0;
            yield return ShadowRipples(Context(), n => muted = n);
            Assert.That(muted, Is.GreaterThanOrEqualTo(3), "muted: the three teks (and the dum, if drawn before the ring resolves) ripple");

            _bank.SetMuted(false);
            AudioListener.volume = 0f;
            int silent = 0;
            yield return ShadowRipples(Context(), n => silent = n);
            Assert.That(silent, Is.GreaterThanOrEqualTo(3), "the volume at zero counts as muted");
            AudioListener.volume = 1f;

            int toneDeaf = 0;
            yield return ShadowRipples(Context(GeneId.ToneDeaf), n => toneDeaf = n);
            Assert.That(toneDeaf, Is.GreaterThanOrEqualTo(3), "a Tone-Deaf heir hears no drum, so the beats show");

            _bank.VisualCues = true;
            int asked = 0;
            yield return ShadowRipples(Context(), n => asked = n);
            Assert.That(asked, Is.GreaterThanOrEqualTo(3), "Visual sound cues shows them with the sound on");
            _bank.VisualCues = false;
        }

        [UnityTest]
        public IEnumerator Muting_mid_ring_brings_the_ripples_at_once()
        {
            _bank.Initialise(false);
            AudioListener.volume = 1f;
            int ripples = 0;
            // Two beats heard, then the sound goes off: the last two beats ripple.
            yield return ShadowRipples(Context(), n => ripples = n, beat =>
            {
                if (beat == 2) _bank.SetMuted(true);
            });
            Assert.That(ripples, Is.InRange(1, 2), "only the beats after the mute ripple");
        }

        [UnityTest]
        public IEnumerator The_anvil_is_won_muted_from_the_count_in_rings()
        {
            _bank.Initialise(true);
            var temper = new Temper(new MinigameContext(1, 1.0, TimingProfile.Default));
            Begin(temper, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True);
            var view = _presenter.CurrentView;

            while (view.CuePulses.Count < 2) yield return Tick();
            double one = view.CuePulses[0].At, two = view.CuePulses[1].At, beat = two - one;
            for (int k = 1; k <= 8; k++)
            {
                yield return Until(temper, two + k * beat);
                Tap();
            }

            yield return Finish(temper);
            AssertWon(temper);
        }

        [UnityTest]
        public IEnumerator Brew_is_won_muted_from_the_flasks_flaring()
        {
            _bank.Initialise(true);
            var brew = new Brew(new MinigameContext(1, 1.0, TimingProfile.Default), new SeededRandom(8));
            Begin(brew, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True);
            var view = _presenter.CurrentView;

            while (brew.IsShowing) yield return Tick();
            var flasks = new List<int>();
            foreach (var pulse in view.CuePulses) flasks.Add(pulse.Kind);
            Assert.That(flasks.Count, Is.EqualTo(brew.Sequence.Count), "every flask that sang also flared");

            foreach (int flask in flasks)
            {
                yield return Until(brew, brew.Elapsed + 0.2);
                var at = Brew.FlaskPosition(flask);
                _presenter.Gestures.Inject(PlayerAction.Press(at.X, at.Y));
                _presenter.Step((float)Frame);
                _presenter.Gestures.Inject(PlayerAction.Release(at.X, at.Y));
            }

            yield return Finish(brew);
            AssertWon(brew);
        }

        [UnityTest]
        public IEnumerator The_chest_is_hauled_muted_by_the_needle_and_the_bubbles()
        {
            _bank.Initialise(true);
            var haul = new ChainHaul(new MinigameContext(1, 1.0, TimingProfile.Default), new SeededRandom(4));
            Begin(haul, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True);
            var theme = _presenter.Perception.Theme;
            Image needle = null;
            var bubbles = new List<Image>();
            foreach (var image in _presenter.Stage.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Needle") needle = image;
                else if (image.name.StartsWith("Bubble")) bubbles.Add(image);
            }

            Assert.That(needle, Is.Not.Null);
            bool holding = false;
            yield return Tick();
            while (_presenter.IsPlaying)
            {
                bool red = needle.color == theme.Danger;
                bool warned = bubbles.Exists(b => b.gameObject.activeInHierarchy && b.color.a > 0.05f);
                bool want = !red && !warned;
                if (want != holding)
                {
                    holding = want;
                    _presenter.Gestures.Inject(want ? PlayerAction.Press(0, PatternTuning.ThumbY) : PlayerAction.Release(0, PatternTuning.ThumbY));
                }

                yield return Tick();
            }

            AssertWon(haul);
        }

        [UnityTest]
        public IEnumerator Under_tone_deaf_the_drum_stays_silent_but_its_flares_stay()
        {
            _bank.Initialise(false);
            var chant = (ChantAttack)PatternFactory.Create(PatternId.Chant, PatternContext.Basic(1.0), new SeededRandom(5));
            Begin(chant, Context(GeneId.ToneDeaf));
            Assert.That(_presenter.Perception.ToneDeaf, Is.True);
            Assert.That(_presenter.SoundNotice.Visible, Is.False, "a Tone-Deaf heir hears no beats: no offer to turn them on");
            while (chant.Phase == ChantPhase.Demo)
            {
                yield return Tick();
                foreach (var source in _soundGo.GetComponents<AudioSource>())
                {
                    bool drum = source.isPlaying && source.clip != null && (source.clip.name == "Dum" || source.clip.name == "Tek");
                    Assert.That(drum, Is.False, "a drum sounded for a Tone-Deaf heir");
                }
            }

            Assert.That(_presenter.CurrentView.CuePulses.Count, Is.EqualTo(chant.BeatCount), "the flares stay");
            Assert.That(_bank.Muffle, Is.EqualTo(0f), "the muffle is the standing senses' (SenseWatch), untouched here");
            _presenter.Stop();
        }

        [UnityTest]
        public IEnumerator Sound_on_from_the_notice_unmutes()
        {
            _bank.Initialise(true);
            var temper = new Temper(new MinigameContext(1, 1.0, TimingProfile.Default));
            Begin(temper, Context());
            Assert.That(_presenter.SoundNotice.Visible, Is.True);
            _presenter.SoundNotice.Press();
            yield return null;
            Assert.That(_bank.Muted, Is.False);
            Assert.That(AudioListener.volume, Is.GreaterThan(0f));
            Assert.That(_presenter.SoundNotice.Visible, Is.False);
            _presenter.Stop();
        }

        // ---------- Helpers ----------

        private void Begin(Challenge challenge, ChallengeViewContext context)
        {
            _presenter.Paused = true;
            _presenter.Begin(challenge, context);
        }

        private IEnumerator Tick(double dt = Frame)
        {
            _presenter.Step((float)dt);
            yield return null;
        }

        /// <summary>Steps the clock (no further than <paramref name="at"/>) until it reaches it.</summary>
        private IEnumerator Until(Challenge challenge, double at)
        {
            while (_presenter.IsPlaying && challenge.Elapsed < at - 1e-6)
                yield return Tick(System.Math.Min(Frame, at - challenge.Elapsed));
        }

        private void Tap()
        {
            _presenter.Gestures.Inject(PlayerAction.Press(0, PatternTuning.ThumbY));
            _presenter.Gestures.Inject(PlayerAction.Release(0, PatternTuning.ThumbY));
        }

        private IEnumerator Finish(Challenge challenge)
        {
            for (int i = 0; i < 1200 && _presenter.IsPlaying; i++) yield return Tick();
            Assert.That(challenge.IsDone, Is.True, "the game never ended");
        }

        private static void AssertWon(Challenge challenge)
        {
            Assert.That(challenge.Verdicts.Count, Is.GreaterThan(0));
            var last = challenge.Verdicts[challenge.Verdicts.Count - 1];
            Assert.That(last.Landed, Is.True, challenge.GetType().Name + " was lost: " + last);
        }

        private static IEnumerator Real(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
