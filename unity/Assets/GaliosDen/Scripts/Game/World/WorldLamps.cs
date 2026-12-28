using System.Collections.Generic;
using GaliosDen.Game.Platform;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The live lamps, handed to the toon shader as one short list. Every
    /// surface adds them up in the pass it is drawn in anyway; before, each lamp
    /// drew everything it touched once more. Before a camera renders, the
    /// lamps that matter most to what it sees are picked, and the ones about to
    /// drop off the list fade first, so no light ever pops.
    /// </summary>
    public static class WorldLamps
    {
        /// <summary>The length of the list in the shader.</summary>
        public const int Most = 8;

        private static readonly int CountId = Shader.PropertyToID("_GD_LampCount");
        private static readonly int PositionsId = Shader.PropertyToID("_GD_LampPos");
        private static readonly int ColorsId = Shader.PropertyToID("_GD_LampColor");

        private static readonly List<WorldLamp> Lit = new List<WorldLamp>();
        private static readonly Vector4[] Positions = new Vector4[Most];
        private static readonly Vector4[] Colors = new Vector4[Most];
        private static readonly WorldLamp[] Chosen = new WorldLamp[Most];
        private static readonly float[] Scores = new float[Most];
        private static bool _hooked;

        /// <summary>How many lamps the last camera was given.</summary>
        public static int Shown { get; private set; }

        /// <summary>The most lamps a camera may be given this session (<c>?gfx=noadd</c> none, <c>oldlights</c> four).</summary>
        public static int Limit =>
            GfxSwitches.On(GfxSwitch.NoAdd) ? 0
            : GfxSwitches.On(GfxSwitch.OldLights) || GfxSwitches.On(GfxSwitch.OldGfx) ? GfxDiagnostics.OldPixelLights
            : Most;

        internal static void Add(WorldLamp lamp)
        {
            if (!Lit.Contains(lamp)) Lit.Add(lamp);
            if (_hooked) return;
            _hooked = true;
            Camera.onPreRender += Give;
        }

        internal static void Remove(WorldLamp lamp) => Lit.Remove(lamp);

        /// <summary>Fills the shader's list for one camera. Allocates nothing.</summary>
        public static void Give(Camera camera)
        {
            int limit = Limit;
            int count = 0;
            var eye = camera.transform;
            // What the player looks at is a few metres in front of the lens.
            var focus = eye.position + eye.forward * 7f;
            float left = 0f;
            for (int i = 0; i < Lit.Count; i++)
            {
                var lamp = Lit[i];
                if (lamp == null || !lamp.Burning) continue;
                var light = lamp.Light;
                float distance = Mathf.Max(0f, Vector3.Distance(lamp.transform.position, focus) - light.range * 0.5f);
                if (distance > 40f) continue;
                float score = light.intensity * light.range / (1f + distance * distance * 0.06f);
                if (count == limit && (limit == 0 || score <= Scores[count - 1]))
                {
                    left = Mathf.Max(left, score);
                    continue;
                }

                int at = count < limit ? count++ : count - 1;
                if (at == limit - 1 && Chosen[at] != null) left = Mathf.Max(left, Scores[at]);
                while (at > 0 && Scores[at - 1] < score)
                {
                    Scores[at] = Scores[at - 1];
                    Chosen[at] = Chosen[at - 1];
                    at--;
                }

                Scores[at] = score;
                Chosen[at] = lamp;
            }

            for (int i = 0; i < count; i++)
            {
                var light = Chosen[i].Light;
                Vector3 p = Chosen[i].transform.position;
                float range = Mathf.Max(0.1f, light.range);
                Positions[i] = new Vector4(p.x, p.y, p.z, 1f / (range * range));
                // A lamp barely ahead of the best one left out is almost dark already.
                float keep = left <= 0f ? 1f : Mathf.Clamp01((Scores[i] / left - 1f) * 4f);
                Colors[i] = (Vector4)(light.color * (light.intensity * keep));
                Chosen[i] = null;
                Scores[i] = 0f;
            }

            Shown = count;
            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalVectorArray(PositionsId, Positions);
            Shader.SetGlobalVectorArray(ColorsId, Colors);
        }
    }
}
