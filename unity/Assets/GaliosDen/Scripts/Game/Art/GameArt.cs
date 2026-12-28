using TMPro;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// The handful of assets the code-built world needs. Created by the editor
    /// setup step, referenced from the scene so every shader ships in the build.
    /// </summary>
    [CreateAssetMenu(menuName = "Galio's Den/Game Art", fileName = "GameArt")]
    public sealed class GameArt : ScriptableObject
    {
        [Tooltip("GaliosDen/Toon: characters and the dungeon.")]
        public Material toon;

        [Tooltip("GaliosDen/Toon reading vertex colours: baked level geometry.")]
        public Material toonBaked;

        private Material _masonry;

        /// <summary>
        /// <see cref="toonBaked"/> for walls, floors and props: a low rim strength, by which
        /// the toon shader tells masonry from the cast. One shared copy, made once.
        /// </summary>
        public Material Masonry
        {
            get
            {
                if (_masonry == null && toonBaked != null)
                {
                    _masonry = new Material(toonBaked) { name = "Masonry", hideFlags = HideFlags.HideAndDontSave };
                    _masonry.SetFloat("_RimStrength", MasonryRim);
                }

                return _masonry;
            }
        }

        /// <summary>The rim strength of everything built of stone and wood; the cast is at 0.35 and up.</summary>
        public const float MasonryRim = 0.15f;

        private Material _water;
        private Material _mirror;
        private Material _mirrorGlow;

        /// <summary>The skin of still water, drawn over whatever lies under it. Made once from the shader in Resources, so old art assets need no change.</summary>
        public Material Water
        {
            get
            {
                if (_water == null) _water = new Material(Resources.Load<Shader>("GaliosDenWater")) { name = "Water", hideFlags = HideFlags.HideAndDontSave };
                return _water;
            }
        }

        private Material _sky;

        /// <summary>The dusk over the Hall and its clouds: vertex colour, drawn first, never fogged.</summary>
        public Material Sky
        {
            get
            {
                if (_sky == null) _sky = new Material(Resources.Load<Shader>("GaliosDenSky")) { name = "Sky", hideFlags = HideFlags.HideAndDontSave };
                return _sky;
            }
        }

        /// <summary>The place's image in the water: the baked meshes again, upside down (see GaliosDenMirror).</summary>
        public Material Mirror
        {
            get
            {
                if (_mirror != null) return _mirror;
                _mirror = new Material(Resources.Load<Shader>("GaliosDenMirror")) { name = "Mirror", hideFlags = HideFlags.HideAndDontSave };
                _mirror.SetFloat("_UseVertexColor", 1f);
                _mirror.SetFloat("_RimStrength", MasonryRim);
                return _mirror;
            }
        }

        /// <summary>The lamps' glow in the water: the additive material, drawn before the water's skin.</summary>
        public Material MirrorGlow
        {
            get
            {
                if (_mirrorGlow == null && glowAdditive != null)
                {
                    _mirrorGlow = new Material(glowAdditive) { name = "MirrorGlow", hideFlags = HideFlags.HideAndDontSave, renderQueue = Water.renderQueue - 10 };
                }

                return _mirrorGlow;
            }
        }

        [Tooltip("GaliosDen/Unlit: eyes, flames, runes.")]
        public Material unlit;

        [Tooltip("GaliosDen/SoftGlow with additive blending: sparks, flames, auras.")]
        public Material glowAdditive;

        [Tooltip("GaliosDen/SoftGlow with alpha blending: dust, smoke, blob shadows.")]
        public Material glowAlpha;

        [Tooltip("TextMesh Pro font used by every label.")]
        public TMP_FontAsset font;

        /// <summary>The font's material with the outline keyword on, so builds keep that shader variant.</summary>
        public Material fontOutline;
    }
}
