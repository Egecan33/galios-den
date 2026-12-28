using System.Collections;
using System.Linq;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>The Music and Effects sliders: what they do to the sound, when they are saved, and how mute lives beside them.</summary>
    public sealed class SoundLevelTests
    {
        private float _listener;

        [SetUp]
        public void SetUp() => _listener = AudioListener.volume;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            AudioListener.volume = _listener;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator The_effects_slider_turns_down_every_voice_and_the_ambience_and_nothing_of_the_music()
        {
            // A game left open by an earlier test would answer "turn the sound on" itself.
            if (GameDirector.Current != null) Object.DestroyImmediate(GameDirector.Current.gameObject);
            var go = new GameObject("Bank");
            var bank = go.AddComponent<SoundBank>();
            bank.Initialise(false);
            yield return null;
            var ambience = go.GetComponents<AudioSource>().Single(s => s.clip != null && s.clip.name == "Cellar");
            float full = ambience.volume;
            Assert.That(Loudest(bank), Is.EqualTo(0.8f).Within(0.01f));

            bank.SetLevels(40, 50);
            Assert.That(ambience.volume, Is.EqualTo(full * 0.25f).Within(0.02f), "half on the slider is a quarter of the amplitude");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(Loudest(bank), Is.EqualTo(0.2f).Within(0.01f));
            Assert.That(bank.Music.Level, Is.EqualTo(0.16f).Within(0.001f));
            Assert.That(bank.EffectsOff, Is.False);

            bank.SetLevels(100, 0);
            Assert.That(Loudest(bank), Is.Zero);
            yield return null;
            Assert.That(ambience.volume, Is.Zero);
            Assert.That(bank.EffectsOff && bank.Inaudible, Is.True, "a game played by ear must show its beats");
            Assert.That(bank.Music.TurnedOff, Is.False);

            bank.RequestUnmute();
            Assert.That(bank.EffectsOff, Is.False, "SOUND ON makes the beats heard");
            bank.SetLevels(0, 100);
            Assert.That(bank.Music.TurnedOff, Is.True);
            Object.Destroy(go);
        }

        private static float Loudest(SoundBank bank)
        {
            var before = bank.GetComponents<AudioSource>().Where(s => s.clip != null && s.clip.name == "Oud").ToList();
            foreach (var source in before) source.clip = null;
            bank.Note(0, 0.8f);
            return bank.GetComponents<AudioSource>().First(s => s.clip != null && s.clip.name == "Oud").volume;
        }

        [UnityTest]
        public IEnumerator A_slider_is_heard_while_it_moves_and_saved_when_it_is_let_go()
        {
            yield return UiHarness.Load(null);
            yield return Hall();
            var c = UiHarness.Context;
            var family = c.Progression;
            OpenSettings();
            yield return UiHarness.Wait(0.4f);
            int saves = 0;
            family.Changed += () => saves++;
            var slider = c.Settings.MusicLevel;
            var rect = (RectTransform)slider.transform;

            var pointer = At(rect, 0.35f);
            slider.OnPointerDown(pointer);
            for (float x = 0.35f; x > 0.2f; x -= 0.01f) slider.OnDrag(At(rect, x));
            Assert.That(saves, Is.Zero, "a drag must not save the house at every step");
            Assert.That(c.Sound.MusicLevel, Is.EqualTo(slider.Value).And.LessThan(50), "but it is heard");
            slider.OnPointerUp(pointer);
            Assert.That(saves, Is.EqualTo(1));
            Assert.That(family.MusicVolume, Is.EqualTo(slider.Value));
            Assert.That(slider.Value % LevelSlider.Grain, Is.Zero);
            Assert.That(family.EffectsVolume, Is.EqualTo(100));

            // The ends are reachable, and a key or gamepad steps by ten.
            slider.OnPointerDown(At(rect, 0f));
            slider.OnPointerUp(pointer);
            Assert.That(family.MusicVolume, Is.Zero);
            slider.Step(1);
            Assert.That(family.MusicVolume, Is.EqualTo(10));
            slider.OnPointerDown(At(rect, 0.99f));
            slider.OnPointerUp(pointer);
            Assert.That(family.MusicVolume, Is.EqualTo(100));
        }

        private static PointerEventData At(RectTransform rect, float along)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return new PointerEventData(EventSystem.current) { position = Vector3.Lerp(corners[0], corners[3], along) + new Vector3(0, 5f, 0) };
        }

        [UnityTest]
        public IEnumerator Mute_works_from_the_pause_sheet_and_leaves_the_sliders_where_they_are()
        {
            yield return UiHarness.Load(family =>
            {
                family.MusicVolume = 40;
                family.EffectsVolume = 70;
            });
            yield return Hall();
            var c = UiHarness.Context;
            var family = c.Progression;
            c.Pause.Show();
            c.Pause.SoundButton.Press();
            Assert.That(family.Muted && c.Sound.Muted, Is.True);
            Assert.That(AudioListener.volume, Is.Zero);
            c.Pause.SoundButton.Press();
            Assert.That(family.Muted || c.Sound.Muted, Is.False);
            Assert.That((family.MusicVolume, family.EffectsVolume), Is.EqualTo((40, 70)));

            // Both sliders at nothing is silence too: SOUND ON must bring sound.
            family.MusicVolume = family.EffectsVolume = 0;
            c.Pause.SoundButton.Press();
            c.Pause.SoundButton.Press();
            Assert.That((family.MusicVolume, family.EffectsVolume), Is.EqualTo((100, 100)));
            c.Pause.Hide();

            // In Settings: muted, the sliders wait; moving one ends the mute.
            OpenSettings();
            yield return null;
            c.Settings.MuteButton.Press();
            Assert.That(c.Sound.Muted, Is.True);
            Assert.That(c.Settings.EffectsLevel.Value, Is.EqualTo(100));
            c.Settings.EffectsLevel.Step(-1);
            Assert.That(c.Sound.Muted || family.Muted, Is.False);
            Assert.That(family.EffectsVolume, Is.EqualTo(90));
        }

        private static void OpenSettings() =>
            Object.FindObjectsByType<HallScreen>(FindObjectsSortMode.None).Single().GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Settings").Press();

        private static IEnumerator Hall()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            yield return UiHarness.Wait(0.5f);
        }
    }
}
