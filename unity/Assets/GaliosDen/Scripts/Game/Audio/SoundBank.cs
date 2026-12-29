using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// Plays the game's sounds: the recorded blows, coins and pages of
    /// <see cref="SoundPack"/>, and the palette <see cref="SoundSynth"/> renders at
    /// start-up for everything musical: oud notes on the Hicaz scale, the drums a
    /// game is played by, the stings and the characters' syllables.
    /// </summary>
    public sealed class SoundBank : MonoBehaviour
    {
        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<Sfx, AudioClip[]> _takes = new Dictionary<Sfx, AudioClip[]>();
        private readonly Dictionary<Sfx, int> _nextTake = new Dictionary<Sfx, int>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private AudioClip _oud;
        private AudioClip[] _syllables;
        private AudioSource _ambience;
        private int _next;
        private float _muffle;

        // What has just been struck, dying away: the next voice gives way to it so a pile of sounds does not clip.
        private float _crowd;
        private float _crowdAt;

        /// <summary>How much voice volume may sound at once before the next one steps back, and how far back it steps at most.</summary>
        private const float CrowdRoom = 1.7f;
        private const float CrowdLeast = 0.5f;
        private const float CrowdFade = 7f;

        /// <summary>How loud everything is at full <see cref="Muffle"/>.</summary>
        public const float MuffledVolume = 0.55f;

        /// <summary>The pitch at full <see cref="Muffle"/>: three semitones down, which takes the brightness out.</summary>
        public const float MuffledPitch = 0.84f;

        public bool Muted { get; private set; }

        /// <summary>The player's "Visual sound cues" setting: games played by ear show their beats on screen with the sound on too.</summary>
        public bool VisualCues { get; set; }

        /// <summary>The Effects slider, 0 to 100: every voice, the ambience and the drums a game is played by.</summary>
        public int EffectsLevel { get; private set; } = 100;

        /// <summary>The Music slider, 0 to 100.</summary>
        public int MusicLevel { get; private set; } = 100;

        /// <summary>True when the player has turned the effects off: muted, or the Effects slider at zero. The beats of a game are effects.</summary>
        public bool EffectsOff => Muted || EffectsLevel <= 0;

        /// <summary>True when the player cannot hear the game's beats: turned off, or the listener's volume at zero.</summary>
        public bool Inaudible => EffectsOff || AudioListener.volume <= 0.001f;

        /// <summary>What a slider at <paramref name="level"/> does to loudness. Squared, because an ear hears half the amplitude as nearly as loud.</summary>
        public static float GainOf(int level)
        {
            float part = Mathf.Clamp(level, 0, 100) / 100f;
            return part * part;
        }

        /// <summary>Sets both sliders (0 to 100). Mute is apart: it silences everything and leaves them where they are.</summary>
        public void SetLevels(int music, int effects)
        {
            MusicLevel = Mathf.Clamp(music, 0, 100);
            EffectsLevel = Mathf.Clamp(effects, 0, 100);
            _effectsGain = GainOf(EffectsLevel);
            if (Music != null) Music.Level = GainOf(MusicLevel);
            if (_ambience != null) _ambience.volume = _ambienceLevel * _duck * _effectsGain;
        }

        private float _effectsGain = 1f;

        /// <summary>The music: tracks dropped into Resources/Music, cross-faded by place.</summary>
        public MusicPlayer Music { get; private set; }

        private const float AmbienceAlone = 0.6f;
        private const float AmbienceUnderMusic = 0.22f;

        /// <summary>The music and ambience while a game listens: a quarter, 12 dB down, so its cues stand well clear.</summary>
        public const float DuckLevel = 0.25f;

        /// <summary>How long the bed takes to step back, and to come back once the game stops listening.</summary>
        public const float DuckDownSeconds = 0.3f;
        public const float DuckUpSeconds = 0.9f;

        private readonly HashSet<object> _listeners = new HashSet<object>();
        private float _duck = 1f;
        private float _ambienceLevel = AmbienceAlone;

        /// <summary>
        /// 0 to 1: how dulled the den sounds. A Tone-Deaf heir hears the whole
        /// run at 1. The browser has no low-pass filter, so it is a quieter mix
        /// pitched a little down. The loudness goes through the listener, so it
        /// reaches every source (a music player's too); the pitch is
        /// <see cref="MufflePitch"/>, which the voices, the ambience and the
        /// music (<see cref="MusicPlayer.Pitch"/>) all take.
        /// </summary>
        public float Muffle
        {
            get => _muffle;
            set
            {
                value = Mathf.Clamp01(value);
                if (value == _muffle) return;
                _muffle = value;
                if (!Muted) AudioListener.volume = MuffleVolume;
                if (_ambience != null) _ambience.pitch = MufflePitch;
                if (Music != null) Music.Pitch = MufflePitch;
            }
        }

        /// <summary>What <see cref="Muffle"/> does to loudness, 1 down to <see cref="MuffledVolume"/>. Already on the listener.</summary>
        public float MuffleVolume => Mathf.Lerp(1f, MuffledVolume, _muffle);

        /// <summary>What <see cref="Muffle"/> does to pitch, 1 down to <see cref="MuffledPitch"/>.</summary>
        public float MufflePitch => Mathf.Lerp(1f, MuffledPitch, _muffle);

        public void Initialise(bool muted)
        {
            for (int i = 0; i < 14; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
                _voices.Add(voice);
            }

            var synth = new SoundSynth();
            foreach (var pair in synth.Effects()) _clips[pair.Key] = Clip(pair.Key.ToString(), pair.Value);
            foreach (var pair in synth.Takes())
            {
                var takes = new AudioClip[pair.Value.Length + 1];
                takes[0] = _clips[pair.Key];
                for (int i = 0; i < pair.Value.Length; i++) takes[i + 1] = Clip(pair.Key.ToString() + (i + 2), pair.Value[i]);
                _takes[pair.Key] = takes;
            }

            // A recording takes the place of a made sound, at its loudness; the made one stays for the cues (Cue).
            var recorded = SoundPack.Load();
            foreach (var pair in recorded.Effects)
            {
                var made = new float[_clips[pair.Key].samples];
                _clips[pair.Key].GetData(made, 0);
                float like = SoundPack.Loudness(made, SoundSynth.Rate);
                var takes = new AudioClip[pair.Value.Count];
                for (int i = 0; i < takes.Length; i++) takes[i] = Clip(pair.Key.ToString() + " recorded " + (i + 1), SoundPack.Levelled(pair.Value[i], like), pair.Value[i].Rate);
                _takes[pair.Key] = takes;
            }

            _oud = Clip("Oud", synth.Oud);
            var syllables = synth.Syllables();
            _syllables = new AudioClip[syllables.Length];
            for (int i = 0; i < syllables.Length; i++) _syllables[i] = Clip("Syllable" + i, syllables[i]);

            _ambience = gameObject.AddComponent<AudioSource>();
            var cellar = synth.Ambience();
            _ambience.clip = recorded.Ambience is SoundPack.Take air
                ? Clip("Den", SoundPack.Levelled(air, SoundPack.Loudness(cellar, SoundSynth.Rate)), air.Rate)
                : Clip("Cellar", cellar);
            _ambience.loop = true;
            _ambience.volume = AmbienceAlone;
            _ambienceLevel = AmbienceAlone;
            Music = gameObject.AddComponent<MusicPlayer>();
            Music.Initialise(muted);
            gameObject.AddComponent<VoiceLoader>();
            Music.Pitch = MufflePitch;
            SetLevels(MusicLevel, EffectsLevel);
            SetMuted(muted);
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            AudioListener.volume = muted ? 0f : MuffleVolume;
            if (Music != null) Music.SetMuted(muted);
            if (_ambience != null && !_ambience.isPlaying) _ambience.Play();
        }

        public void Play(Sfx sfx, float volume = 1f, float pitch = 1f, float pitchJitter = 0.03f)
        {
            if (!_clips.TryGetValue(sfx, out var clip)) return;
            if (_takes.TryGetValue(sfx, out var takes))
            {
                _nextTake.TryGetValue(sfx, out int take);
                clip = takes[take];
                _nextTake[sfx] = (take + 1) % takes.Length;
            }

            Voice(clip, volume, pitch * (1f + Random.Range(-pitchJitter, pitchJitter)));
        }

        /// <summary>
        /// A sound that tells the player what to do (<see cref="CueLevels"/>): always
        /// the same made one, never a recording, because its length, its pitch and
        /// its place in a phone speaker's band are part of the game.
        /// </summary>
        public void Cue(Sfx sfx, float volume, float pitch = 1f)
        {
            if (_clips.TryGetValue(sfx, out var clip)) Voice(clip, volume, pitch);
        }

        /// <summary>The share of its volume a new voice gets: all of it, unless much has sounded in the last moment.</summary>
        private float Room(float volume)
        {
            float now = Time.unscaledTime;
            _crowd *= Mathf.Exp(-CrowdFade * Mathf.Max(0f, now - _crowdAt));
            _crowdAt = now;
            float share = volume <= 0f ? 1f : Mathf.Clamp((CrowdRoom - _crowd) / volume, CrowdLeast, 1f);
            _crowd += volume * share;
            return share;
        }

        /// <summary>An oud note on the Hicaz scale; degree 0 is the root, 7 the octave.</summary>
        public void Note(int degree, float volume = 0.8f, int octave = 0) =>
            Voice(_oud, volume, SoundSynth.NoteRatio(degree, octave));

        /// <summary>A character "says" its line in soft sung syllables at its own pitch.</summary>
        public void Babble(float pitch, int syllables, float volume = 0.35f)
        {
            if (isActiveAndEnabled) StartCoroutine(BabbleRoutine(pitch, Mathf.Clamp(syllables, 2, 6), volume));
        }

        private IEnumerator BabbleRoutine(float pitch, int syllables, float volume)
        {
            for (int i = 0; i < syllables; i++)
            {
                // A little melody: rise, then fall on the last syllable, like a sentence.
                float contour = 1f + 0.06f * Mathf.Sin(i * 1.3f) - (i == syllables - 1 ? 0.08f : 0f);
                Voice(_syllables[Random.Range(0, _syllables.Length)], volume, pitch * contour);
                yield return new WaitForSecondsRealtime(0.09f / Mathf.Sqrt(pitch));
            }
        }

        private AudioSource Voice(AudioClip clip, float volume, float pitch)
        {
            // A sentence is never cut short by the fourteenth sound after it.
            if (_voices[_next] == _speaking && _speaking.isPlaying) _next = (_next + 1) % _voices.Count;
            var voice = _voices[_next];
            _next = (_next + 1) % _voices.Count;
            voice.Stop();
            voice.clip = clip;
            voice.volume = volume * Room(volume) * _effectsGain;
            voice.pitch = pitch * MufflePitch;
            voice.Play();
            return voice;
        }

        private AudioSource _speaking;
        private float _speaksUntil;

        /// <summary>
        /// Plays a recorded line; the music and the ambience step back while it
        /// lasts. A new line cuts the last one off. False when there is no
        /// recording, and then nothing happens.
        /// </summary>
        public bool Speak(AudioClip clip, float volume = 1f)
        {
            if (clip == null || !isActiveAndEnabled) return false;
            Hush();
            _crowd = 0f; // a roar a moment ago does not make the words quiet
            _speaking = Voice(clip, volume, 1f);
            _speaksUntil = Time.unscaledTime + clip.length;
            Listen(this, true);
            return true;
        }

        /// <summary>Ends the line that is being spoken, if any.</summary>
        public void Hush()
        {
            if (_speaking == null) return;
            _speaking.Stop();
            _speaking = null;
            Listen(this, false);
        }

        /// <summary>A recorded line is being spoken.</summary>
        public bool Speaking => _speaking != null;

        private static AudioClip Clip(string name, float[] data, int rate = SoundSynth.Rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Asks the music and the ambience to step back (to <see cref="DuckLevel"/>)
        /// while <paramref name="who"/> listens for the player's ear: a game whose
        /// drum or notes carry what the player must do. Every asker releases with
        /// <paramref name="on"/> false; the bed returns when the last one has.
        /// </summary>
        public void Listen(object who, bool on)
        {
            if (who == null) return;
            if (on) _listeners.Add(who);
            else _listeners.Remove(who);
        }

        /// <summary>True while anything listens (<see cref="Listen"/>).</summary>
        public bool Listening => _listeners.Count > 0;

        /// <summary>The bed's level now, 1 (as mixed) down to <see cref="DuckLevel"/>; the music and ambience are multiplied by it.</summary>
        public float Duck => _duck;

        /// <summary>
        /// Lets the game's own setting answer "turn the sound on" asked from a
        /// fight (it saves the choice). Without a handler the bank just unmutes.
        /// </summary>
        public static event System.Action UnmuteRequested;

        public void RequestUnmute()
        {
            if (UnmuteRequested != null) UnmuteRequested();
            else
            {
                if (EffectsLevel <= 0) SetLevels(MusicLevel, 100);
                SetMuted(false);
            }
        }

        /// <summary>
        /// The den's own ambience steps back while a music track plays, and returns when it stops.
        /// Both step back much further while a game listens (<see cref="Listen"/>).
        /// </summary>
        private void Update()
        {
            if (_speaking != null && Time.unscaledTime >= _speaksUntil) Hush();
            float duckTarget = Listening ? DuckLevel : 1f;
            float duckRate = Listening ? (1f - DuckLevel) / DuckDownSeconds : (1f - DuckLevel) / DuckUpSeconds;
            _duck = Mathf.MoveTowards(_duck, duckTarget, Time.unscaledDeltaTime * duckRate);
            if (Music != null) Music.Duck = _duck;
            if (_ambience == null || Music == null) return;
            float target = Music.Playing ? AmbienceUnderMusic : AmbienceAlone;
            _ambienceLevel = Mathf.MoveTowards(_ambienceLevel, target, Time.unscaledDeltaTime * 0.4f);
            _ambience.volume = _ambienceLevel * _duck * _effectsGain;
        }
    }
}
