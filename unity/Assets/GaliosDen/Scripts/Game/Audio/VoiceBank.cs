using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The recorded lines, by the id the line has in the rules ("galio.meet.bored.1",
    /// "keeper.fall.1", "ledger.07"): <c>StreamingAssets/Voice/en/ID.mp3</c> and
    /// <c>StreamingAssets/Voice/tr/ID.mp3</c>, listed in <c>Voice/lines.txt</c>.
    /// They are fetched when they are about to be needed (<see cref="Want"/>), so
    /// a browser does not load every voice before the first screen. A line
    /// without a recording, or one that is still on its way, is silent and the
    /// game goes on as it did. A language that was never recorded hears English
    /// over its own text.
    /// </summary>
    public static class VoiceBank
    {
        /// <summary>The languages the lines are recorded in.</summary>
        public static readonly string[] Recorded = { Languages.English, Languages.Turkish };

        /// <summary>How many recordings are kept ready; the ones asked for longest ago go first.</summary>
        public const int Kept = 80;

        private static readonly Dictionary<string, AudioClip> Known = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private static readonly List<string> Order = new List<string>();

        private static Func<string, AudioClip> _source;

        /// <summary>Where a recording comes from, by "en/galio.meet.bored.1"; null for the game's own files. Tests put their own here.</summary>
        public static Func<string, AudioClip> Source
        {
            get => _source;
            set
            {
                _source = value;
                Known.Clear();
                Order.Clear();
            }
        }

        /// <summary>Fetches files; there is one in a running game.</summary>
        internal static VoiceLoader Loader { get; set; }

        /// <summary>The recording of a line in the player's language, or null while there is none.</summary>
        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = KeyOf(id);
            if (Known.TryGetValue(key, out var clip) && (clip != null || _source != null)) return clip;
            if (_source != null) return Known[key] = _source(key);
            if (Loader != null) Loader.Fetch(key);
            return null;
        }

        /// <summary>These lines may be spoken soon: their recordings are fetched, in this order.</summary>
        public static void Want(IEnumerable<string> ids)
        {
            if (_source != null || Loader == null || ids == null) return;
            foreach (string key in ids.Where(id => !string.IsNullOrEmpty(id)).Select(KeyOf))
            {
                if (Known.TryGetValue(key, out var clip) && clip != null) Touch(key);
                else Loader.Fetch(key);
            }
        }

        /// <summary>Calls back with the recording as soon as it is here; never when there is none.</summary>
        public static void When(string id, Action<AudioClip> ready)
        {
            var clip = Clip(id);
            if (clip != null) ready(clip);
            else if (_source == null && Loader != null && !string.IsNullOrEmpty(id)) Loader.Fetch(KeyOf(id), ready);
        }

        internal static void Keep(string key, AudioClip clip)
        {
            Known[key] = clip;
            Touch(key);
            while (Order.Count > Kept)
            {
                string old = Order[0];
                Order.RemoveAt(0);
                if (Known.TryGetValue(old, out var gone) && gone != null) UnityEngine.Object.Destroy(gone);
                Known.Remove(old);
            }
        }

        private static void Touch(string key)
        {
            Order.Remove(key);
            Order.Add(key);
        }

        private static string KeyOf(string id) =>
            (Array.IndexOf(Recorded, Loc.Language) >= 0 ? Loc.Language : Languages.English) + "/" + id;
    }
}
