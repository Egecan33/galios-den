using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The challenge views' colours, after the heir's eyes. DESIGN's rules:
    /// obsidian and gold for chrome, red only for danger, teal for magic and
    /// dodges, never green (that is healing). A Colorblind heir gets every cue
    /// colour as its own grey, so brightness and the shape cues (spiked ring,
    /// striped bar, arrows) still tell them apart.
    /// </summary>
    public sealed class ChallengeTheme
    {
        private static readonly Color GoldBase = new Color(1f, 0.82f, 0.25f);
        private static readonly Color GoldPaleBase = new Color(1f, 0.93f, 0.66f);
        private static readonly Color AmberBase = new Color(0.88f, 0.55f, 0.13f);
        private static readonly Color IvoryBase = new Color(0.96f, 0.93f, 0.86f);
        private static readonly Color TealBase = new Color(0.31f, 0.89f, 0.82f);
        private static readonly Color DangerBase = new Color(1f, 0.23f, 0.23f);
        private static readonly Color MissBase = new Color(1f, 0.36f, 0.45f);
        private static readonly Color FeintBase = new Color(0.72f, 0.55f, 1f);
        private static readonly Color EmberBase = new Color(1f, 0.48f, 0.1f);

        public static readonly Color Obsidian = new Color(0.07f, 0.045f, 0.1f, 0.9f);
        public static readonly Color ObsidianSoft = new Color(0.07f, 0.045f, 0.1f, 0.55f);
        public static readonly Color Ink = Color.white;

        public ChallengeTheme(bool colorblind = false)
        {
            Colorblind = colorblind;
        }

        public bool Colorblind { get; }

        /// <summary>Perfect, parries, the Charge bar, crits.</summary>
        public Color Gold => Pick(GoldBase);

        public Color GoldPale => Pick(GoldPaleBase);

        public Color Amber => Pick(AmberBase);

        /// <summary>Good answers and neutral cues.</summary>
        public Color Ivory => Pick(IvoryBase);

        /// <summary>Dodges, magic, the trace ink.</summary>
        public Color Teal => Pick(TealBase);

        /// <summary>Heavy Slams, bolts, spikes, the red zone: what hurts.</summary>
        public Color Danger => Pick(DangerBase);

        public Color Miss => Pick(MissBase);

        /// <summary>Feints and decoys when the Hex Thread shows them.</summary>
        public Color Feint => Pick(FeintBase);

        public Color Ember => Pick(EmberBase);

        /// <summary>A colour as this heir sees it.</summary>
        public Color Pick(Color color)
        {
            if (!Colorblind) return color;
            float l = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
            return new Color(l, l, l, color.a);
        }

        public static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);
    }
}
