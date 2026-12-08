using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The three type families from DESIGN ("Type, text and the look of the
    /// UI") and the two SDF materials whose shader variants the build must
    /// keep. Lives in Resources so the bootstrap finds it; created by the
    /// editor menu item Galio's Den/Set Up Type. The TMP font assets are made
    /// from these TTFs at start-up (dynamic SDF), which works the same in the
    /// editor and in WebGL and keeps megabytes of atlas out of the repository.
    /// </summary>
    public sealed class TypeArt : ScriptableObject
    {
        [Tooltip("Cinzel: title, banners, names, verbs, numbers that matter.")]
        public Font display;

        [Tooltip("Inter Regular: body text in cards.")]
        public Font ui;

        [Tooltip("Inter SemiBold: labels, buttons, chips.")]
        public Font uiSemiBold;

        [Tooltip("Inter Bold: counters (HP, gold, Focus).")]
        public Font uiBold;

        [Tooltip("IM Fell English: stories, inscriptions, flavour.")]
        public Font lore;

        [Tooltip("IM Fell English Italic: quotes and fates.")]
        public Font loreItalic;

        [Tooltip("TMP Mobile SDF with OUTLINE_ON: text over the 3D world.")]
        public Material outline;

        [Tooltip("TMP Mobile SDF with OUTLINE_ON and UNDERLAY_ON: gold display text with a warm glow.")]
        public Material glow;
    }
}
