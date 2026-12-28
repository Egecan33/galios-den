using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The recorded lines, by the id the line has in the rules ("galio.meet.bored.1",
    /// "ledger.07"): Resources/Voice/en/ID and Resources/Voice/tr/ID. A line
    /// without a recording is silent and the game goes on as it did. A language
    /// that was never recorded hears English over its own text.
    /// </summary>
    public static class VoiceBank
    {
        /// <summary>The languages the lines are recorded in.</summary>
        public static readonly string[] Recorded = { Languages.English, Languages.Turkish };

        private static readonly Dictionary<string, AudioClip> Known = new Dictionary<string, AudioClip>(StringComparer.Ordinal);

        private static Func<string, AudioClip> _source;

        /// <summary>Where a recording comes from, by "en/galio.meet.bored.1"; null for the project's own files. Tests put their own here.</summary>
        public static Func<string, AudioClip> Source
        {
            get => _source;
            set
            {
                _source = value;
                Known.Clear();
            }
        }

        /// <summary>The recording of a line in the player's language, or null.</summary>
        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string language = Array.IndexOf(Recorded, Loc.Language) >= 0 ? Loc.Language : Languages.English;
            string key = language + "/" + id;
            if (Known.TryGetValue(key, out var clip)) return clip;
            clip = _source != null ? _source(key) : Resources.Load<AudioClip>("Voice/" + key);
            Known[key] = clip;
            return clip;
        }
    }
}
