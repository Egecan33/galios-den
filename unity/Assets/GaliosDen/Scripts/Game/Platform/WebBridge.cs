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

        /// <summary>Set by tests before the scene loads; wins over the URL.</summary>
        public static LaunchOptions Override { get; set; }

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
            return options;
        }
    }
}
