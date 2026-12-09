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

        /// <summary><c>noadd</c>: no per-pixel added lights, so no shader's ForwardAdd pass ever runs.</summary>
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
            return string.Join(",", words);
        }
    }
}
