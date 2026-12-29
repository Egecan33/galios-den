using System;
using System.Linq;
using GaliosDen.Game.Audio;
using NUnit.Framework;

namespace GaliosDen.Game.EditTests
{
    /// <summary>The recorded effects: all there, starting at once, never clipping, at the loudness of the sound they stand in for.</summary>
    public sealed class SoundPackTests
    {
        private static readonly Sfx[] Expected =
        {
            Sfx.Swing, Sfx.Hit, Sfx.Crit, Sfx.Hurt, Sfx.Whiff, Sfx.Coin, Sfx.Tink, Sfx.Potion, Sfx.Shatter, Sfx.Roar, Sfx.Click, Sfx.Slam,
            Sfx.Page, Sfx.Equip, Sfx.Repair, Sfx.PackTear, Sfx.Shards,
        };

        /// <summary>Blows and taps: the ear must have them with the picture.</summary>
        private static readonly Sfx[] AtOnce = { Sfx.Hit, Sfx.Crit, Sfx.Hurt, Sfx.Tink, Sfx.Click, Sfx.Slam };

        private static SoundPack _pack;

        private static SoundPack Pack => _pack ?? (_pack = SoundPack.Load());

        [Test]
        public void Every_recorded_effect_is_in_the_pack_and_nothing_else()
        {
            CollectionAssert.AreEquivalent(Expected, Pack.Effects.Keys);
            Assert.That(Pack.Ambience.HasValue, Is.True, "the den's air");
        }

        [Test]
        public void The_blows_heard_most_have_several_takes()
        {
            Assert.That(Pack.Effects[Sfx.Hit].Count, Is.GreaterThanOrEqualTo(4));
            foreach (var sfx in new[] { Sfx.Crit, Sfx.Hurt, Sfx.Swing, Sfx.Coin }) Assert.That(Pack.Effects[sfx].Count, Is.GreaterThanOrEqualTo(3), sfx.ToString());
        }

        [Test]
        public void The_sounds_a_game_is_played_by_have_no_recording()
        {
            foreach (var cue in CueLevels.All.Where(c => !c.IsNote && c.Sfx != Sfx.Swing)) Assert.That(Pack.Effects.ContainsKey(cue.Sfx), Is.False, cue.Name);
        }

        [TestCaseSource(nameof(AtOnce))]
        public void A_blow_is_heard_at_once(Sfx sfx)
        {
            foreach (var take in Pack.Effects[sfx])
            {
                float peak = take.Samples.Max(Math.Abs);
                int first = Array.FindIndex(take.Samples, s => Math.Abs(s) > peak * 0.35f);
                Assert.That(first / (float)take.Rate, Is.LessThan(0.02f), sfx + ": seconds before it is heard");
            }
        }

        [TestCaseSource(nameof(Expected))]
        public void A_recording_is_as_loud_as_the_sound_it_stands_in_for(Sfx sfx)
        {
            float like = SoundPack.Loudness(new SoundSynth().Effects()[sfx], SoundSynth.Rate);
            foreach (var take in Pack.Effects[sfx])
            {
                var levelled = SoundPack.Levelled(take, like);
                Assert.That(levelled.Max(Math.Abs), Is.LessThanOrEqualTo(0.951f), sfx + " clips");
                float db = 20f * (float)Math.Log10(SoundPack.Loudness(levelled, take.Rate) / like);
                Assert.That(db, Is.InRange(-6f, 0.1f), sfx + ": dB from the made sound");
            }
        }

        [Test]
        public void Every_recording_ends_in_silence_and_the_den_loops_without_a_step()
        {
            foreach (var pair in Pack.Effects)
                foreach (var take in pair.Value)
                    Assert.That(take.Samples.Skip(take.Samples.Length - 20).Max(Math.Abs), Is.LessThan(0.03f), pair.Key.ToString());
            var air = Pack.Ambience.Value;
            Assert.That(air.Seconds, Is.GreaterThan(8f));
            Assert.That(Math.Abs(air.Samples[0] - air.Samples[air.Samples.Length - 1]), Is.LessThan(0.15f));
        }

        [Test]
        public void A_file_that_is_not_a_pack_is_refused()
        {
            Assert.That(() => SoundPack.Read(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }), Throws.Exception);
        }
    }
}
