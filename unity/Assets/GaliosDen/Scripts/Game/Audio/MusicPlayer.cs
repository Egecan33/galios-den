using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The game's music: one looping track at a time, cross-faded into the
    /// next. Tracks are mp3 files in <c>StreamingAssets/Music</c>, named by key
    /// (<see cref="MusicKeys"/>: "hall", "crypt", "boss"...) and listed in
    /// <c>tracks.txt</c> beside them. They are not part of the game's first
    /// download: a track is fetched the first time its place is entered and
    /// kept compressed, so the game starts as fast as it did without music.
    /// A request lists keys in order of preference and the first one that has
    /// a file plays, so a boss without a track of its own falls back to the
    /// boss track and then to its biome's. With no file for any of them the
    /// music fades out and the den's own ambience is all that is heard.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const string Folder = "Music";
        public const string IndexFile = "tracks.txt";
        public const string Extension = ".mp3";
        public const float FadeSeconds = 1.6f;
        public const float Volume = 0.55f;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly HashSet<string> _known = new HashSet<string>();
        private AudioSource _front;
        private AudioSource _back;
        private string[] _wanted;
        private string _loading;
        private bool _indexed;
        private bool _muted;
        private float _frontGain;
        private float _backGain;
        private float _retry;

        /// <summary>The key of the track that is playing or fading in, or null in silence.</summary>
        public string Current { get; private set; }

        /// <summary>True while a track is sounding: the bank lowers its own ambience under it.</summary>
        public bool Playing => _front != null && _front.clip != null && _frontGain > 0.01f;

        /// <summary>The tracks that have a file, once the list has been read.</summary>
        public IReadOnlyCollection<string> Known => _known;

        /// <summary>Tests hand tracks over directly through this instead of the files.</summary>
        public System.Func<string, AudioClip> Loader { get; set; }

        public void Initialise(bool muted)
        {
            _front = NewSource();
            _back = NewSource();
            _muted = muted;
            if (Loader != null) _indexed = true;
            else StartCoroutine(ReadIndex());
        }

        public void SetMuted(bool muted) => _muted = muted;

        /// <summary>Plays the first of <paramref name="keys"/> that has a track; none of them: silence.</summary>
        public void Play(params string[] keys)
        {
            _wanted = keys;
            Resolve();
        }

        /// <summary>Turns what is wanted into what plays: at once if the track is in memory, after its download if not.</summary>
        private void Resolve()
        {
            if (!_indexed) return;
            string key = null;
            if (_wanted != null)
            {
                foreach (var candidate in _wanted)
                {
                    if (!Has(candidate)) continue;
                    key = candidate;
                    break;
                }
            }

            if (key == Current) return;
            if (key == null)
            {
                Switch(null, null);
                return;
            }

            if (_clips.TryGetValue(key, out var clip)) Switch(key, clip);
            else if (_loading == null) StartCoroutine(Fetch(key));
            // Otherwise the old track plays on until the download in flight lands and asks again.
        }

        private bool Has(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (Loader == null) return _known.Contains(key);
            if (_clips.ContainsKey(key)) return true;
            var clip = Loader(key);
            if (clip == null) return false;
            _clips[key] = clip;
            return true;
        }

        private void Switch(string key, AudioClip clip)
        {
            Current = key;
            // The old track becomes the back voice and fades out; the new one fades in on the front.
            var swap = _front;
            _front = _back;
            _back = swap;
            _backGain = _frontGain;
            _frontGain = 0f;
            _front.clip = clip;
            if (clip != null) _front.Play();
            else _front.Stop();
        }

        private IEnumerator ReadIndex()
        {
            using (var request = UnityWebRequest.Get(Url(IndexFile)))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    foreach (var line in request.downloadHandler.text.Split('\n'))
                    {
                        string key = line.Trim();
                        if (key.Length > 0 && !key.StartsWith("#")) _known.Add(key);
                    }
                }
            }

            _indexed = true;
            Resolve();
        }

        private IEnumerator Fetch(string key)
        {
            _loading = key;
            using (var request = UnityWebRequestMultimedia.GetAudioClip(Url(key + Extension), AudioType.MPEG))
            {
                var handler = (DownloadHandlerAudioClip)request.downloadHandler;
                // Kept compressed: a three-minute track decoded whole would cost a phone tens of megabytes.
                handler.compressed = true;
                yield return request.SendWebRequest();
                var clip = request.result == UnityWebRequest.Result.Success ? handler.audioClip : null;
                if (clip != null)
                {
                    clip.name = key;
                    _clips[key] = clip;
                }
                else
                {
                    // Listed but not there: stop asking for it.
                    _known.Remove(key);
                }
            }

            _loading = null;
            Resolve();
        }

        private static string Url(string file)
        {
            string path = Application.streamingAssetsPath + "/" + Folder + "/" + file;
            return path.Contains("://") ? path : "file://" + path;
        }

        private AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 0;
            return source;
        }

        private void Update()
        {
            if (_front == null) return;
            float step = Time.unscaledDeltaTime / FadeSeconds;
            _frontGain = Mathf.MoveTowards(_frontGain, _front.clip != null ? 1f : 0f, step);
            _backGain = Mathf.MoveTowards(_backGain, 0f, step);
            float master = _muted ? 0f : Volume;
            _front.volume = _frontGain * master;
            _back.volume = _backGain * master;
            if (_backGain <= 0f && _back.isPlaying) _back.Stop();

            // A browser refuses sound before the first touch: ask again until the track is really playing.
            if (_front.clip == null || _front.isPlaying) return;
            _retry -= Time.unscaledDeltaTime;
            if (_retry > 0f) return;
            _retry = 0.5f;
            _front.Play();
        }
    }

    /// <summary>The track names the game asks for; an mp3 of that name in <c>StreamingAssets/Music</c> is that track.</summary>
    public static class MusicKeys
    {
        public const string Hall = "hall";
        public const string Boss = "boss";
        public const string Keeper = "keeper";
        public const string Ultimate = "ultimate";
        public const string Yard = "yard";

        /// <summary>"crypt", "library", "forge", "court", "deep".</summary>
        public static string For(Core.World.BiomeId biome)
        {
            switch (biome)
            {
                case Core.World.BiomeId.HexLibrary: return "library";
                case Core.World.BiomeId.OssuaryForge: return "forge";
                case Core.World.BiomeId.ShadowCourt: return "court";
                case Core.World.BiomeId.Deep: return "deep";
                default: return "crypt";
            }
        }

        /// <summary>
        /// The track a biome borrows while it has none of its own: the Forge
        /// the Deep's (heavy and dark), the Court the Library's (arcane), and
        /// the other way round; anything else the Crypt's.
        /// </summary>
        public static string Borrowed(Core.World.BiomeId biome)
        {
            switch (biome)
            {
                case Core.World.BiomeId.OssuaryForge: return "deep";
                case Core.World.BiomeId.Deep: return "forge";
                case Core.World.BiomeId.ShadowCourt: return "library";
                case Core.World.BiomeId.HexLibrary: return "court";
                default: return "crypt";
            }
        }
    }
}
