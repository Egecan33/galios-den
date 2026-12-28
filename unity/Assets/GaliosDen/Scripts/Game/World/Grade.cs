using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The colour finish of a place or a scene, on High only: what its darks and
    /// lights lean to, how full its colour and contrast are, how far bright
    /// things bloom and how dark the corners get. A zero struct counts as
    /// "none given" and reads as <see cref="Plain"/>.
    /// </summary>
    public struct Grade
    {
        /// <summary>What the darks and the lights lean to; half grey is neutral, alpha is how far.</summary>
        public Color Darks, Lights;

        /// <summary>1 leaves colour or contrast as it is.</summary>
        public float Saturation, Contrast;

        /// <summary>How strongly bright things glow into their surroundings.</summary>
        public float Bloom;

        /// <summary>How dark the corners of the picture get, 0 to 1.</summary>
        public float Vignette;

        public static Grade Plain => new Grade
        {
            Darks = new Color(0.5f, 0.5f, 0.5f, 0f),
            Lights = new Color(0.5f, 0.5f, 0.5f, 0f),
            Saturation = 1f,
            Contrast = 1f,
            Bloom = 0.55f,
            Vignette = 0.2f,
        };

        public Grade OrPlain => Saturation <= 0f && Contrast <= 0f ? Plain : this;

        public static Grade Lerp(Grade a, Grade b, float t)
        {
            a = a.OrPlain;
            b = b.OrPlain;
            return new Grade
            {
                Darks = Color.Lerp(a.Darks, b.Darks, t),
                Lights = Color.Lerp(a.Lights, b.Lights, t),
                Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t),
                Contrast = Mathf.Lerp(a.Contrast, b.Contrast, t),
                Bloom = Mathf.Lerp(a.Bloom, b.Bloom, t),
                Vignette = Mathf.Lerp(a.Vignette, b.Vignette, t),
            };
        }
    }
}
