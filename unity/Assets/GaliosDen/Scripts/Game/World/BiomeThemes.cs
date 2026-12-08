using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Everything that makes a biome look like its own place: its name, the
    /// stone and trim it is built from, its fog, its key, rim and fire light,
    /// and a tint the interface can borrow. Read-only once built.
    /// </summary>
    public sealed class BiomeTheme
    {
        public BiomeId Id { get; private set; }
        public string Name { get; private set; }

        /// <summary>One line under the name on the floor banner.</summary>
        public string Subtitle { get; private set; }

        /// <summary>The floor this variant was made for (1 for the base theme).</summary>
        public int Floor { get; private set; }

        // Building materials.
        public Color Stone { get; private set; }
        public Color StoneLight { get; private set; }
        public Color StoneDark { get; private set; }
        public Color Ground { get; private set; }
        public Color GroundLight { get; private set; }
        public Color Grout { get; private set; }

        /// <summary>Metal and inlay: gold in the library, iron in the crypt.</summary>
        public Color Trim { get; private set; }

        /// <summary>Cloth: banners, rugs, the carpet runner.</summary>
        public Color Cloth { get; private set; }

        /// <summary>The biome's own glow: candlelight, green fire, lava, moonlight, veins.</summary>
        public Color Accent { get; private set; }

        /// <summary>A second glow for contrast (the Deep's magenta veins, the library's gold runes).</summary>
        public Color AccentAlt { get; private set; }

        // Atmosphere.
        public Color Fog { get; private set; }
        public float FogStart { get; private set; }
        public float FogEnd { get; private set; }
        public Color AmbientTop { get; private set; }
        public Color AmbientBottom { get; private set; }
        public Color Rim { get; private set; }
        public Color Key { get; private set; }
        public float KeyIntensity { get; private set; }
        public Vector3 KeyEuler { get; private set; }

        /// <summary>Colour of real fire light and of flames.</summary>
        public Color Fire { get; private set; }
        public Color FireCore { get; private set; }

        /// <summary>Colour of the drifting motes.</summary>
        public Color Mote { get; private set; }

        /// <summary>How strongly the baked glow of a segment breathes (0 still, 0.2 lively).</summary>
        public float GlowPulse { get; private set; }

        /// <summary>A tint for interface chrome on this biome's floors: banners, frames, the floor label.</summary>
        public Color UiTint { get; private set; }

        internal static BiomeTheme Crypt() => new BiomeTheme
        {
            Id = BiomeId.Crypt,
            Name = "The Crypt",
            Subtitle = "Cold stone, and candles nobody lit",
            Floor = 1,
            // Concept 07: a warm, lifted violet, with the far end hazed rather than black.
            Stone = Palette.Hex(0x5E3C79),
            StoneLight = Palette.Hex(0x7E5698),
            StoneDark = Palette.Hex(0x3A2452),
            Ground = Palette.Hex(0x55396F),
            GroundLight = Palette.Hex(0x6B4A88),
            Grout = Palette.Hex(0x1F1230),
            Trim = Palette.Hex(0x8F8AA8),
            Cloth = Palette.Hex(0x4B2E83),
            Accent = Palette.Hex(0xFFB347),
            AccentAlt = Palette.Hex(0xB9A7FF),
            Fog = Palette.Hex(0x3A2259),
            FogStart = 9f,
            FogEnd = 50f,
            AmbientTop = Palette.Hex(0x6C4E98),
            AmbientBottom = Palette.Hex(0x2C1C44),
            Rim = Palette.Hex(0xC9B8FF),
            Key = new Color(0.86f, 0.74f, 0.96f),
            KeyIntensity = 0.8f,
            KeyEuler = new Vector3(52f, -35f, 0f),
            Fire = Palette.Hex(0xFFB347),
            FireCore = Palette.Hex(0xFFF1C2),
            Mote = Palette.Hex(0xD9CCFF),
            GlowPulse = 0.08f,
            UiTint = Palette.Hex(0xA898FF),
        };

        internal static BiomeTheme HexLibrary() => new BiomeTheme
        {
            Id = BiomeId.HexLibrary,
            Name = "The Hex Library",
            Subtitle = "Every book here reads you back",
            Floor = 4,
            // Concept 07: navy shelves and indigo stone, gold rails and seams, a maroon runner, teal glow.
            Stone = Palette.Hex(0x2C2F60),
            StoneLight = Palette.Hex(0x3D4280),
            StoneDark = Palette.Hex(0x1A1B3E),
            Ground = Palette.Hex(0x2F3466),
            GroundLight = Palette.Hex(0x3A4078),
            Grout = Palette.Hex(0x10122A),
            Trim = Palette.Hex(0xE3B341),
            Cloth = Palette.Hex(0x7A1E45),
            Accent = Palette.Hex(0x4CFFB0),
            AccentAlt = Palette.Hex(0xFFD36B),
            Fog = Palette.Hex(0x141535),
            FogStart = 8f,
            FogEnd = 40f,
            AmbientTop = Palette.Hex(0x4C4F92),
            AmbientBottom = Palette.Hex(0x15162F),
            Rim = Palette.Hex(0x9FFFE0),
            Key = new Color(0.96f, 0.9f, 0.78f),
            KeyIntensity = 0.68f,
            KeyEuler = new Vector3(55f, 30f, 0f),
            Fire = Palette.Hex(0x4CFFB0),
            FireCore = Palette.Hex(0xE2FFF2),
            Mote = Palette.Hex(0xFFDF8A),
            GlowPulse = 0.12f,
            UiTint = Palette.Hex(0x4FE0C8),
        };

        internal static BiomeTheme OssuaryForge() => new BiomeTheme
        {
            Id = BiomeId.OssuaryForge,
            Name = "The Ossuary Forge",
            Subtitle = "Bones in the walls, fire in the floor",
            Floor = 7,
            // Concept 07: ember brick and bone over plum iron, lava light from below.
            Stone = Palette.Hex(0x4A2442),
            StoneLight = Palette.Hex(0x6B3552),
            StoneDark = Palette.Hex(0x2A1426),
            Ground = Palette.Hex(0x553760),
            GroundLight = Palette.Hex(0x684474),
            Grout = Palette.Hex(0x1A0C16),
            Trim = Palette.Hex(0x6F6A6A),
            Cloth = Palette.Hex(0x5E2A1A),
            Accent = Palette.Hex(0xFF6A1A),
            AccentAlt = Palette.Hex(0xFFD166),
            Fog = Palette.Hex(0x2C1226),
            FogStart = 8f,
            FogEnd = 46f,
            AmbientTop = Palette.Hex(0x5A3C70),
            AmbientBottom = Palette.Hex(0x2A1030),
            Rim = Palette.Hex(0xFFB27A),
            Key = new Color(0.86f, 0.72f, 0.95f),
            KeyIntensity = 0.55f,
            KeyEuler = new Vector3(48f, -20f, 0f),
            Fire = Palette.Hex(0xFF7A1A),
            FireCore = Palette.Hex(0xFFE08A),
            Mote = Palette.Hex(0xFF9A3A),
            GlowPulse = 0.22f,
            UiTint = Palette.Hex(0xFF8A3D),
        };

        internal static BiomeTheme ShadowCourt() => new BiomeTheme
        {
            Id = BiomeId.ShadowCourt,
            Name = "The Shadow Court",
            Subtitle = "The moon is the only guest still welcome",
            Floor = 10,
            // Concept 07: indigo marble and a plum runner, gold trim, moonlight from the left.
            Stone = Palette.Hex(0x332942),
            StoneLight = Palette.Hex(0x463A5E),
            StoneDark = Palette.Hex(0x1A1426),
            Ground = Palette.Hex(0x51465F),
            GroundLight = Palette.Hex(0x2C2440),
            Grout = Palette.Hex(0x0E0A16),
            Trim = Palette.Hex(0xDBAC55),
            Cloth = Palette.Hex(0x8C2A4E),
            Accent = Palette.Hex(0xDED8F5),
            AccentAlt = Palette.Hex(0xFF6B4A),
            Fog = Palette.Hex(0x1E1730),
            FogStart = 9f,
            FogEnd = 38f,
            AmbientTop = Palette.Hex(0x4A3C6E),
            AmbientBottom = Palette.Hex(0x140F20),
            Rim = Palette.Hex(0xD8CCFF),
            Key = new Color(0.8f, 0.78f, 1f),
            KeyIntensity = 0.85f,
            KeyEuler = new Vector3(58f, 38f, 0f),
            Fire = Palette.Hex(0xFF9A4A),
            FireCore = Palette.Hex(0xFFE6C8),
            Mote = Palette.Hex(0xDED8F5),
            GlowPulse = 0.04f,
            UiTint = Palette.Hex(0xE04A5F),
        };

        internal static BiomeTheme Deep() => new BiomeTheme
        {
            Id = BiomeId.Deep,
            Name = "The Deep",
            Subtitle = "Below the floors that have names",
            Floor = 13,
            // Concept 07: a flooded cistern in violet stone, amber lanterns, indigo haze.
            Stone = Palette.Hex(0x584473),
            StoneLight = Palette.Hex(0x6E5A8C),
            StoneDark = Palette.Hex(0x2C2950),
            Ground = Palette.Hex(0x5A4878),
            GroundLight = Palette.Hex(0x6A5888),
            Grout = Palette.Hex(0x16132A),
            Trim = Palette.Hex(0x93634E),
            Cloth = Palette.Hex(0x4A1830),
            Accent = Palette.Hex(0x5CF2FF),
            AccentAlt = Palette.Hex(0xBA80E6),
            Fog = Palette.Hex(0x2A2450),
            FogStart = 8f,
            FogEnd = 34f,
            AmbientTop = Palette.Hex(0x5A4C86),
            AmbientBottom = Palette.Hex(0x1A1630),
            Rim = Palette.Hex(0xB8A8FF),
            Key = new Color(0.78f, 0.74f, 1f),
            KeyIntensity = 0.6f,
            KeyEuler = new Vector3(50f, -10f, 0f),
            Fire = Palette.Hex(0xFFAD4A),
            FireCore = Palette.Hex(0xFFE6B8),
            Mote = Palette.Hex(0xB8A8FF),
            GlowPulse = 0.18f,
            UiTint = Palette.Hex(0x8F6BFF),
        };

        /// <summary>
        /// The same biome a little deeper. Within a biome each floor dims slightly
        /// and the boss floor's fire runs hotter. In the Deep every floor is
        /// darker and its glows more saturated than the last.
        /// </summary>
        internal BiomeTheme At(int floor)
        {
            var t = (BiomeTheme)MemberwiseClone();
            t.Floor = floor;
            int step = Mathf.Max(0, floor - Floor);
            if (Id == BiomeId.Deep)
            {
                float dark = Mathf.Clamp01(step * BiomeThemes.DeepDarkenPerFloor);
                float vivid = 1f + Mathf.Min(step * BiomeThemes.DeepSaturatePerFloor, BiomeThemes.DeepSaturateMax);
                t.Fog = Darken(Fog, dark);
                t.Stone = Darken(Stone, dark * 0.8f);
                t.StoneLight = Darken(StoneLight, dark * 0.8f);
                t.StoneDark = Darken(StoneDark, dark);
                t.Ground = Darken(Ground, dark * 0.8f);
                t.GroundLight = Darken(GroundLight, dark * 0.8f);
                t.AmbientTop = Saturate(Darken(AmbientTop, dark), vivid);
                t.AmbientBottom = Darken(AmbientBottom, dark);
                t.Accent = Saturate(Accent, vivid);
                t.AccentAlt = Saturate(AccentAlt, vivid);
                t.Fire = Saturate(Fire, vivid);
                t.Rim = Saturate(Rim, vivid);
                t.KeyIntensity = KeyIntensity * (1f - dark * 0.6f);
                t.FogEnd = Mathf.Max(18f, FogEnd - step * 0.8f);
                t.GlowPulse = GlowPulse + step * 0.01f;
                return t;
            }

            int inBiome = Mathf.Clamp(step, 0, 2);
            t.Fog = Darken(Fog, inBiome * 0.08f);
            t.AmbientTop = Darken(AmbientTop, inBiome * 0.05f);
            t.FogEnd = FogEnd - inBiome * 1.5f;
            if (inBiome == 2)
            {
                // The boss is near: the fog takes on the biome's fire.
                t.Fog = Color.Lerp(t.Fog, Fire, 0.07f);
                t.GlowPulse = GlowPulse * 1.5f;
            }

            return t;
        }

        private static Color Darken(Color c, float amount) => Color.Lerp(c, Color.black, Mathf.Clamp01(amount));

        private static Color Saturate(Color c, float factor)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s * factor), Mathf.Clamp01(v * Mathf.Lerp(1f, factor, 0.35f))).WithAlpha(c.a);
        }
    }

    /// <summary>
    /// The five biome looks and the floor-to-biome rule. The rule lives in
    /// <see cref="BiomeForFloor"/> alone, so the rules layer's official mapping
    /// can replace it in one place.
    /// </summary>
    public static class BiomeThemes
    {
        public const int FloorsPerBiome = 3;
        public const int DeepStartsAt = 13;
        internal const float DeepDarkenPerFloor = 0.07f;
        internal const float DeepSaturatePerFloor = 0.12f;
        internal const float DeepSaturateMax = 0.8f;

        private static readonly BiomeTheme[] Bases =
        {
            BiomeTheme.Crypt(),
            BiomeTheme.HexLibrary(),
            BiomeTheme.OssuaryForge(),
            BiomeTheme.ShadowCourt(),
            BiomeTheme.Deep(),
        };

        /// <summary>The base look of a biome (its first floor).</summary>
        public static BiomeTheme For(BiomeId biome) => Bases[(int)biome];

        /// <summary>The look of a biome on a given floor, with the per-floor deepening applied.</summary>
        public static BiomeTheme For(BiomeId biome, int floor) => Bases[(int)biome].At(Mathf.Max(1, floor));

        /// <summary>The look of a floor under the local rule.</summary>
        public static BiomeTheme ForFloor(int floor) => For(BiomeForFloor(floor), floor);

        /// <summary>DESIGN.md: floors 1-3 Crypt, 4-6 Hex Library, 7-9 Ossuary Forge, 10-12 Shadow Court, 13+ the Deep.</summary>
        public static BiomeId BiomeForFloor(int floor)
        {
            if (floor >= DeepStartsAt) return BiomeId.Deep;
            int index = (Mathf.Max(1, floor) - 1) / FloorsPerBiome;
            return (BiomeId)index;
        }
    }
}
