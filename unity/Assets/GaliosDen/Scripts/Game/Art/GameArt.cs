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
