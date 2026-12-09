using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// The page around the WebGL build: reads the query string and
    /// prefers-reduced-motion, and publishes a small state object as
    /// <c>window.galiosDen</c> so automated playtests can read the game.
    /// Outside WebGL it falls back to command-line arguments.
    /// </summary>
    public static class WebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string GaliosDen_Query();
        [DllImport("__Internal")] private static extern int GaliosDen_PrefersReducedMotion();
        [DllImport("__Internal")] private static extern void GaliosDen_Publish(string json);
#endif

        public static bool PrefersReducedMotion
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return GaliosDen_PrefersReducedMotion() == 1;
#else
                return false;
#endif
            }
        }

        /// <summary>The last published state, for tests and the editor.</summary>
        public static string LastState { get; private set; } = "{}";

        public static void Publish(string json)
        {
            LastState = json;
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_Publish(json);
#endif
        }

        /// <summary>Query parameters (<c>?seed=7&amp;autopilot=human</c>), or <c>-key value</c> arguments off the web.</summary>
        public static Dictionary<string, string> Parameters()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
#if UNITY_WEBGL && !UNITY_EDITOR
            string query = GaliosDen_Query() ?? string.Empty;
            foreach (var pair in query.TrimStart('?').Split('&'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                string key = Uri.UnescapeDataString(eq < 0 ? pair : pair.Substring(0, eq));
                string value = eq < 0 ? "1" : Uri.UnescapeDataString(pair.Substring(eq + 1));
                result[key] = value;
            }
#else
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("-gd-", StringComparison.Ordinal)) continue;
                string key = args[i].Substring(4);
                result[key] = i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : "1";
            }
#endif
            return result;
        }
    }

    /// <summary>Launch switches for playtests and the attract mode.</summary>
    public sealed class LaunchOptions
    {
        public ulong? Seed { get; private set; }

        /// <summary>null, "human" or "perfect".</summary>
        public string Autopilot { get; private set; }

        public float Speed { get; private set; } = 1f;

        /// <summary>Starts from an empty save and never writes one: for playtests that must not touch a real save.</summary>
        public bool Fresh { get; private set; }

        /// <summary>Opens the Challenge Lab instead of the game (<c>?lab=1</c>).</summary>
        public bool Lab { get; private set; }

        /// <summary>The lab's first challenge: a pattern, chain, stagger or minigame name, or "all" to play each once (<c>?pick=Sigil</c>).</summary>
        public string LabPick { get; private set; }

        /// <summary>The lab's depth (<c>?depth=7</c>).</summary>
        public int LabDepth { get; private set; } = 1;

        /// <summary>Comma-separated gene names for the lab's heir (<c>?genes=Colorblind,Seasick</c>).</summary>
        public string LabGenes { get; private set; }

        /// <summary>A pact for every run (<c>?blight=12</c>, the standard pact for that Blight), never saved.</summary>
        public int? Blight { get; private set; }

        /// <summary>Exact pact conditions (<c>?pact=WhettedFangs:2,Hourglass:1</c>); wins over <see cref="Blight"/>.</summary>
        public string Pact { get; private set; }

        /// <summary>The playtest pact these options ask for, or null.</summary>
        public GaliosDen.Core.Meta.Pact PlaytestPact =>
            !string.IsNullOrEmpty(Pact) ? GaliosDen.Core.Meta.Pact.Parse(Pact)
            : Blight.HasValue ? GaliosDen.Core.Meta.PactRules.Standard(Blight.Value) : null;

        /// <summary>The same options with a playtest pact (tests).</summary>
        public LaunchOptions WithPact(int? blight, string pact = null)
        {
            Blight = blight;
            Pact = pact;
            return this;
        }

        /// <summary>Set by tests before the scene loads; wins over the URL.</summary>
        public static LaunchOptions Override { get; set; }

        /// <summary>Options for the Challenge Lab; <paramref name="autopilot"/> is null, "perfect", "human" or "novice".</summary>
        public static LaunchOptions CreateLab(string pick, int depth = 1, string genes = null, string autopilot = null, float speed = 1f, ulong? seed = null) =>
            new LaunchOptions { Lab = true, LabPick = pick, LabDepth = Mathf.Max(1, depth), LabGenes = genes, Autopilot = autopilot, Speed = speed, Seed = seed, Fresh = true };

        public static LaunchOptions Create(string autopilot, float speed = 1f, ulong? seed = null, bool fresh = true) =>
            new LaunchOptions { Autopilot = autopilot, Speed = speed, Seed = seed, Fresh = fresh };

        public static LaunchOptions Read()
        {
            if (Override != null) return Override;

            var p = WebBridge.Parameters();
            var options = new LaunchOptions();
            if (p.TryGetValue("seed", out var seed) && ulong.TryParse(seed, out var s)) options.Seed = s;
            if (p.TryGetValue("autopilot", out var pilot)) options.Autopilot = pilot.ToLowerInvariant();
            if (p.TryGetValue("speed", out var speed) && float.TryParse(speed, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f))
            {
                options.Speed = Mathf.Clamp(f, 0.25f, 8f);
            }

            options.Fresh = p.ContainsKey("fresh");
            if (p.TryGetValue("blight", out var blight) && int.TryParse(blight, out var b)) options.Blight = Mathf.Clamp(b, 0, GaliosDen.Core.Meta.PactCatalog.MaxBlight);
            if (p.TryGetValue("pact", out var pact)) options.Pact = pact;
            if (p.TryGetValue("lab", out var lab) && lab != "0" && lab != "false")
            {
                options.Lab = true;
                options.Fresh = true;
                if (p.TryGetValue("pick", out var pick)) options.LabPick = pick;
                if (p.TryGetValue("depth", out var depth) && int.TryParse(depth, out var d)) options.LabDepth = Mathf.Clamp(d, 1, 30);
                if (p.TryGetValue("genes", out var genes)) options.LabGenes = genes;
            }

            return options;
        }
    }
}
