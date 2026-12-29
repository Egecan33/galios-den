using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    public enum Sfx
    {
        Swing,
        Hit,
        Crit,
        Hurt,
        Whiff,
        Coin,
        Tink,
        Potion,
        Rage,
        Shatter,
        Roar,
        Click,
        FloorClear,
        Fall,
        Escape,
        Dum,
        Tek,
        Slam,
        Feint,
        Heal,

        // The live side's stings (Today)
        DeedDone,
        GiftClaimed,
        RankUp,
        Overtaken,

        /// <summary>A pact condition sworn: a low ney step down and a muffled dum.</summary>
        Swear,

        /// <summary>A pact bounty paid: zils over a rising oud figure.</summary>
        Bounty,
        /// <summary>A wedding: a rising oud phrase under zils and jingles.</summary>
        Wedding,

        /// <summary>A birth: a soft high ney with one zil.</summary>
        Birth,

        /// <summary>A death of old age: a low tolling dum under a falling ney.</summary>
        Toll,

        /// <summary>The chronicle opens: a page turned and a tek.</summary>
        Page,
        /// <summary>Gear falls from an enemy: a chime, played higher the rarer the item.</summary>
        GearDrop,

        /// <summary>A buckle closing: gear put on or taken off.</summary>
        Equip,

        /// <summary>Two taps of a hammer on an anvil.</summary>
        Repair,

        /// <summary>Three rising oud notes under a cymbal: an item gains a level.</summary>
        LevelUp,

        /// <summary>One step of the shrine's light climbing, played higher at each rarity it passes.</summary>
        ShrineBuild,

        /// <summary>The shrine's answer: cymbals over a drum, played higher the rarer the item.</summary>
        ShrineReveal,

        /// <summary>A pack's seal torn open.</summary>
        PackTear,

        /// <summary>A copy breaking into shards: glass grains under a thin ring.</summary>
        Shards,

        /// <summary>A shiny item: a run of high cymbals climbing over a soft jingle, played higher the rarer the item.</summary>
        Shiny,

        /// <summary>A winch's pawl: three quick bright ticks (Chain Haul's tension, higher as the chain tightens).</summary>
        Ratchet,

        /// <summary>A page of the menu turned: a small tile of wood set in its place.</summary>
        Tab,

        /// <summary>A switch thrown: a little lever.</summary>
        Toggle,

        /// <summary>A card or a panel opens: a soft drum under a page.</summary>
        Reveal,
    }

    /// <summary>
    /// Synthesises the whole sound palette as PCM, with no Unity audio objects,
    /// so the editor can export it for listening and the tests can check levels.
    /// The palette is a Hicaz taksim in a cellar: a Karplus-Strong oud, darbuka
    /// dum and tek, a bendir, finger cymbals (zil), a ney, and soft sung
    /// syllables for the characters' voices. Noise is always band-limited and
    /// every sound is normalised, so nothing is shrill or louder than the rest.
    /// </summary>
    public sealed class SoundSynth
    {
        public const int Rate = 32000;
        public const float Tonic = 293.66f; // D4, the Hicaz root (dügah)

        /// <summary>Hicaz (Phrygian dominant) in semitones above the tonic.</summary>
        public static readonly int[] Hicaz = { 0, 1, 4, 5, 7, 8, 10 };

        private static readonly (float f1, float f2)[] Vowels =
        {
            (730, 1090), (530, 1840), (300, 2200), (570, 840), (340, 870),
        };

        /// <summary>Peak level of each sound after normalising: the mix lives here.</summary>
        private static readonly Dictionary<Sfx, float> Peaks = new Dictionary<Sfx, float>
        {
            [Sfx.Swing] = 0.35f, [Sfx.Hit] = 0.7f, [Sfx.Crit] = 0.8f, [Sfx.Hurt] = 0.75f, [Sfx.Whiff] = 0.5f,
            [Sfx.Coin] = 0.45f, [Sfx.Tink] = 0.3f, [Sfx.Potion] = 0.5f, [Sfx.Rage] = 0.6f, [Sfx.Shatter] = 0.6f,
            [Sfx.Roar] = 0.75f, [Sfx.Click] = 0.35f, [Sfx.FloorClear] = 0.6f, [Sfx.Fall] = 0.65f, [Sfx.Escape] = 0.6f,
            [Sfx.Dum] = 0.7f, [Sfx.Tek] = 0.55f, [Sfx.Ratchet] = 0.5f, [Sfx.Slam] = 0.8f, [Sfx.Feint] = 0.45f, [Sfx.Heal] = 0.35f,
            [Sfx.DeedDone] = 0.45f, [Sfx.GiftClaimed] = 0.45f, [Sfx.RankUp] = 0.6f, [Sfx.Overtaken] = 0.45f,
            [Sfx.Swear] = 0.5f, [Sfx.Bounty] = 0.55f,
            [Sfx.Wedding] = 0.55f, [Sfx.Birth] = 0.35f, [Sfx.Toll] = 0.5f, [Sfx.Page] = 0.3f,
            [Sfx.GearDrop] = 0.5f, [Sfx.Equip] = 0.5f, [Sfx.Repair] = 0.5f, [Sfx.LevelUp] = 0.55f,
            [Sfx.ShrineBuild] = 0.45f, [Sfx.ShrineReveal] = 0.6f, [Sfx.PackTear] = 0.5f, [Sfx.Shards] = 0.4f,
            [Sfx.Shiny] = 0.55f, [Sfx.Tab] = 0.55f, [Sfx.Toggle] = 0.55f, [Sfx.Reveal] = 0.7f,
        };

        private readonly System.Random _noise;

        public SoundSynth(int seed = 7)
        {
            _noise = new System.Random(seed);
            Oud = Normalise(Pluck(Tonic, 1.6f, 0.9965f), 0.7f);
        }

        /// <summary>One plucked oud string at the tonic; other notes are this, repitched.</summary>
        public float[] Oud { get; }

        public static float Semitone(float semis) => Mathf.Pow(2f, semis / 12f);

        /// <summary>Playback rate for a Hicaz degree (0 = root, 7 = octave).</summary>
        public static float NoteRatio(int degree, int octave = 0)
        {
            int steps = Mathf.Max(0, degree);
            return Semitone(12 * (steps / Hicaz.Length + octave) + Hicaz[steps % Hicaz.Length]);
        }

        public Dictionary<Sfx, float[]> Effects()
        {
            var oud = Oud;
            var fx = new Dictionary<Sfx, float[]>
            {
                [Sfx.Dum] = DarbukaDum(),
                [Sfx.Tek] = Tek(),
                [Sfx.Ratchet] = Ratchet(),
                [Sfx.Tab] = Tek(),
                [Sfx.Toggle] = Tek(),
                [Sfx.Reveal] = DarbukaDum(),
                [Sfx.Slam] = Mix(Mix(Render(1.0f, t => Dum(t, 52f) * 0.8f + Knock(t, 520f, 10f) * 0.65f), Slap(0.2f, 1300f, 1.6f)), Scale(Jingles(0.8f), 0.25f)),
                [Sfx.Swing] = Swish(0.2f, 500f, 2000f),
                [Sfx.Hit] = Hit(880f, 520f),
                [Sfx.Crit] = Crit(1046f, 480f),
                [Sfx.Hurt] = Hurt(620f),
                [Sfx.Whiff] = Mix(Swish(0.22f, 350f, 900f), Scale(Mix(Repitch(oud, 1f), Repitch(oud, Semitone(1))), 0.35f)),
                [Sfx.Coin] = Render(1.1f, t => Zil(t, 1650f) + Zil(t, 1653.5f) * 0.7f),
                [Sfx.Tink] = Render(0.25f, t => Zil(t, 2470f) * Mathf.Exp(-t * 14f)),
                [Sfx.Potion] = Mix(Bubbles(), Delay(Render(0.9f, t => Zil(t, 2200f) * 0.3f), 0.3f)),
                [Sfx.Rage] = Mix(Ney(new[] { (0, 0.12f), (4, 0.12f), (7, 0.5f) }, -12, glide: 0.008f), Render(0.6f, t => Dum(t, 70f))),
                [Sfx.Shatter] = Mix(Grains(0.55f, 30), Render(0.5f, t => Dum(t, 64f) * 0.8f)),
                [Sfx.Roar] = Mix(Ney(new[] { (0, 0.45f), (1, 0.3f), (0, 0.9f) }, -12), Delay(Mix(Render(1.2f, t => Dum(t, 46f)), Scale(Jingles(0.9f), 0.2f)), 0.05f)),
                [Sfx.Click] = Render(0.07f, t => Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Exp(-t * 80f) + Mathf.Sin(2f * Mathf.PI * 2610f * t) * Mathf.Exp(-t * 130f) * 0.25f),
                [Sfx.FloorClear] = Mix(Phrase(oud, new[] { 0, 2, 4, 7, 9 }, 0.11f), Delay(Render(1.2f, t => Zil(t, 1650f) * 0.35f), 0.45f)),
                [Sfx.Escape] = Mix(Phrase(oud, new[] { 0, 4, 7, 9, 11, 14 }, 0.1f), Delay(Render(1.4f, t => Zil(t, 1650f) * 0.35f + Zil(t, 2475f) * 0.2f), 0.5f)),
                [Sfx.Fall] = Mix(Ney(new[] { (4, 0.3f), (3, 0.3f), (2, 0.3f), (1, 0.45f), (0, 1.1f) }, 0), Delay(Render(1.0f, t => Dum(t, 50f)), 2.0f)),
                [Sfx.Feint] = Mix(Swish(0.16f, 900f, 400f), Delay(Mix(Scale(Tek(), 0.5f), Delay(Scale(Tek(), 0.35f), 0.07f)), 0.08f)),
                [Sfx.Heal] = Ney(new[] { (4, 0.12f), (7, 0.3f) }, 12),

                // A deed done: two oud notes rising a fifth and a zil.
                [Sfx.DeedDone] = Mix(Phrase(oud, new[] { 4, 7 }, 0.09f), Delay(Render(0.8f, t => Zil(t, 1980f) * 0.4f), 0.12f)),
                // The Hearth's gift: a warm low pluck, a soft dum and a shimmer of two zils.
                [Sfx.GiftClaimed] = Mix(Mix(Phrase(oud, new[] { 0, 2, 4 }, 0.08f), Scale(Render(0.5f, t => Dum(t, 98f)), 0.6f)), Delay(Render(1.2f, t => Zil(t, 1650f) * 0.3f + Zil(t, 2200f) * 0.2f), 0.2f)),
                // House Rank up: the ney climbs to the octave over a run of the oud and a bendir hit.
                [Sfx.RankUp] = Mix(Mix(Phrase(oud, new[] { 0, 2, 4, 5, 7 }, 0.07f), Delay(Ney(new[] { (4, 0.14f), (7, 0.55f) }, 0, glide: 0.006f), 0.3f)), Render(0.7f, t => Dum(t, 76f) * 0.7f)),
                // Overtaking a rival: a quick tek-tek and a bright two-note lift.
                [Sfx.Overtaken] = Mix(Mix(Scale(Tek(), 0.6f), Delay(Scale(Tek(), 0.5f), 0.08f)), Delay(Phrase(oud, new[] { 7, 9 }, 0.07f), 0.12f)),
                [Sfx.Swear] = Mix(Ney(new[] { (1, 0.14f), (0, 0.42f) }, -12, glide: 0.006f), Delay(Render(0.6f, t => Dum(t, 58f) * 0.9f), 0.04f)),
                [Sfx.Bounty] = Mix(Phrase(oud, new[] { 0, 4, 7, 11 }, 0.09f), Delay(Render(1.3f, t => Zil(t, 1650f) * 0.5f + Zil(t, 1653.5f) * 0.35f + Zil(t, 2475f) * 0.2f), 0.3f)),
                [Sfx.Wedding] = Mix(Phrase(oud, new[] { 0, 4, 7, 4, 7, 11 }, 0.12f), Delay(Mix(Render(1.4f, t => Zil(t, 1650f) * 0.4f + Zil(t, 2200f) * 0.25f), Scale(Jingles(0.9f), 0.3f)), 0.6f)),
                [Sfx.Birth] = Mix(Ney(new[] { (7, 0.14f), (9, 0.4f) }, 12), Delay(Render(0.8f, t => Zil(t, 2475f) * 0.3f), 0.35f)),
                [Sfx.Toll] = Mix(Render(1.8f, t => Dum(t, 58f) + Zil(t, 440f) * 0.25f), Delay(Ney(new[] { (4, 0.3f), (2, 0.3f), (0, 0.8f) }, -12), 0.4f)),
                [Sfx.Page] = Mix(Swish(0.24f, 700f, 1800f), Delay(Scale(Tek(), 0.4f), 0.16f)),
                // Gear. The drop and the shrine's two sounds are written low: the game plays them higher for rarer items.
                [Sfx.GearDrop] = Mix(Render(1.0f, t => Zil(t, 1320f) + Zil(t, 1980f) * 0.45f), Scale(Repitch(oud, NoteRatio(4)), 0.5f)),
                [Sfx.Equip] = Mix(Render(0.3f, t => Blade(t, 620f, 26f) + Dum(t, 140f) * 0.5f), Delay(Scale(Tek(), 0.6f), 0.05f)),
                [Sfx.Repair] = Mix(Render(0.5f, t => Blade(t, 1320f, 20f) + Dum(t, 180f) * 0.35f), Delay(Render(0.5f, t => Blade(t, 1480f, 16f) + Dum(t, 180f) * 0.3f), 0.17f)),
                [Sfx.LevelUp] = Mix(Phrase(oud, new[] { 0, 4, 7 }, 0.08f), Delay(Render(1.0f, t => Zil(t, 2200f) * 0.4f), 0.2f)),
                [Sfx.ShrineBuild] = Mix(Render(0.5f, t => Dum(t, 98f) * 0.7f + Zil(t, 990f) * 0.25f), Scale(Jingles(0.45f), 0.3f)),
                [Sfx.ShrineReveal] = Mix(Mix(Render(1.4f, t => Zil(t, 1320f) + Zil(t, 1653f) * 0.6f + Dum(t, 70f) * 0.8f), Scale(Jingles(0.8f), 0.25f)), Scale(Phrase(oud, new[] { 0, 7 }, 0.06f), 0.6f)),
                [Sfx.PackTear] = Mix(Swish(0.32f, 1500f, 320f), Delay(Scale(Grains(0.3f, 16), 0.7f), 0.04f)),
                [Sfx.Shards] = Mix(Grains(0.35f, 20), Delay(Render(0.5f, t => Zil(t, 2900f) * Mathf.Exp(-t * 9f) * 0.6f), 0.08f)),
                [Sfx.Shiny] = Mix(Mix(Render(1.2f, t => Zil(t, 1980f) * 0.5f), Delay(Render(1.1f, t => Zil(t, 2640f) * 0.45f), 0.09f)),
                    Mix(Delay(Render(1.0f, t => Zil(t, 3300f) * 0.4f + Zil(t, 3960f) * 0.25f), 0.18f), Scale(Jingles(1.1f), 0.3f))),
            };

            foreach (var key in new List<Sfx>(fx.Keys)) fx[key] = Normalise(fx[key], Peaks[key]);
            return fx;
        }

        /// <summary>
        /// Second and third takes of the blows a fight repeats most, so a run of them
        /// does not tire the ear. The blades stay on the scale. Sounds that tell the
        /// player what to do have one take only: they must always be the same.
        /// </summary>
        public Dictionary<Sfx, float[][]> Takes() => new Dictionary<Sfx, float[][]>
        {
            [Sfx.Hit] = new[] { Normalise(Hit(784f, 470f), Peaks[Sfx.Hit]), Normalise(Hit(932f, 560f), Peaks[Sfx.Hit]) },
            [Sfx.Crit] = new[] { Normalise(Crit(1175f, 520f), Peaks[Sfx.Crit]) },
            [Sfx.Hurt] = new[] { Normalise(Hurt(560f), Peaks[Sfx.Hurt]) },
        };

        public float[][] Syllables()
        {
            var result = new float[Vowels.Length][];
            for (int i = 0; i < Vowels.Length; i++) result[i] = Normalise(Syllable(Vowels[i].f1, Vowels[i].f2), 0.5f);
            return result;
        }

        // ---------- Instruments ----------

        /// <summary>Karplus-Strong string: a noise burst circulating through a damped delay line.</summary>
        private float[] Pluck(float hz, float seconds, float decay)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            int period = Mathf.Max(2, Mathf.RoundToInt(Rate / hz));
            var line = new float[period];
            float lp = 0;
            for (int i = 0; i < period; i++)
            {
                lp += (Noise() - lp) * 0.5f; // a soft plectrum: darker excitation
                line[i] = lp;
            }

            int index = 0;
            float body = 0;
            for (int i = 0; i < count; i++)
            {
                int next = (index + 1) % period;
                float sample = line[index];
                line[index] = decay * 0.5f * (sample + line[next]);
                index = next;
                body += (sample - body) * 0.3f; // a wooden body rounds the top end
                data[i] = body * Fade(i, count);
            }

            return data;
        }

        /// <summary>Darbuka "dum": a membrane whose pitch drops as it rings.</summary>
        private static float Dum(float t, float hz)
        {
            const float drop = 26f;
            float phase = 2f * Mathf.PI * (hz * t + hz * 0.6f / drop * (1f - Mathf.Exp(-t * drop)));
            return Mathf.Sin(phase) * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 800f);
        }

        /// <summary>
        /// The knock of a struck body: a tone that drops a little, with two modes above it that
        /// die sooner. It is what a phone's speaker plays of a deep blow, whose membrane it cannot.
        /// </summary>
        private static float Knock(float t, float hz, float damping) =>
            (Mathf.Sin(2f * Mathf.PI * (hz * t + hz * 0.12f / 18f * (1f - Mathf.Exp(-t * 18f)))) * Mathf.Exp(-t * damping)
             + 0.5f * Mathf.Sin(2f * Mathf.PI * hz * 1.61f * t) * Mathf.Exp(-t * damping * 1.6f)
             + 0.22f * Mathf.Sin(2f * Mathf.PI * hz * 2.87f * t) * Mathf.Exp(-t * damping * 2.7f))
            * Mathf.Min(1f, t * 1500f);

        /// <summary>A blade landing: the steel, the body it lands on, and a breath of air.</summary>
        private float[] Hit(float blade, float body) =>
            Mix(Render(0.45f, t => Blade(t, blade, 18f) + Dum(t, 120f) * 0.42f + Knock(t, body, 26f) * 0.4f), Soft(0.025f, 0.3f));

        /// <summary>The same blow gone home: longer steel, a zil over it, a deeper dum.</summary>
        private float[] Crit(float blade, float body) =>
            Mix(Render(1.0f, t => Blade(t, blade, 11f) + Zil(t, 1760f) * 0.4f + Dum(t, 92f) * 0.62f + Knock(t, body, 20f) * 0.4f), Soft(0.03f, 0.35f));

        /// <summary>The hero is struck: no steel in it, a low dull knock.</summary>
        private float[] Hurt(float body) =>
            Mix(Mix(Render(0.6f, t => Dum(t, 60f) * 0.7f + Knock(t, body, 15f) * 0.7f), Scale(Thud(0.2f), 0.6f)), Slap(0.12f, 1300f, 1.4f));

        /// <summary>
        /// The darbuka "dum" the beat games are played by. Under the 82 Hz
        /// membrane (which a phone speaker cannot play at all) sit the head's
        /// ring, a 700 Hz tone dropping a little with two inharmonic modes
        /// above it, and the palm's slap, so the stroke still reads as a deep
        /// "doum" on a small speaker. About half its energy is between 700 Hz
        /// and 5 kHz (SoundCueTests).
        /// </summary>
        private float[] DarbukaDum()
        {
            const float seconds = 0.5f;
            const float drop = 18f;
            var slap = BandNoise(seconds, 1500f, 1.2f);
            var data = new float[slap.Length];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float ring = Mathf.Sin(2f * Mathf.PI * (700f * t + 700f * 0.12f / drop * (1f - Mathf.Exp(-t * drop)))) * Mathf.Exp(-t * 8f)
                             + 0.5f * Mathf.Sin(2f * Mathf.PI * 1130f * t) * Mathf.Exp(-t * 13f)
                             + 0.22f * Mathf.Sin(2f * Mathf.PI * 2010f * t) * Mathf.Exp(-t * 22f);
                ring *= Mathf.Min(1f, t * 1500f);
                data[i] = (Dum(t, 82f) * 0.6f + ring * 0.55f + slap[i] * 0.5f * Mathf.Exp(-t * 55f)) * Fade(i, data.Length);
            }

            return data;
        }

        /// <summary>
        /// Darbuka "tek": a rim slap with the rim's ring (1.85 and 3.3 kHz)
        /// after it, long enough (about 60 ms above -20 dB) to cut through
        /// music on a phone. Short and bright against the dum's deep ring.
        /// </summary>
        private float[] Tek()
        {
            const float seconds = 0.16f;
            var noise = BandNoise(seconds, 2600f, 1.5f);
            var data = new float[noise.Length];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float rim = noise[i] * 0.7f * Mathf.Exp(-t * 34f)
                            + 0.4f * Mathf.Sin(2f * Mathf.PI * 1850f * t) * Mathf.Exp(-t * 26f)
                            + 0.25f * Mathf.Sin(2f * Mathf.PI * 3300f * t) * Mathf.Exp(-t * 45f)
                            + 0.3f * Mathf.Sin(2f * Mathf.PI * 700f * t) * Mathf.Exp(-t * 60f);
                data[i] = rim * Mathf.Min(1f, t * 3000f) * Fade(i, data.Length);
            }

            return Smooth(data, 0.75f);
        }

        /// <summary>
        /// A winch pawl: three quick ticks (30 ms apart, each softer) of a
        /// bright 1.9 kHz tooth over 3 kHz grit. The rhythm tells it from a
        /// single click; the game plays it higher as a chain tightens.
        /// </summary>
        private float[] Ratchet()
        {
            var data = new float[(int)(0.11f * Rate)];
            float[] gains = { 1f, 0.75f, 0.55f };
            for (int k = 0; k < gains.Length; k++)
            {
                var grit = BandNoise(0.05f, 3000f, 2.5f);
                int at = (int)(0.03f * k * Rate);
                for (int i = 0; i < grit.Length && at + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    data[at + i] += (grit[i] * 0.8f + Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.6f) * Mathf.Exp(-t * 85f) * Mathf.Min(1f, t * 3000f) * gains[k];
                }
            }

            for (int i = 0; i < data.Length; i++) data[i] *= Fade(i, data.Length);
            return data;
        }

        /// <summary>The jingles of a bendir, kept in a narrow band so they shimmer, not hiss.</summary>
        private float[] Jingles(float seconds)
        {
            var data = BandNoise(seconds, 3800f, 3f);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                data[i] *= Mathf.Exp(-t * 12f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 23f * t));
            }

            return Smooth(data, 0.7f);
        }

        /// <summary>Finger cymbal: inharmonic partials with a long ring.</summary>
        private static float Zil(float t, float hz) =>
            (Mathf.Sin(2f * Mathf.PI * hz * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * hz * 2.76f * t) + 0.12f * Mathf.Sin(2f * Mathf.PI * hz * 5.4f * t))
            * Mathf.Exp(-t * 4f) * Mathf.Min(1f, t * 2000f);

        /// <summary>A struck blade: a few inharmonic modes that die quickly.</summary>
        private static float Blade(float t, float hz, float damping) =>
            (Mathf.Sin(2f * Mathf.PI * hz * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * hz * 1.48f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * hz * 2.06f * t) + 0.12f * Mathf.Sin(2f * Mathf.PI * hz * 2.84f * t))
            * Mathf.Exp(-t * damping) * Mathf.Min(1f, t * 2000f) * 0.5f;

        /// <summary>Ney: a breathy flute with vibrato, playing Hicaz degrees with legato.</summary>
        private float[] Ney((int degree, float seconds)[] notes, int transpose, float glide = 0.0025f)
        {
            float total = 0;
            foreach (var n in notes) total += n.seconds;
            int count = (int)((total + 0.35f) * Rate);
            var data = new float[count];
            var breath = BandNoise(total + 0.35f, 1100f, 1.2f);
            float phase = 0;
            float hz = 0;
            int sample = 0;
            foreach (var note in notes)
            {
                float target = Tonic * NoteRatio(note.degree) * Semitone(transpose);
                int length = (int)(note.seconds * Rate);
                for (int i = 0; i < length && sample < count; i++, sample++)
                {
                    float t = sample / (float)Rate;
                    hz = hz <= 0 ? target : Mathf.Lerp(hz, target, glide);
                    float vibrato = 1f + 0.005f * Mathf.Sin(2f * Mathf.PI * 5.2f * t) * Mathf.Clamp01(t * 2f);
                    phase += 2f * Mathf.PI * hz * vibrato / Rate;
                    float tone = Mathf.Sin(phase) + 0.18f * Mathf.Sin(2f * phase) + 0.05f * Mathf.Sin(3f * phase);
                    data[sample] = tone * 0.6f + breath[sample] * 0.25f;
                }
            }

            for (; sample < count; sample++) data[sample] = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float attack = Mathf.Clamp01(t / 0.1f);
                float release = Mathf.Clamp01((count - i) / (0.35f * Rate));
                data[i] *= attack * attack * (3f - 2f * attack) * release;
            }

            return data;
        }

        /// <summary>
        /// A short sung vowel: a band-limited glottal tone (harmonics falling off
        /// smoothly, so no buzz) through two formant resonators.
        /// </summary>
        private float[] Syllable(float f1, float f2)
        {
            const float seconds = 0.12f;
            const float f0 = 165f;
            int count = (int)(seconds * Rate);
            var source = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float pitch = f0 * (1f + 0.05f * Mathf.Sin(Mathf.PI * t / seconds));
                float s = 0;
                for (int h = 1; h <= 14; h++) s += Mathf.Sin(2f * Mathf.PI * pitch * h * t) / Mathf.Pow(h, 1.3f);
                source[i] = s;
            }

            var a = Biquad.BandPass(f1, 4f).Run(source);
            var b = Biquad.BandPass(f2, 6f).Run(source);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)count;
                float env = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Mathf.Min(1f, k * 1.15f)); // raised cosine
                data[i] = (a[i] + b[i] * 0.5f + source[i] * 0.04f) * env;
            }

            return data;
        }

        private float[] Swish(float seconds, float from, float to)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            var filter = new Biquad();
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)count;
                filter.SetBandPass(Mathf.Lerp(from, to, k), 1.4f);
                data[i] = filter.Process(Noise()) * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f));
            }

            return Smooth(data, 0.6f);
        }

        /// <summary>A short, dark burst of air for the moment of impact.</summary>
        private float[] Soft(float seconds, float gain)
        {
            var data = BandNoise(seconds, 1500f, 0.8f);
            for (int i = 0; i < data.Length; i++) data[i] *= gain * Mathf.Exp(-i / (float)Rate * 120f);
            return data;
        }

        /// <summary>
        /// The palm on the skin: longer than <see cref="Soft"/>, still gone in a twentieth of a second.
        /// Its noise is its own, so it does not shift the noise the measured cues are made of.
        /// </summary>
        private static float[] Slap(float seconds, float hz, float gain)
        {
            var noise = new System.Random(31);
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = (float)(noise.NextDouble() * 2 - 1);
            data = Biquad.BandPass(hz, 1.1f).Run(data);
            for (int i = 0; i < data.Length; i++) data[i] *= gain * Mathf.Exp(-i / (float)Rate * 55f);
            return data;
        }

        private float[] Thud(float seconds)
        {
            var data = BandNoise(seconds, 300f, 0.9f);
            for (int i = 0; i < data.Length; i++) data[i] *= Mathf.Exp(-i / (float)Rate * 20f);
            return data;
        }

        private static float[] Bubbles()
        {
            int count = (int)(0.42f * Rate);
            var data = new float[count];
            for (int b = 0; b < 4; b++)
            {
                int start = (int)((0.03f + b * 0.085f) * Rate);
                float baseHz = 320f + b * 90f;
                float phase = 0;
                for (int i = 0; i < 0.06f * Rate && start + i < count; i++)
                {
                    float t = i / (float)Rate;
                    phase += 2f * Mathf.PI * baseHz * (1f + t * 16f) / Rate;
                    data[start + i] += Mathf.Sin(phase) * Mathf.Exp(-t * 45f) * Mathf.Min(1f, t * 1500f);
                }
            }

            return data;
        }

        /// <summary>Bone and stone breaking: small woody clicks thinning out.</summary>
        private float[] Grains(float seconds, int grains)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            for (int g = 0; g < grains; g++)
            {
                float at = Mathf.Pow((float)_noise.NextDouble(), 2f) * seconds * 0.8f;
                int start = (int)(at * Rate);
                float hz = 700f + (float)_noise.NextDouble() * 1600f;
                float gain = 1f - at / seconds;
                for (int i = 0; i < 0.02f * Rate && start + i < count; i++)
                {
                    float t = i / (float)Rate;
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * 220f) * gain;
                }
            }

            return data;
        }

        /// <summary>An oud phrase on Hicaz degrees, rendered from the one plucked string.</summary>
        private static float[] Phrase(float[] pluck, int[] degrees, float step)
        {
            var data = new float[(int)((degrees.Length * step + 1.2f) * Rate)];
            for (int i = 0; i < degrees.Length; i++)
            {
                var note = Repitch(pluck, NoteRatio(degrees[i]));
                int start = (int)(i * step * Rate);
                for (int j = 0; j < note.Length && start + j < data.Length; j++) data[start + j] += note[j] * 0.8f;
            }

            return data;
        }

        /// <summary>A cellar: a soft two-string drone, a little air, water dripping onto a string.</summary>
        public float[] Ambience()
        {
            const float seconds = 12f;
            const float fade = 1f;
            int count = (int)((seconds + fade) * Rate);
            var data = new float[count];
            float low = 881f / 12f; // D2, a whole number of cycles per loop
            float fifth = 110f;     // A2
            // Two one-pole passes keep the air under ~500 Hz: a room tone, not hiss.
            var air = Smooth(Smooth(BandNoise(seconds + fade, 320f, 0.7f), 0.1f), 0.1f);
            Normalise(air, 1f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float breathe = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / seconds);
                float drone = 0;
                for (int h = 1; h <= 5; h++)
                {
                    drone += Mathf.Sin(2f * Mathf.PI * low * h * t) / (h * h);
                    drone += 0.5f * Mathf.Sin(2f * Mathf.PI * fifth * h * t) / (h * h);
                }

                data[i] = drone * 0.22f * breathe + air[i] * 0.12f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t * 2f / seconds));
            }

            int[] drips = { 9, 11, 7, 12 };
            for (int d = 0; d < drips.Length; d++)
            {
                var note = Repitch(Oud, NoteRatio(drips[d]));
                int start = (int)((1.2f + d * 2.7f) * Rate);
                for (int j = 0; j < note.Length && start + j < count; j++) data[start + j] += note[j] * 0.12f;
            }

            int loop = (int)(seconds * Rate);
            int overlap = count - loop;
            var looped = new float[loop];
            Array.Copy(data, looped, loop);
            for (int i = 0; i < overlap; i++)
            {
                float k = i / (float)overlap;
                looped[i] = data[i] * k + data[loop + i] * (1f - k);
            }

            return Normalise(looped, 0.45f);
        }

        // ---------- DSP helpers ----------

        private static float[] Render(float seconds, Func<float, float> sample)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = sample(i / (float)Rate) * Fade(i, count);
            return data;
        }

        private float[] BandNoise(float seconds, float hz, float q)
        {
            int count = (int)(seconds * Rate);
            var noise = new float[count];
            for (int i = 0; i < count; i++) noise[i] = Noise();
            return Biquad.BandPass(hz, q).Run(noise);
        }

        /// <summary>One-pole low-pass: 1 leaves the sound alone, smaller is darker.</summary>
        private static float[] Smooth(float[] data, float amount)
        {
            float y = 0;
            for (int i = 0; i < data.Length; i++)
            {
                y += (data[i] - y) * amount;
                data[i] = y;
            }

            return data;
        }

        public static float[] Repitch(float[] source, float ratio)
        {
            int count = (int)(source.Length / ratio);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float x = i * ratio;
                int a = (int)x;
                int b = Mathf.Min(a + 1, source.Length - 1);
                data[i] = Mathf.Lerp(source[a], source[b], x - a);
            }

            return data;
        }

        public static float[] Mix(float[] a, float[] b)
        {
            var data = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < a.Length; i++) data[i] += a[i];
            for (int i = 0; i < b.Length; i++) data[i] += b[i];
            return data;
        }

        public static float[] Delay(float[] source, float seconds)
        {
            int offset = (int)(seconds * Rate);
            var data = new float[source.Length + offset];
            Array.Copy(source, 0, data, offset, source.Length);
            return data;
        }

        public static float[] Scale(float[] source, float gain)
        {
            var data = new float[source.Length];
            for (int i = 0; i < source.Length; i++) data[i] = source[i] * gain;
            return data;
        }

        /// <summary>Removes DC offset first (a 15 Hz high-pass), then scales to the peak.</summary>
        public static float[] Normalise(float[] data, float peak)
        {
            float previous = 0, held = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i];
                held = x - previous + 0.997f * held;
                previous = x;
                data[i] = held;
            }

            float max = 0;
            foreach (float s in data) max = Mathf.Max(max, Mathf.Abs(s));
            if (max <= 0) return data;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            return data;
        }

        private float Noise() => (float)(_noise.NextDouble() * 2 - 1);

        /// <summary>A few milliseconds of fade at the end so nothing clicks off.</summary>
        private static float Fade(int i, int count) => Mathf.Clamp01((count - i) / 96f);

        /// <summary>RBJ biquad band-pass (constant peak gain).</summary>
        private sealed class Biquad
        {
            private float _b0, _b2, _a1, _a2;
            private float _x1, _x2, _y1, _y2;

            public static Biquad BandPass(float hz, float q)
            {
                var filter = new Biquad();
                filter.SetBandPass(hz, q);
                return filter;
            }

            public void SetBandPass(float hz, float q)
            {
                float w = 2f * Mathf.PI * Mathf.Min(hz, Rate * 0.45f) / Rate;
                float alpha = Mathf.Sin(w) / (2f * q);
                float a0 = 1f + alpha;
                _b0 = alpha / a0;
                _b2 = -alpha / a0;
                _a1 = -2f * Mathf.Cos(w) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = _b0 * x + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }

            public float[] Run(float[] input)
            {
                var output = new float[input.Length];
                for (int i = 0; i < input.Length; i++) output[i] = Process(input[i]);
                return output;
            }
        }
    }
}
