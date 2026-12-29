using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Every colour in the game. Judgement colours never carry meaning alone:
    /// each also has its own word and ring shape (see docs/design/studio.json, art.rules).
    /// </summary>
    public static class Palette
    {
        // The den
        public static readonly Color Night = Hex(0x1B1426);
        public static readonly Color Fog = Hex(0x241A33);
        public static readonly Color Stone = Hex(0x3B3350);
        public static readonly Color StoneLight = Hex(0x5A4E73);
        public static readonly Color StoneDark = Hex(0x2A2339);
        public static readonly Color Moss = Hex(0x3E6B4F);
        public static readonly Color Wood = Hex(0x6B4A3A);
        public static readonly Color Torch = Hex(0xFFB347);
        public static readonly Color Flame = Hex(0xFF7A1A);
        public static readonly Color Ember = Hex(0xFFD166);

        // The hero
        public static readonly Color HeroTunic = Hex(0x3D7BF2);
        public static readonly Color Steel = Hex(0xD9DEE8);
        public static readonly Color SteelDark = Hex(0x8A93A6);
        public static readonly Color Cape = Hex(0xE2405A);
        public static readonly Color Skin = Hex(0xF2C29B);
        public static readonly Color Leather = Hex(0x5B3A29);

        // Rewards and resources
        public static readonly Color Gold = Hex(0xFFD23F);
        public static readonly Color GoldDark = Hex(0xC9941A);
        public static readonly Color Health = Hex(0xFF4D6D);
        public static readonly Color Rage = Hex(0xB15CFF);

        // Judgements
        public static readonly Color Perfect = Hex(0xFFE66D);
        public static readonly Color Good = Hex(0x7CF29A);
        public static readonly Color Miss = Hex(0xFF5D73);
        public static readonly Color Heavy = Hex(0xFF3B3B);
        public static readonly Color MonkOnly = Hex(0xC59BFF);

        // Galio the Gatekeeper and his servants: violet masonry with plum
        // joints, taupe lichen and old candle wax, dark iron, amber seam light
        // in his arches and pale teal in his eye slots and gate sigils.
        public static readonly Color GalioStone = Hex(0x886780);
        public static readonly Color GalioStoneLight = Hex(0xA38299);
        public static readonly Color GalioStoneDark = Hex(0x6A4E66);
        public static readonly Color GalioStoneDeep = Hex(0x3A2839);
        public static readonly Color GalioShadow = Hex(0x4C364D);
        public static readonly Color GalioMoss = Hex(0x9C8967);
        public static readonly Color GalioMossDark = Hex(0x786847);
        public static readonly Color GalioWax = Hex(0xF2D1A8);
        public static readonly Color GalioIron = Hex(0x493D50);
        public static readonly Color GalioIronLight = Hex(0x6E5E74);
        public static readonly Color GalioRust = Hex(0x8A5038);
        public static readonly Color GalioBrass = Hex(0xC98A3E);
        public static readonly Color GalioGlow = Hex(0xF29440);
        public static readonly Color GalioGlowHot = Hex(0xFFAB40);
        public static readonly Color GalioGlowDeep = Hex(0xCE732F);
        public static readonly Color GalioCore = Hex(0xFFE46A);
        public static readonly Color GalioSigil = Hex(0x74EAE5);
        public static readonly Color GalioDust = Hex(0xBC9FA7);

        // Interface
        public static readonly Color Ink = Hex(0xFFFFFF);
        public static readonly Color InkSoft = Hex(0xCFC6E6);
        public static readonly Color Panel = new Color(0.07f, 0.05f, 0.11f, 0.88f);
        public static readonly Color PanelEdge = Hex(0x4A3B66);
        public static readonly Color Button = Hex(0xFFD23F);
        public static readonly Color ButtonInk = Hex(0x2A1B07);
        public static readonly Color ButtonAlt = Hex(0x3D7BF2);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
