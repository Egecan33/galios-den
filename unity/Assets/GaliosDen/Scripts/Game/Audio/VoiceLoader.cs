using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// Fetches the recordings for <see cref="VoiceBank"/>, one after another, from
    /// <c>StreamingAssets/Voice</c>. Only what <c>lines.txt</c> lists is asked for
    /// (one "language/id" a line), so a line without a recording costs no request.
    /// </summary>
    public sealed class VoiceLoader : MonoBehaviour
    {
        public const string Folder = "Voice";
        public const string IndexFile = "lines.txt";

        /// <summary>The longest a recording may take to decode; after that it is given out as it is.</summary>
        private const float DecodeSeconds = 5f;

        /// <summary>Tells how far a recording is decoded; tests stand in one that takes its time, as a browser does.</summary>
        internal static Func<AudioClip, AudioDataLoadState> StateOf { get; set; } = clip => clip.loadState;

        private readonly HashSet<string> _listed = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _failed = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _queue = new List<string>();
        private readonly Dictionary<string, Action<AudioClip>> _waiting = new Dictionary<string, Action<AudioClip>>(StringComparer.Ordinal);
        private bool _indexed;
        private bool _working;

        private void Awake() => VoiceBank.Loader = this;

        private void OnDestroy()
        {
            if (VoiceBank.Loader == this) VoiceBank.Loader = null;
        }

        /// <summary>Asks for one recording. <paramref name="ready"/> is called with it once it is here; the last one to ask for a line is the one who is told.</summary>
        internal void Fetch(string key, Action<AudioClip> ready = null)
        {
            if (!isActiveAndEnabled || _failed.Contains(key) || (_indexed && !_listed.Contains(key))) return;
            if (ready != null) _waiting[key] = ready;
            if (!_queue.Contains(key)) _queue.Add(key);
            if (!_working) StartCoroutine(Work());
        }

        private IEnumerator Work()
        {
            _working = true;
            if (!_indexed)
            {
                using (var request = UnityWebRequest.Get(Url(IndexFile)))
                {
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        foreach (string line in request.downloadHandler.text.Split('\n'))
                        {
                            string key = line.Trim();
                            if (key.Length > 0 && key[0] != '#') _listed.Add(key);
                        }
                    }
                }

                _indexed = true;
            }

            while (_queue.Count > 0)
            {
                string key = _queue[0];
                if (_listed.Contains(key))
                {
                    // Decoded whole: a line lasts a few seconds, and its length must be known before it is spoken.
                    using (var request = UnityWebRequestMultimedia.GetAudioClip(Url(key + ".mp3"), AudioType.MPEG))
                    {
                        yield return request.SendWebRequest();
                        var clip = request.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(request) : null;
                        if (clip != null)
                        {
                            // A browser decodes a file only after it has arrived. Until then the clip has no length and plays as silence.
                            float until = Time.realtimeSinceStartup + DecodeSeconds;
                            while (StateOf(clip) == AudioDataLoadState.Loading && Time.realtimeSinceStartup < until) yield return null;
                            clip.name = key;
                            VoiceBank.Keep(key, clip);
                            if (_waiting.TryGetValue(key, out var ready)) ready(clip);
                        }
                        else
                        {
                            _failed.Add(key);
                        }
                    }
                }

                _waiting.Remove(key);
                _queue.Remove(key);
            }

            _working = false;
        }

        private static string Url(string file)
        {
            string path = Application.streamingAssetsPath + "/" + Folder + "/" + file;
            return path.Contains("://") ? path : "file://" + path;
        }
    }
}
