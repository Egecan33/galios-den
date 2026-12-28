using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>What Android's back button does, by where the player is.</summary>
    public enum BackAction
    {
        /// <summary>In a run: open the pause menu, or close it.</summary>
        TogglePause,

        /// <summary>A sheet is open over the Hall: close it.</summary>
        CloseSheet,

        /// <summary>Nothing left to close: save and send the app to the background.</summary>
        LeaveApp,
    }

    /// <summary>
    /// The phone around the iOS and Android builds: whether the game is on
    /// one, the back button, the screen's sleep timer and silence while the
    /// app is in the background. Everything here does nothing in the web
    /// build, on desktop and in the editor unless a test says otherwise.
    /// </summary>
    public static class Phone
    {
        private static bool _paused;
        private static bool _unfocused;
        private static bool _pageHidden;

        /// <summary>Set by tests to play a phone (or not) in the editor; null asks the platform.</summary>
        public static bool? HandheldOverride { get; set; }

        /// <summary>An installed iOS or Android app. A phone's browser is not one: the web build stays the web build.</summary>
        public static bool IsHandheld =>
            HandheldOverride ?? (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android);

        public static bool IsAndroid => Application.platform == RuntimePlatform.Android;

        /// <summary>The app is paused by the system or has lost focus (a call, the app switcher, the notification shade).</summary>
        public static bool Backgrounded => _paused || _unfocused;

        /// <summary>Back never quits a run: it pauses. Outside a run it closes what is open, then leaves.</summary>
        public static BackAction Back(bool inRun, bool sheetOpen) =>
            inRun ? BackAction.TogglePause : sheetOpen ? BackAction.CloseSheet : BackAction.LeaveApp;

        public static void OnPause(bool paused)
        {
            _paused = paused;
            ApplyAudio();
        }

        public static void OnFocus(bool focused)
        {
            _unfocused = !focused;
            ApplyAudio();
        }

        /// <summary>
        /// The web build's page went out of sight (another tab, a locked phone)
        /// or came back. A window that only lost focus is still on screen and
        /// keeps its sound; a hidden one is silent everywhere.
        /// </summary>
        public static void OnPageHidden(bool hidden)
        {
            if (_pageHidden == hidden) return;
            _pageHidden = hidden;
            AudioListener.pause = Silent;
        }

        private static bool Silent => _pageHidden || (IsHandheld && Backgrounded);

        /// <summary>No sound from a game nobody is looking at. Mute is the player's own setting and lives on the volume, not here.</summary>
        private static void ApplyAudio()
        {
            if (IsHandheld) AudioListener.pause = Silent;
        }

        /// <summary>Keeps the screen on while a duel is being played (a held parry is not a touch the sleep timer counts on every phone).</summary>
        public static void KeepAwake(bool awake)
        {
            if (!IsHandheld) return;
            int timeout = awake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            if (Screen.sleepTimeout != timeout) Screen.sleepTimeout = timeout;
        }

        /// <summary>Android's back at the root: the task goes to the background, as the home gesture would send it. The caller saves first.</summary>
        public static void LeaveApp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call<bool>("moveTaskToBack", true);
                }
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning("Galio's Den: could not leave to the home screen. " + exception.Message);
            }
#endif
        }
    }
}
