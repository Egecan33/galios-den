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

        /// <summary>Darkness around the fight: x where walls meet the floor, y in the vault, z in the foreground, w in the corners (0 to 1).</summary>
        public Vector4 Depth { get; private set; }

        /// <summary>The colour the shade side of this place leans to (grey one half is neutral); alpha is how far.</summary>
        public Color Shade { get; private set; }

        /// <summary>The colour of the haze around the far gate; alpha is how strongly it glows.</summary>
        public Color HazeGlow { get; private set; }

        /// <summary>How wide the haze glows around the gate, in metres.</summary>
        public float HazeWidth { get; private set; }

        /// <summary>Mist on the floor (alpha is its thickness), and how it lies: x thinning with height, y metres ahead where it begins.</summary>
        public Color Mist { get; private set; }
        public Vector2 MistShape { get; private set; }

        /// <summary>The colour finish on High.</summary>
        public Grade Grade { get; private set; }

        /// <summary>Moonlight through a row of windows; clear where a place has none.</summary>
        public Color Moon { get; private set; }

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
            Stone = Palette.Hex(0x50396A),
            StoneLight = Palette.Hex(0x6E5486),
            StoneDark = Palette.Hex(0x322349),
            Ground = Palette.Hex(0x4F3A69),
            GroundLight = Palette.Hex(0x644C80),
            Grout = Palette.Hex(0x1A1029),
            Trim = Palette.Hex(0x8F8AA8),
            Cloth = Palette.Hex(0x4B2E83),
            Accent = Palette.Hex(0xFFB347),
            AccentAlt = Palette.Hex(0xB9A7FF),
            Fog = Palette.Hex(0x5A4590),
            FogStart = 10f,
            FogEnd = 60f,
            AmbientTop = Palette.Hex(0x665394),
            AmbientBottom = Palette.Hex(0x2A2148),
            Rim = Palette.Hex(0xD9CCFF),
            Key = new Color(0.98f, 0.86f, 0.9f),
            KeyIntensity = 0.82f,
            KeyEuler = new Vector3(52f, -35f, 0f),
            Fire = Palette.Hex(0xFFB347),
            FireCore = Palette.Hex(0xFFF1C2),
            Mote = Palette.Hex(0xD9CCFF),
            GlowPulse = 0.08f,
            UiTint = Palette.Hex(0xA898FF),
            Shade = Palette.Hex(0x6B4C86).WithAlpha(0.85f),
            HazeGlow = Palette.Hex(0xB07AE0).WithAlpha(0.75f),
            HazeWidth = 5f,
            Grade = new Grade
            {
                Darks = Palette.Hex(0x6A4C9E).WithAlpha(0.35f), Lights = Palette.Hex(0xA08070).WithAlpha(0.18f),
                Saturation = 1.06f, Contrast = 1.05f, Bloom = 0.62f, Vignette = 0.22f,
            },
            Mist = Palette.Hex(0x6A479E).WithAlpha(0.5f),
            MistShape = new Vector2(1.1f, 7f),
            Depth = new Vector4(0.35f, 0.2f, 0.36f, 0.28f),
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
            Cloth = Palette.Hex(0x6A1F3E),
            Accent = Palette.Hex(0x4CFFB0),
            AccentAlt = Palette.Hex(0xFFD36B),
            Fog = Palette.Hex(0x232650),
            FogStart = 10f,
            FogEnd = 46f,
            AmbientTop = Palette.Hex(0x4C4F92),
            AmbientBottom = Palette.Hex(0x15162F),
            Rim = Palette.Hex(0xBFF5E6),
            Key = new Color(0.96f, 0.9f, 0.78f),
            KeyIntensity = 0.68f,
            KeyEuler = new Vector3(55f, 30f, 0f),
            Fire = Palette.Hex(0x4CFFB0),
            FireCore = Palette.Hex(0xE2FFF2),
            Mote = Palette.Hex(0xFFDF8A),
            GlowPulse = 0.12f,
            UiTint = Palette.Hex(0x4FE0C8),
            Shade = Palette.Hex(0x5A5C96).WithAlpha(0.8f),
            HazeGlow = Palette.Hex(0x3A5FA8).WithAlpha(0.6f),
            HazeWidth = 5f,
            Grade = new Grade
            {
                Darks = Palette.Hex(0x40549E).WithAlpha(0.38f), Lights = Palette.Hex(0xA0855E).WithAlpha(0.2f),
                Saturation = 1.08f, Contrast = 1.06f, Bloom = 0.6f, Vignette = 0.24f,
            },
            Mist = Palette.Hex(0x2C3A78).WithAlpha(0.35f),
            MistShape = new Vector2(1.2f, 8f),
            Depth = new Vector4(0.3f, 0.18f, 0.28f, 0.26f),
        };

        internal static BiomeTheme OssuaryForge() => new BiomeTheme
        {
            Id = BiomeId.OssuaryForge,
            Name = "The Ossuary Forge",
            Subtitle = "Bones in the walls, fire in the floor",
            Floor = 7,
            // Concept 07: ember brick and bone over plum iron, lava light from below.
            Stone = Palette.Hex(0x4C2836),
            StoneLight = Palette.Hex(0x6E3D48),
            StoneDark = Palette.Hex(0x2A1622),
            Ground = Palette.Hex(0x462E4E),
            GroundLight = Palette.Hex(0x553A5E),
            Grout = Palette.Hex(0x1A0C16),
            Trim = Palette.Hex(0x6F6A6A),
            Cloth = Palette.Hex(0x5E2A1A),
            Accent = Palette.Hex(0xFF6A1A),
            AccentAlt = Palette.Hex(0xFFD166),
            Fog = Palette.Hex(0x4A2E48),
            FogStart = 10f,
            FogEnd = 52f,
            AmbientTop = Palette.Hex(0x54406A),
            AmbientBottom = Palette.Hex(0x331630),
            Rim = Palette.Hex(0xFFC79A),
            Key = new Color(0.96f, 0.78f, 0.82f),
            KeyIntensity = 0.55f,
            KeyEuler = new Vector3(48f, -20f, 0f),
            Fire = Palette.Hex(0xFF7A1A),
            FireCore = Palette.Hex(0xFFE08A),
            Mote = Palette.Hex(0xFF9A3A),
            GlowPulse = 0.22f,
            UiTint = Palette.Hex(0xFF8A3D),
            Shade = Palette.Hex(0x7A4A5C).WithAlpha(0.85f),
            HazeGlow = Palette.Hex(0xD8683A).WithAlpha(0.8f),
            HazeWidth = 5.5f,
            Grade = new Grade
            {
                Darks = Palette.Hex(0x7A405E).WithAlpha(0.35f), Lights = Palette.Hex(0xB0804E).WithAlpha(0.24f),
                Saturation = 1.06f, Contrast = 1.07f, Bloom = 0.72f, Vignette = 0.24f,
            },
            Mist = Palette.Hex(0x7A3038).WithAlpha(0.45f),
            MistShape = new Vector2(1f, 7f),
            Depth = new Vector4(0.3f, 0.18f, 0.42f, 0.3f),
        };

        internal static BiomeTheme ShadowCourt() => new BiomeTheme
        {
            Id = BiomeId.ShadowCourt,
            Name = "The Shadow Court",
            Subtitle = "The moon is the only guest still welcome",
            Floor = 10,
            // Concept 07: indigo marble and a plum runner, gold trim, moonlight from the left.
            Stone = Palette.Hex(0x3A3150),
            StoneLight = Palette.Hex(0x50466E),
            StoneDark = Palette.Hex(0x201A30),
            Ground = Palette.Hex(0x51465F),
            GroundLight = Palette.Hex(0x2C2440),
            Grout = Palette.Hex(0x0E0A16),
            Trim = Palette.Hex(0xDBAC55),
            Cloth = Palette.Hex(0x7A2448),
            Accent = Palette.Hex(0xDED8F5),
            AccentAlt = Palette.Hex(0xFF6B4A),
            Fog = Palette.Hex(0x2C2546),
            FogStart = 10f,
            FogEnd = 46f,
            AmbientTop = Palette.Hex(0x524680),
            AmbientBottom = Palette.Hex(0x1C1830),
            Rim = Palette.Hex(0xE2DAFF),
            Key = new Color(0.8f, 0.78f, 1f),
            KeyIntensity = 0.85f,
            KeyEuler = new Vector3(58f, 38f, 0f),
            Fire = Palette.Hex(0xFF9A4A),
            FireCore = Palette.Hex(0xFFE6C8),
            Mote = Palette.Hex(0xDED8F5),
            GlowPulse = 0.04f,
            UiTint = Palette.Hex(0xE04A5F),
            Shade = Palette.Hex(0x5C5490).WithAlpha(0.8f),
            HazeGlow = Palette.Hex(0x7A62B8).WithAlpha(0.55f),
            HazeWidth = 5f,
            Moon = new Color(0.78f, 0.76f, 1f, 1f),
            Grade = new Grade
            {
                Darks = Palette.Hex(0x4A4E9C).WithAlpha(0.36f), Lights = Palette.Hex(0x9A94A8).WithAlpha(0.14f),
                Saturation = 1.04f, Contrast = 1.06f, Bloom = 0.6f, Vignette = 0.24f,
            },
            Mist = Palette.Hex(0x3E3468).WithAlpha(0.35f),
            MistShape = new Vector2(1.2f, 8f),
            Depth = new Vector4(0.3f, 0.15f, 0.24f, 0.24f),
        };

        internal static BiomeTheme Deep() => new BiomeTheme
        {
            Id = BiomeId.Deep,
            Name = "The Deep",
            Subtitle = "Below the floors that have names",
            Floor = 13,
            // Concept 07: a flooded cistern in violet stone, amber lanterns, indigo haze.
            Stone = Palette.Hex(0x5A4180),
            StoneLight = Palette.Hex(0x7A5AA2),
            StoneDark = Palette.Hex(0x2C2450),
            Ground = Palette.Hex(0x51406F),
            GroundLight = Palette.Hex(0x625082),
            Grout = Palette.Hex(0x16132A),
            Trim = Palette.Hex(0x93634E),
            Cloth = Palette.Hex(0x4A1830),
            Accent = Palette.Hex(0x5CF2FF),
            AccentAlt = Palette.Hex(0xBA80E6),
            Fog = Palette.Hex(0x4E4290),
            FogStart = 11f,
            FogEnd = 54f,
            AmbientTop = Palette.Hex(0x5A4C86),
            AmbientBottom = Palette.Hex(0x201C3C),
            Rim = Palette.Hex(0xCFC4FF),
            Key = new Color(0.86f, 0.8f, 0.96f),
            KeyIntensity = 0.6f,
            KeyEuler = new Vector3(50f, -10f, 0f),
            Fire = Palette.Hex(0xFFAD4A),
            FireCore = Palette.Hex(0xFFE6B8),
            Mote = Palette.Hex(0xB8A8FF),
            GlowPulse = 0.18f,
            UiTint = Palette.Hex(0x8F6BFF),
            Shade = Palette.Hex(0x54509A).WithAlpha(0.85f),
            HazeGlow = Palette.Hex(0x8A6CE0).WithAlpha(0.75f),
            HazeWidth = 6f,
            Grade = new Grade
            {
                Darks = Palette.Hex(0x4E48A6).WithAlpha(0.38f), Lights = Palette.Hex(0xA07C86).WithAlpha(0.18f),
                Saturation = 1.08f, Contrast = 1.06f, Bloom = 0.68f, Vignette = 0.26f,
            },
            Mist = Palette.Hex(0x3E3C96).WithAlpha(0.6f),
            MistShape = new Vector2(0.8f, 6f),
            Depth = new Vector4(0.35f, 0.18f, 0.42f, 0.3f),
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
                float dark = Mathf.Min(step * BiomeThemes.DeepDarkenPerFloor, BiomeThemes.DeepDarkenMax);
                float vivid = 1f + Mathf.Min(step * BiomeThemes.DeepSaturatePerFloor, BiomeThemes.DeepSaturateMax);
                t.Fog = Darken(Fog, dark);
                t.Mist = Darken(Mist, dark).WithAlpha(Mist.a);
                t.HazeGlow = Darken(HazeGlow, dark * 0.5f).WithAlpha(HazeGlow.a);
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
        internal const float DeepDarkenPerFloor = 0.05f;
        internal const float DeepDarkenMax = 0.32f;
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
