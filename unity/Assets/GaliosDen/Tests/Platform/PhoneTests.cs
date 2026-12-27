using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>The phone's manners: the back button, silence in the background, and haptics only when asked for.</summary>
    public sealed class PhoneTests
    {
        [TearDown]
        public void TearDown()
        {
            Phone.HandheldOverride = true;
            Phone.OnPause(false);
            Phone.OnFocus(true);
            Phone.OnPageHidden(false);
            Phone.HandheldOverride = null;
            AudioListener.pause = false;
            Haptics.Enabled = false;
            Haptics.ResetCounts();
        }

        [Test]
        public void The_editor_is_not_a_phone_until_a_test_says_so()
        {
            Assert.That(Phone.IsHandheld, Is.False);
            Phone.HandheldOverride = true;
            Assert.That(Phone.IsHandheld, Is.True);
        }

        [Test]
        public void Back_never_quits_a_run()
        {
            Assert.That(Phone.Back(inRun: true, sheetOpen: false), Is.EqualTo(BackAction.TogglePause));
            Assert.That(Phone.Back(inRun: true, sheetOpen: true), Is.EqualTo(BackAction.TogglePause));
        }

        [Test]
        public void Back_in_the_menus_closes_what_is_open_before_it_leaves()
        {
            Assert.That(Phone.Back(inRun: false, sheetOpen: true), Is.EqualTo(BackAction.CloseSheet));
            Assert.That(Phone.Back(inRun: false, sheetOpen: false), Is.EqualTo(BackAction.LeaveApp));
        }

        [Test]
        public void A_backgrounded_phone_makes_no_sound()
        {
            Phone.HandheldOverride = true;
            Phone.OnPause(true);
            Assert.That(Phone.Backgrounded, Is.True);
            Assert.That(AudioListener.pause, Is.True);

            Phone.OnPause(false);
            Assert.That(AudioListener.pause, Is.False);

            // Focus alone (the notification shade, a system dialog) silences it too, until both are back.
            Phone.OnFocus(false);
            Phone.OnPause(true);
            Phone.OnPause(false);
            Assert.That(AudioListener.pause, Is.True);
            Phone.OnFocus(true);
            Assert.That(Phone.Backgrounded, Is.False);
            Assert.That(AudioListener.pause, Is.False);
        }

        [Test]
        public void Off_a_phone_losing_focus_leaves_the_sound_alone()
        {
            Phone.HandheldOverride = false;
            Phone.OnFocus(false);
            Phone.OnPause(true);
            Assert.That(AudioListener.pause, Is.False);
        }

        [Test]
        public void A_hidden_web_page_makes_no_sound_until_it_is_shown_again()
        {
            Phone.HandheldOverride = false;
            WebBridge.SimulatePageHidden();
            Assert.That(AudioListener.pause, Is.True);

            // The browser also takes and gives back the focus around it; that alone does not bring the sound back.
            Phone.OnFocus(false);
            Phone.OnFocus(true);
            Assert.That(AudioListener.pause, Is.True);

            WebBridge.SimulatePageShown();
            Assert.That(AudioListener.pause, Is.False);
        }

        [Test]
        public void Leaving_the_app_and_the_sleep_timer_do_nothing_off_a_phone()
        {
            Phone.HandheldOverride = false;
            int before = Screen.sleepTimeout;
            Phone.KeepAwake(true);
            Assert.That(Screen.sleepTimeout, Is.EqualTo(before));
            Phone.LeaveApp();
        }

        [Test]
        public void Haptics_stay_quiet_until_enabled()
        {
            Haptics.ResetCounts();
            Haptics.Enabled = false;
            Haptics.Light();
            Haptics.Heavy();
            Assert.That(Haptics.LightCount + Haptics.HeavyCount, Is.EqualTo(0));

            Haptics.Enabled = true;
            Haptics.Light();
            Haptics.Light();
            Haptics.Heavy();
            Assert.That(Haptics.LightCount, Is.EqualTo(2));
            Assert.That(Haptics.HeavyCount, Is.EqualTo(1));
        }
    }
}
