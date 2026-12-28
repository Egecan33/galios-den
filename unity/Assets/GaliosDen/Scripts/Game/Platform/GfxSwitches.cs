using System;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Graphics suspects that <c>?gfx=</c> can switch off, one each, to find
    /// out on a real phone which of them causes a glitch. All off unless the
    /// URL asks; none of them is ever saved.
    /// </summary>
    [Flags]
    public enum GfxSwitch
    {
        None = 0,

        /// <summary><c>nopost</c>: no full-screen pass at all (the senses' screen pass and the camera's perception pass).</summary>
        NoPost = 1,

        /// <summary><c>noadd</c>: no live lamps (they were an added pass each before 1.0; now they are a list the toon pass adds up).</summary>
        NoAdd = 2,

        /// <summary><c>noinst</c>: GPU instancing off on every material, later ones included.</summary>
        NoInstancing = 4,

        /// <summary><c>noaa</c>: no MSAA, on the screen or on the game's own render textures.</summary>
        NoAntiAliasing = 8,

        /// <summary><c>nofog</c>: no fog.</summary>
        NoFog = 16,

        /// <summary><c>dpr1</c>: the canvas is backed at one pixel per CSS pixel (the page reads this one itself).</summary>
        Dpr1 = 32,

        /// <summary><c>info</c>: a line of graphics facts over the top of the screen.</summary>
        Info = 64,

        /// <summary><c>unlit</c>: the toon surfaces drawn in their plain colour, no lighting maths.</summary>
        Unlit = 256,

        /// <summary><c>near</c>: the 3D camera's near plane at 0.3 m instead of 0.1 m (three times the depth precision).</summary>
        Near = 512,

        /// <summary><c>nodust</c>: no particle systems drawn (dust, smoke, sparks, embers).</summary>
        NoDust = 1024,

        /// <summary><c>dpr2</c>: the canvas backed at up to two pixels per CSS pixel, as before (the page reads this one itself).</summary>
        Dpr2 = 2048,

        /// <summary><c>oldgfx</c>: the picture as it was before this fix, all at once: parts baked flush as built, the canvas capped at ratio 2, no edge smoothing, four per-pixel lights.</summary>
        OldGfx = 4096,

        /// <summary><c>nofxaa</c>: no edge-smoothing pass even when the scene got no MSAA.</summary>
        NoFxaa = 8192,

        /// <summary><c>oldlights</c>: four per-pixel lights per object, as before (the others then go per vertex, chosen afresh each frame).</summary>
        OldLights = 16384,

        /// <summary><c>high</c>: the High picture on any device, whatever Settings says; late frames do not lower it.</summary>
        High = 32768,

        /// <summary><c>light</c>: the Standard picture on any device.</summary>
        Light = 65536,

        /// <summary><c>noshadow</c>: High without the key light's real shadow.</summary>
        NoShadow = 131072,

        /// <summary><c>nobloom</c>: High without bloom.</summary>
        NoBloom = 262144,

        /// <summary><c>nograde</c>: High without the colour grade and the vignette.</summary>
        NoGrade = 524288,

        /// <summary><c>noblur</c>: High without the smear of a heavy blow and a scene's soft focus.</summary>
        NoBlur = 1048576,
    }

    /// <summary>Reads <c>?gfx=nopost,info</c> and holds what this session asked for.</summary>
    public static class GfxSwitches
    {
        /// <summary><c>safe</c>: every suspect off at once (not <see cref="GfxSwitch.Info"/>, which only shows).</summary>
        public const GfxSwitch Safe = GfxSwitch.NoPost | GfxSwitch.NoAdd | GfxSwitch.NoInstancing | GfxSwitch.NoAntiAliasing | GfxSwitch.NoFog | GfxSwitch.Dpr1;

        /// <summary>The switches in force this session; none until the bootstrap applies the URL's.</summary>
        public static GfxSwitch Current { get; set; }

        /// <summary>True when <paramref name="which"/> is switched on this session.</summary>
        public static bool On(GfxSwitch which) => (Current & which) == which && which != GfxSwitch.None;

        /// <summary>
        /// A comma-separated list (<c>safe,info</c>), case and spaces ignored;
        /// unknown words are skipped, and null or empty gives none.
        /// </summary>
        public static GfxSwitch Parse(string value)
        {
            var result = GfxSwitch.None;
            if (string.IsNullOrEmpty(value)) return result;
            foreach (var raw in value.Split(','))
            {
                switch (raw.Trim().ToLowerInvariant())
                {
                    case "nopost": result |= GfxSwitch.NoPost; break;
                    case "noadd": result |= GfxSwitch.NoAdd; break;
                    case "noinst": result |= GfxSwitch.NoInstancing; break;
                    case "noaa": result |= GfxSwitch.NoAntiAliasing; break;
                    case "nofog": result |= GfxSwitch.NoFog; break;
                    case "dpr1": result |= GfxSwitch.Dpr1; break;
                    case "info": result |= GfxSwitch.Info; break;
                    case "unlit": result |= GfxSwitch.Unlit; break;
                    case "near": result |= GfxSwitch.Near; break;
                    case "nodust": result |= GfxSwitch.NoDust; break;
                    case "dpr2": result |= GfxSwitch.Dpr2; break;
                    case "oldgfx": result |= GfxSwitch.OldGfx; break;
                    case "nofxaa": result |= GfxSwitch.NoFxaa; break;
                    case "oldlights": result |= GfxSwitch.OldLights; break;
                    case "high": result |= GfxSwitch.High; break;
                    case "light": result |= GfxSwitch.Light; break;
                    case "noshadow": result |= GfxSwitch.NoShadow; break;
                    case "nobloom": result |= GfxSwitch.NoBloom; break;
                    case "nograde": result |= GfxSwitch.NoGrade; break;
                    case "noblur": result |= GfxSwitch.NoBlur; break;
                    case "safe": result |= Safe; break;
                }
            }

            return result;
        }

        /// <summary>The switches as the URL words, for the info line.</summary>
        public static string Describe(GfxSwitch value)
        {
            if (value == GfxSwitch.None) return "none";
            var words = new System.Collections.Generic.List<string>();
            if ((value & GfxSwitch.NoPost) != 0) words.Add("nopost");
            if ((value & GfxSwitch.NoAdd) != 0) words.Add("noadd");
            if ((value & GfxSwitch.NoInstancing) != 0) words.Add("noinst");
            if ((value & GfxSwitch.NoAntiAliasing) != 0) words.Add("noaa");
            if ((value & GfxSwitch.NoFog) != 0) words.Add("nofog");
            if ((value & GfxSwitch.Dpr1) != 0) words.Add("dpr1");
            if ((value & GfxSwitch.Info) != 0) words.Add("info");
            if ((value & GfxSwitch.Unlit) != 0) words.Add("unlit");
            if ((value & GfxSwitch.Near) != 0) words.Add("near");
            if ((value & GfxSwitch.NoDust) != 0) words.Add("nodust");
            if ((value & GfxSwitch.Dpr2) != 0) words.Add("dpr2");
            if ((value & GfxSwitch.OldGfx) != 0) words.Add("oldgfx");
            if ((value & GfxSwitch.NoFxaa) != 0) words.Add("nofxaa");
            if ((value & GfxSwitch.OldLights) != 0) words.Add("oldlights");
            if ((value & GfxSwitch.High) != 0) words.Add("high");
            if ((value & GfxSwitch.Light) != 0) words.Add("light");
            if ((value & GfxSwitch.NoShadow) != 0) words.Add("noshadow");
            if ((value & GfxSwitch.NoBloom) != 0) words.Add("nobloom");
            if ((value & GfxSwitch.NoGrade) != 0) words.Add("nograde");
            if ((value & GfxSwitch.NoBlur) != 0) words.Add("noblur");
            return string.Join(",", words);
        }
    }
}
