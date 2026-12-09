#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// The phone's vibration motor: a light tap on a Perfect, a heavier thump
    /// on a hit taken. iOS goes through a small native plugin
    /// (<c>Plugins/iOS/GaliosDenHaptics.mm</c>, UIImpactFeedbackGenerator);
    /// Android asks the system's Vibrator. Anywhere else, and while
    /// <see cref="Enabled"/> is off, the calls do nothing.
    /// </summary>
    public static class Haptics
    {
        /// <summary>The player's setting and "a person is playing" (the autopilot does not buzz the phone).</summary>
        public static bool Enabled { get; set; }

        /// <summary>Taps and thumps asked for while enabled, for tests; the motor itself only exists on a phone.</summary>
        public static int LightCount { get; private set; }

        public static int HeavyCount { get; private set; }

        public static void Light()
        {
            if (!Enabled) return;
            LightCount++;
            Play(false);
        }

        public static void Heavy()
        {
            if (!Enabled) return;
            HeavyCount++;
            Play(true);
        }

        public static void ResetCounts()
        {
            LightCount = 0;
            HeavyCount = 0;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void GaliosDen_Haptic(int style);

        private static void Play(bool heavy) => GaliosDen_Haptic(heavy ? 1 : 0);
#elif UNITY_ANDROID && !UNITY_EDITOR
        private const long LightMilliseconds = 12;
        private const long HeavyMilliseconds = 45;
        private const int LightAmplitude = 70;   // of 255; phones without amplitude control ignore it
        private const int HeavyAmplitude = 255;

        /// <summary>VibrationEffect arrived in Android 8.0 (API 26); older phones take a plain duration.</summary>
        private const int VibrationEffectApi = 26;

        private static bool _ready;
        private static bool _broken;
        private static int _api;
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaObject _lightEffect;
        private static AndroidJavaObject _heavyEffect;

        private static void Play(bool heavy)
        {
            if (_broken) return;
            try
            {
                if (!_ready) Prepare();
                if (_vibrator == null)
                {
                    // No Vibrator service to talk to: the engine's own buzz, for the hit only.
                    if (heavy) Handheld.Vibrate();
                    return;
                }

                if (_api >= VibrationEffectApi) _vibrator.Call("vibrate", heavy ? _heavyEffect : _lightEffect);
                else _vibrator.Call("vibrate", heavy ? HeavyMilliseconds : LightMilliseconds);
            }
            catch (AndroidJavaException exception)
            {
                // A phone that refuses (no permission, an odd vendor build) just stays quiet.
                _broken = true;
                Debug.LogWarning("Galio's Den: haptics are off on this phone. " + exception.Message);
            }
        }

        private static void Prepare()
        {
            _ready = true;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                _api = version.GetStatic<int>("SDK_INT");
            }

            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            if (_vibrator != null && !_vibrator.Call<bool>("hasVibrator"))
            {
                _vibrator.Dispose();
                _vibrator = null;
                _broken = true; // a tablet without a motor
                return;
            }

            if (_vibrator == null || _api < VibrationEffectApi) return;
            using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
            {
                _lightEffect = effect.CallStatic<AndroidJavaObject>("createOneShot", LightMilliseconds, LightAmplitude);
                _heavyEffect = effect.CallStatic<AndroidJavaObject>("createOneShot", HeavyMilliseconds, HeavyAmplitude);
            }
        }
#else
        private static void Play(bool heavy)
        {
        }
#endif
    }
}
