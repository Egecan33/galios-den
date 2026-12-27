using System;
using System.Runtime.InteropServices;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Two tabs of the web build share one save, and each holds the family in
    /// its own memory: the one left behind would write its older family over
    /// the one just played. Every write leaves a stamp in localStorage. A tab
    /// whose stamp is no longer the latest writes nothing more, and the page
    /// loads again as soon as the player comes back to it, with the family the
    /// other tab saved. Off the web there is only one game at a time and this
    /// does nothing.
    /// </summary>
    public static class SaveTabs
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void GaliosDen_WatchSave(string key);
        [DllImport("__Internal")] private static extern int GaliosDen_SaveOutdated(string key);
        [DllImport("__Internal")] private static extern void GaliosDen_ClaimSave(string key);
#endif

        /// <summary>Test hook: stands in for the page; true for a key another tab has saved.</summary>
        public static Func<string, bool> OutdatedOverride { get; set; }

        /// <summary>This tab reads the save under <paramref name="key"/> now: what is there is what it knows.</summary>
        public static void Watch(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_WatchSave(key);
#endif
        }

        /// <summary>Another tab has written the save since this one last read or wrote it.</summary>
        public static bool IsOutdated(string key)
        {
            if (OutdatedOverride != null) return OutdatedOverride(key);
#if UNITY_WEBGL && !UNITY_EDITOR
            return GaliosDen_SaveOutdated(key) == 1;
#else
            return false;
#endif
        }

        /// <summary>This tab has just written the save.</summary>
        public static void Claim(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_ClaimSave(key);
#endif
        }
    }
}
