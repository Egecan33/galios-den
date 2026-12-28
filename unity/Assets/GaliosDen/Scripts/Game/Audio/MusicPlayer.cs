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
    /// <para>
    /// One track can instead be played once through (<see cref="PlayOnce"/>,
    /// the credits): it does not loop, and while it sounds every ordinary
    /// request is only remembered. When it ends, or its file is missing, the
    /// player moves on to whatever was asked for last. The one rule for cutting
    /// it short: a descent begins (<see cref="YieldToPlay"/>), which hands the
    /// den its own music with the usual cross-fade. Mute silences it like any
    /// other track and does not end it.
    /// </para>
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

        // The play-once track: its key, the real-time clock that tells when it is over, and whether it holds the player.
        private string _once;
        private bool _onceHolding;
        private bool _onceStarted;
        private float _onceElapsed;
        private float _onceLength;
        private float _onceVoiceFor;
        private bool _stale;

        /// <summary>The key of the track that is playing or fading in, or null in silence.</summary>
        public string Current { get; private set; }

        /// <summary>True while a track is sounding: the bank lowers its own ambience under it.</summary>
        public bool Playing => _front != null && _front.clip != null && _frontGain > 0.01f;

        /// <summary>The tracks that have a file, once the list has been read.</summary>
        public IReadOnlyCollection<string> Known => _known;

        /// <summary>Tests hand tracks over directly through this instead of the files.</summary>
        public System.Func<string, AudioClip> Loader { get; set; }

        /// <summary>Reads a clip's length in seconds; tests stand in a clip that does not know its length yet.</summary>
        public System.Func<AudioClip, float> LengthOf { get; set; } = clip => clip.length;

        /// <summary>The longest a play-once track whose length never becomes known may hold the player.</summary>
        public float LongestOnce { get; set; } = 600f;

        /// <summary>Each track's length as <c>tracks.txt</c> lists it (0: not listed).</summary>
        public IDictionary<string, float> ListedLengths => _lengths;

        private readonly Dictionary<string, float> _lengths = new Dictionary<string, float>();

        public void Initialise(bool muted)
        {
            _front = NewSource();
            _back = NewSource();
            _muted = muted;
            if (Loader != null) _indexed = true;
            else StartCoroutine(ReadIndex());
        }

        /// <summary>True while a <see cref="PlayOnce"/> track holds the player: ordinary requests wait for it.</summary>
        public bool PlayingOnce => _onceHolding;

        public void SetMuted(bool muted) => _muted = muted;

        /// <summary>1, or lower while a game listens for the player's ear: the bank's duck (<see cref="SoundBank.Listen"/>), already smoothed.</summary>
        public float Duck { get; set; } = 1f;

        /// <summary>What the Music slider does to loudness, 0 to 1 (<see cref="SoundBank.GainOf"/>).</summary>
        public float Level { get; set; } = 1f;

        /// <summary>True when the player has turned the music off: muted, or its slider at zero.</summary>
        public bool TurnedOff => _muted || Level <= 0f;

        /// <summary>1, or lower for an heir who hears the den dulled: the bank's <see cref="SoundBank.MufflePitch"/>. A track played slower lasts longer.</summary>
        public float Pitch { get; set; } = 1f;

        /// <summary>
        /// Plays <paramref name="key"/> once through, without looping. Until it
        /// ends, ordinary <see cref="Play"/> requests are remembered but do not
        /// interrupt it; then the player moves on to the last one. A track with
        /// no file ends at once. Asking again for the same track while it plays
        /// does not restart it.
        /// </summary>
        public void PlayOnce(string key)
        {
            if (_onceHolding && key == _once) return;
            if (!_onceHolding && key != null && key == Current) _stale = true;
            _once = key;
            _onceHolding = true;
            _onceStarted = false;
            _onceElapsed = 0f;
            _onceLength = 0f;
            Resolve();
        }

        /// <summary>
        /// The rule for cutting the play-once track short: a descent (or the
        /// Training Yard) begins and asks for its own music. This is
        /// <see cref="Play"/> that first releases the one-shot, so the den's
        /// track cross-fades in over it as ever. Anything else that asks for
        /// music (the Hall, the menus) goes through <see cref="Play"/> and waits.
        /// </summary>
        public void PlayDescent(params string[] keys)
        {
            _onceHolding = false;
            if (Current != null && Current == _once) _stale = true;
            _once = null;
            Play(keys);
        }

        /// <summary>Plays the first of <paramref name="keys"/> that has a track; none of them: silence.</summary>
        public void Play(params string[] keys)
        {
            _wanted = keys;
            Resolve();
        }

        /// <summary>The one-shot is over: the player moves on to whatever was asked for last.</summary>
        private void EndOnce()
        {
            if (!_onceHolding) return;
            _onceHolding = false;
            if (Current != null && Current == _once) _stale = true;
            _once = null;
            Resolve();
        }

        // ---------- The music list ----------

        private string _preview;
        private readonly HashSet<string> _failed = new HashSet<string>();
        private readonly List<MusicTrack> _tracks = new List<MusicTrack>();

        /// <summary>A track's download failed (the list shows a plain line on its row).</summary>
        public event System.Action<string> TrackFailed;

        /// <summary>The tracks <c>tracks.txt</c> lists, with their titles, in its order (empty before it is read).</summary>
        public IReadOnlyList<MusicTrack> Tracks => _tracks;

        /// <summary>The track being tried from the music list, or null.</summary>
        public string Previewing => _preview;

        /// <summary>True while <paramref name="key"/> is being fetched for a preview (or anything else) and not yet sounding.</summary>
        public bool IsLoading(string key) => key != null && (_loading == key || (_preview == key && Current != key));

        /// <summary>True once a download of <paramref name="key"/> has failed.</summary>
        public bool HasFailed(string key) => key != null && _failed.Contains(key);

        /// <summary>
        /// Tries <paramref name="key"/> from the music list: it plays, looping,
        /// over whatever should be playing (a one-shot's clock waits) until
        /// <see cref="EndPreview"/>. A track not downloaded yet is fetched first
        /// and the old one plays on meanwhile; one that cannot be had changes nothing.
        /// </summary>
        public void Preview(string key)
        {
            if (string.IsNullOrEmpty(key) || key == _preview) return;
            if (!Has(key))
            {
                if (Loader != null && _failed.Add(key)) TrackFailed?.Invoke(key);
                return;
            }

            _preview = key;
            Resolve();
        }

        /// <summary>The list lets the preview go: what should be playing comes back.</summary>
        public void EndPreview()
        {
            if (_preview == null) return;
            // The one-shot tried as a preview loops; given back, it must be set up again as itself.
            if (Current == _preview && _onceHolding && _preview == _once) _stale = true;
            _preview = null;
            Resolve();
        }

        /// <summary>How long a one-shot may sit without sound before its clock runs anyway: no audio device, or a browser that has not been touched.</summary>
        public float StartGrace { get; set; } = 4f;

        /// <summary>Turns what is wanted into what plays: at once if the track is in memory, after its download if not.</summary>
        private void Resolve()
        {
            if (!_indexed) return;
            string key = null;
            if (_preview != null && Has(_preview))
            {
                // A track tried from the music list plays over everything until the list lets it go; a one-shot's clock waits.
                key = _preview;
            }
            else if (_onceHolding)
            {
                // The one-shot is the wanted track until it is over; a request made meanwhile waits in _wanted.
                // No file for it (or a download that failed): it is over before it began.
                if (!Has(_once))
                {
                    EndOnce();
                    return;
                }

                key = _once;
            }
            else if (_wanted != null)
            {
                foreach (var candidate in _wanted)
                {
                    if (!Has(candidate)) continue;
                    key = candidate;
                    break;
                }
            }

            if (key == Current && !_stale) return;
            _stale = false;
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
            _front.loop = !(_onceHolding && key == _once && key != _preview);
            float resumeAt = -1f;
            if (key == _once && _onceHolding && key != _preview)
            {
                _onceSilentFor = 0f;
                if (_onceStarted && _onceLength > 0f)
                {
                    // Back from a preview: the one-shot goes on where its clock stopped.
                    resumeAt = Mathf.Clamp(_onceElapsed, 0f, Mathf.Max(0f, _onceLength - 0.1f));
                }
                else
                {
                    _onceStarted = false;
                    _onceElapsed = 0f;
                    _onceVoiceFor = 0f;
                    // Not read here: a clip that has only just downloaded may not know its length yet (see OnceLength).
                    _onceLength = 0f;
                }
            }

            if (clip == null)
            {
                _front.Stop();
                return;
            }

            _front.Play();
            // Seeking before Play does not hold: Play starts from the top.
            if (resumeAt > 0f) _front.time = resumeAt;
        }

        /// <summary>Each track's length in seconds as <c>tracks.txt</c> lists it (0 when it does not).</summary>
        public static Dictionary<string, float> ParseIndex(string text)
        {
            var lengths = new Dictionary<string, float>();
            foreach (var track in ParseTracks(text)) lengths[track.Key] = track.Seconds;
            return lengths;
        }

        /// <summary>
        /// Reads <c>tracks.txt</c>, one track a line: its key (the file's name),
        /// a tab, its title, a tab, its length in seconds. Older files still
        /// read: a line with only a key, or a key and a length (after a tab or
        /// a space). A missing title is made from the key
        /// (<see cref="MusicTrack.TitleFromKey"/>); a missing length is 0.
        /// Lines starting with # are notes.
        /// </summary>
        public static List<MusicTrack> ParseTracks(string text)
        {
            var tracks = new List<MusicTrack>();
            var seen = new HashSet<string>();
            foreach (var raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim('\r', ' ');
                if (line.Trim().Length == 0 || line.TrimStart().StartsWith("#")) continue;
                string[] parts = line.Split('\t');
                if (parts.Length == 1) parts = line.Split(new[] { ' ' }, 2, System.StringSplitOptions.RemoveEmptyEntries);
                string key = parts[0].Trim();
                if (key.Length == 0 || !seen.Add(key)) continue;
                string title = null;
                float seconds = 0f;
                for (int i = 1; i < parts.Length; i++)
                {
                    string field = parts[i].Trim();
                    if (field.Length == 0) continue;
                    if (i == parts.Length - 1 && float.TryParse(field, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s))
                    {
                        if (s > 0f && !float.IsInfinity(s)) seconds = s;
                    }
                    else if (title == null)
                    {
                        title = field;
                    }
                }

                tracks.Add(new MusicTrack(key, title, seconds));
            }

            return tracks;
        }

        /// <summary>Takes the track list from <paramref name="text"/> (the file's words; tests hand it over directly).</summary>
        public void UseIndex(string text)
        {
            _tracks.Clear();
            foreach (var track in ParseTracks(text))
            {
                _tracks.Add(track);
                if (Loader == null) _known.Add(track.Key);
                if (track.Seconds > 0f) _lengths[track.Key] = track.Seconds;
            }
        }

        /// <summary>True when the list names a file for <paramref name="key"/> (and no download of it has failed).</summary>
        public bool HasTrack(string key) => key != null && _known.Contains(key);

        /// <summary>The title of <paramref name="key"/>: the list's, or one made from the key.</summary>
        public string TitleOf(string key)
        {
            foreach (var track in _tracks)
            {
                if (track.Key == key) return track.Title;
            }

            return MusicTrack.TitleFromKey(key);
        }

        private IEnumerator ReadIndex()
        {
            using (var request = UnityWebRequest.Get(Url(IndexFile)))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) UseIndex(request.downloadHandler.text);
            }

            _indexed = true;
            Resolve();
            IndexRead?.Invoke();
        }

        /// <summary>The track list has been read (the music sheet fills itself then).</summary>
        public event System.Action IndexRead;

        /// <summary>True once the track list has been read (or tests hand tracks over).</summary>
        public bool Indexed => _indexed;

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
                    // Listed but not there: stop asking for it. A preview of it is let go; what played plays on.
                    _known.Remove(key);
                    _failed.Add(key);
                    if (_preview == key) _preview = null;
                    TrackFailed?.Invoke(key);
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
            float master = _muted ? 0f : Volume * Mathf.Clamp01(Level) * Mathf.Clamp01(Duck);
            _front.volume = _frontGain * master;
            _back.volume = _backGain * master;
            if (_front.pitch != Pitch) _front.pitch = Pitch;
            if (_back.pitch != Pitch) _back.pitch = Pitch;
            if (_backGain <= 0f && _back.isPlaying) _back.Stop();
            if (_onceHolding && Current == _once && _front.clip != null && TickOnce()) return;

            // A browser refuses sound before the first touch: ask again until the track is really playing.
            if (_front.clip == null || _front.isPlaying) return;
            _retry -= Time.unscaledDeltaTime;
            if (_retry > 0f) return;
            if (_onceHolding && _onceStarted && Current == _once)
            {
                // A one-shot that was cut off (a hidden tab) picks up where its clock says, not from the top.
                // With no length to measure the clock against, a stop is its end (TickOnce): never replay it from the top.
                if (_onceLength <= 0f) return;
                _retry = 0.5f;
                _front.Play();
                _front.time = Mathf.Clamp(_onceElapsed, 0f, Mathf.Max(0f, _onceLength - 0.1f));
                return;
            }

            _retry = 0.5f;
            _front.Play();
        }

        /// <summary>How long a play-once track that has sounded must stay silent, its length unknown, before it counts as finished.</summary>
        public const float StoppedFor = 0.75f;

        private float _onceSilentFor;

        /// <summary>
        /// Keeps time for the play-once track on a real-time clock, never on
        /// <c>AudioSource.time</c> (a compressed stream in a browser does not
        /// report it reliably). The clock runs while the voice is sounding, and
        /// after <see cref="StartGrace"/> even when it is not, so a device with
        /// no sound cannot hold the player for ever. True when the track ended.
        /// <para>
        /// The track ends only when its length is known and has passed. A
        /// browser does not know a downloaded track's length at first (Chrome
        /// until it is decoded, Safari and iOS until the audio element has read
        /// the header, which may wait for playback), so the length is asked for
        /// every frame until it is known, with the length <c>tracks.txt</c>
        /// lists standing in meanwhile. A track whose length is never known
        /// ends when it has sounded and then stopped by itself, or at
        /// <see cref="LongestOnce"/> if it never sounds at all.
        /// </para>
        /// </summary>
        private bool TickOnce()
        {
            float dt = Time.unscaledDeltaTime;
            bool sounding = _front.isPlaying;
            if (sounding)
            {
                _onceStarted = true;
                _onceSilentFor = 0f;
            }
            else if (_onceStarted) _onceSilentFor += dt;
            else _onceVoiceFor += dt;

            if (sounding || _onceStarted || _onceVoiceFor >= StartGrace) _onceElapsed += dt * Pitch;
            float length = OnceLength();
            bool over = length > 0f
                ? _onceElapsed >= length || (_onceStarted && !sounding && _onceElapsed >= length - 0.4f)
                : (_onceStarted && _onceSilentFor >= StoppedFor) || _onceElapsed >= LongestOnce;
            if (!over) return false;
            EndOnce();
            return true;
        }

        /// <summary>The play-once track's length in seconds, asked for until it is known; 0 while it is not.</summary>
        private float OnceLength()
        {
            if (_onceLength > 0f) return _onceLength;
            float seconds = Sane(LengthOf(_front.clip));
            if (seconds <= 0f && _once != null && _lengths.TryGetValue(_once, out var listed)) seconds = Sane(listed);
            _onceLength = seconds;
            return seconds;
        }

        /// <summary>A length a clip reports, or 0 when it is not a length (NaN from an audio element without its header, 0 before decoding).</summary>
        private static float Sane(float seconds) => float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0.05f || seconds > 7200f ? 0f : seconds;
    }

    /// <summary>A track of <c>tracks.txt</c>: its key (the file's name), its title, its length in seconds (0: unknown).</summary>
    public readonly struct MusicTrack
    {
        public MusicTrack(string key, string title, float seconds)
        {
            Key = key;
            Title = string.IsNullOrWhiteSpace(title) ? TitleFromKey(key) : title.Trim();
            Seconds = seconds;
        }

        public string Key { get; }

        public string Title { get; }

        public float Seconds { get; }

        /// <summary>A tidy title from a file name: "the_old-well" becomes "The Old Well".</summary>
        public static string TitleFromKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return string.Empty;
            var words = key.Replace('_', ' ').Replace('-', ' ').Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++) words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            return string.Join(" ", words);
        }
    }

    /// <summary>The track names the game asks for; an mp3 of that name in <c>StreamingAssets/Music</c> is that track.</summary>
    public static class MusicKeys
    {
        /// <summary>The Hall's music choice that picks a different track each time the Hall opens.</summary>
        public const string Shuffle = "shuffle";

        private static readonly string[] Journey = { Hall, Yard, "crypt", "library", "forge", "court", "deep", Boss, Keeper, Ultimate, Credits };

        /// <summary>A track's place in the music list: the order a family meets them (the Hall, the Yard, the biomes, the bosses, the credits), then any other.</summary>
        public static int OrderOf(string key)
        {
            int index = System.Array.IndexOf(Journey, key);
            return index >= 0 ? index : Journey.Length;
        }

        /// <summary>Where a track plays, for the music list ("The Hall", "Any boss fight"...); null for a track the game does not place.</summary>
        public static string PlaceOf(string key)
        {
            switch (key)
            {
                case Hall: return "The Hall";
                case "crypt": return "The Crypt";
                case "library": return "The Hex Library";
                case "forge": return "The Ossuary Forge";
                case "court": return "The Shadow Court";
                case "deep": return "The Deep";
                case Boss: return "Any boss fight";
                case Keeper: return "The First Keeper";
                case Ultimate: return "The secret boss";
                case Yard: return "The Training Yard";
                case Credits: return "The credits";
                default: return null;
            }
        }

        public const string Hall = "hall";
        public const string Boss = "boss";
        public const string Keeper = "keeper";
        public const string Ultimate = "ultimate";
        public const string Yard = "yard";
        public const string Credits = "credits";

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
