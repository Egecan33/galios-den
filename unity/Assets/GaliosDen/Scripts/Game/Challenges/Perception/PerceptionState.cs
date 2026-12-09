using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// How this heir perceives a challenge, from their genes and timing
    /// profile. The rules already live in <see cref="TimingProfile"/> (fading
    /// rings, mirrored swipes, radii, extra time); this is only what the eyes
    /// and ears get. Views read it; nothing here changes a verdict.
    /// </summary>
    public sealed class PerceptionState
    {
        /// <summary>DESIGN: a Nearsighted heir sees cues only in the last 60% of a windup.</summary>
        public const float NearsightedReveal = 0.4f;

        /// <summary>DESIGN: a Paranoid heir sees every tell 0.15 s early.</summary>
        public const float ParanoidLead = 0.15f;

        private static readonly List<GeneId> NoGenes = new List<GeneId>();

        public PerceptionState()
            : this(NoGenes, TimingProfile.Default, false, false)
        {
        }

        public PerceptionState(IReadOnlyList<GeneId> genes, TimingProfile timing, bool reducedMotion, bool beatPips)
        {
            genes = genes ?? NoGenes;
            timing = timing ?? TimingProfile.Default;
            Timing = timing;
            ReducedMotion = reducedMotion;
            Colorblind = Has(genes, GeneId.Colorblind);
            Nearsighted = Has(genes, GeneId.Nearsighted);
            NightBlind = Has(genes, GeneId.NightBlind);
            WordBlind = Has(genes, GeneId.WordBlind);
            Upturned = Has(genes, GeneId.TopsyTurvy);
            EagleEye = Has(genes, GeneId.EagleEye);
            ToneDeaf = Has(genes, GeneId.ToneDeaf) || timing.Silent;
            PerfectPitch = Has(genes, GeneId.PerfectPitch);
            MirrorHanded = Has(genes, GeneId.MirrorHanded) || timing.MirrorSwipes;
            Seasick = Has(genes, GeneId.Seasick);
            Daydreamer = Has(genes, GeneId.Daydreamer);
            GhostTouched = Has(genes, GeneId.GhostTouched) || timing.NeverFadeRings;
            Paranoid = Has(genes, GeneId.Paranoid);
            ShakyHands = Has(genes, GeneId.ShakyHands);
            SteadyHands = Has(genes, GeneId.SteadyHands);
            Clumsy = Has(genes, GeneId.Clumsy) || timing.SlipChance > 0;
            Bookworm = Has(genes, GeneId.Bookworm);
            Squeamish = Has(genes, GeneId.Squeamish);
            Optimist = Has(genes, GeneId.Optimist);
            BeatPips = beatPips || PerfectPitch;
            FeintTell = timing.FeintTell;
            Theme = new ChallengeTheme(Colorblind);
        }

        public TimingProfile Timing { get; }

        public ChallengeTheme Theme { get; }

        public bool ReducedMotion { get; }

        /// <summary>Cue colours become greys; the den is desaturated.</summary>
        public bool Colorblind { get; }

        /// <summary>Cues appear late; the whole picture is blurred, interface and all.</summary>
        public bool Nearsighted { get; }

        /// <summary>The screen's edges are dark (the rings' fade is a rule, in the profile).</summary>
        public bool NightBlind { get; }

        /// <summary>Some words on screen are gibberish in Greek letters; numbers stay.</summary>
        public bool WordBlind { get; }

        /// <summary>Topsy-Turvy: the finished picture is shown upside down, and touches turn with it.</summary>
        public bool Upturned { get; }

        /// <summary>Perfect windows are drawn bright, with a preview tick just before the moment.</summary>
        public bool EagleEye { get; }

        /// <summary>No beat or chant sounds.</summary>
        public bool ToneDeaf { get; }

        public bool PerfectPitch { get; }

        /// <summary>Arrows are drawn as shown, with a mirror badge; the profile mirrors the rule.</summary>
        public bool MirrorHanded { get; }

        /// <summary>The camera and the stage sway; strike lines drift.</summary>
        public bool Seasick { get; }

        /// <summary>No verb pills: read the tell.</summary>
        public bool Daydreamer { get; }

        /// <summary>Rings never fade and glow pale.</summary>
        public bool GhostTouched { get; }

        /// <summary>Tells show early; decoy rings (a rule) appear.</summary>
        public bool Paranoid { get; }

        /// <summary>The trace ink trembles.</summary>
        public bool ShakyHands { get; }

        public bool SteadyHands { get; }

        /// <summary>Slipped slashes are called out.</summary>
        public bool Clumsy { get; }

        public bool Bookworm { get; }

        /// <summary>For the HUD: no damage numbers, no enemy HP bar.</summary>
        public bool Squeamish { get; }

        /// <summary>For the HUD: the HP bar always looks full.</summary>
        public bool Optimist { get; }

        /// <summary>Beat pips always shown: Perfect Pitch, or the Bard's passive.</summary>
        public bool BeatPips { get; }

        /// <summary>Hex Thread: feints flash purple as they start.</summary>
        public bool FeintTell { get; }

        public bool HideVerbs => Daydreamer;

        /// <summary>How long before a challenge starts its tell shows.</summary>
        public float TellLead => Paranoid ? ParanoidLead : 0f;

        /// <summary>
        /// How visible a cue is at <paramref name="progress"/> (0 as it appears,
        /// 1 at its moment): Nearsighted hides the first 40%.
        /// </summary>
        public float CueAlpha(double progress)
        {
            if (!Nearsighted) return 1f;
            return Mathf.Clamp01(((float)progress - NearsightedReveal) / 0.08f);
        }

        /// <summary>A stage sway offset for Seasick, in canvas units and degrees.</summary>
        public void Sway(float time, out Vector2 offset, out float degrees)
        {
            if (!Seasick)
            {
                offset = Vector2.zero;
                degrees = 0f;
                return;
            }

            float amount = ReducedMotion ? 0.35f : 1f;
            offset = new Vector2(Mathf.Sin(time * 0.71f) * 9f, Mathf.Sin(time * 0.53f + 1.3f) * 7f) * amount;
            degrees = Mathf.Sin(time * 0.61f + 0.4f) * 0.7f * amount;
        }

        /// <summary>How far a strike line drifts for a Seasick heir, in canvas units.</summary>
        public float Drift(float time) => Seasick ? Mathf.Sin(time * 1.37f) * 14f * (ReducedMotion ? 0.4f : 1f) : 0f;

        public static bool Has(IReadOnlyList<GeneId> genes, GeneId gene)
        {
            if (genes == null) return false;
            for (int i = 0; i < genes.Count; i++) if (genes[i] == gene) return true;
            return false;
        }
    }
}
