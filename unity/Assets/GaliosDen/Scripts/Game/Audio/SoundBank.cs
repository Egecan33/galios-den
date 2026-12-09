using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// Plays the palette <see cref="SoundSynth"/> renders at start-up: one-shot
    /// effects, oud notes on the Hicaz scale, character voices and the cellar
    /// ambience. No audio files ship with the game.
    /// </summary>
    public sealed class SoundBank : MonoBehaviour
    {
        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private AudioClip _oud;
        private AudioClip[] _syllables;
        private AudioSource _ambience;
        private int _next;
        private float _muffle;

        /// <summary>How loud everything is at full <see cref="Muffle"/>.</summary>
        public const float MuffledVolume = 0.55f;

        /// <summary>The pitch at full <see cref="Muffle"/>: three semitones down, which takes the brightness out.</summary>
        public const float MuffledPitch = 0.84f;

        public bool Muted { get; private set; }

        /// <summary>The music: tracks dropped into Resources/Music, cross-faded by place.</summary>
        public MusicPlayer Music { get; private set; }

        private const float AmbienceAlone = 0.6f;
        private const float AmbienceUnderMusic = 0.22f;

        /// <summary>
        /// 0 to 1: how dulled the den sounds. A Tone-Deaf heir hears the whole
        /// run at 1. The browser has no low-pass filter, so it is a quieter mix
        /// pitched a little down. The loudness goes through the listener, so it
        /// reaches every source (a music player's too); the pitch is
        /// <see cref="MufflePitch"/>, which the voices and the ambience take
        /// here and a music source should multiply in as well.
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
            _oud = Clip("Oud", synth.Oud);
            var syllables = synth.Syllables();
            _syllables = new AudioClip[syllables.Length];
            for (int i = 0; i < syllables.Length; i++) _syllables[i] = Clip("Syllable" + i, syllables[i]);

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = Clip("Cellar", synth.Ambience());
            _ambience.loop = true;
            _ambience.volume = AmbienceAlone;
            Music = gameObject.AddComponent<MusicPlayer>();
            Music.Initialise(muted);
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
            if (_clips.TryGetValue(sfx, out var clip)) Voice(clip, volume, pitch * (1f + Random.Range(-pitchJitter, pitchJitter)));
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

        private void Voice(AudioClip clip, float volume, float pitch)
        {
            var voice = _voices[_next];
            _next = (_next + 1) % _voices.Count;
            voice.Stop();
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch * MufflePitch;
            voice.Play();
        }

        private static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>The den's own ambience steps back while a music track plays, and returns when it stops.</summary>
        private void Update()
        {
            if (_ambience == null || Music == null) return;
            float target = Music.Playing ? AmbienceUnderMusic : AmbienceAlone;
            _ambience.volume = Mathf.MoveTowards(_ambience.volume, target, Time.unscaledDeltaTime * 0.4f);
        }
    }
}
