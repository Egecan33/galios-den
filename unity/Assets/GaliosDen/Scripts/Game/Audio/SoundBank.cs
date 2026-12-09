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

        public bool Muted { get; private set; }

        /// <summary>The music: tracks dropped into Resources/Music, cross-faded by place.</summary>
        public MusicPlayer Music { get; private set; }

        private const float AmbienceAlone = 0.6f;
        private const float AmbienceUnderMusic = 0.22f;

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
            AudioListener.volume = muted ? 0f : 1f;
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
            voice.pitch = pitch;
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
