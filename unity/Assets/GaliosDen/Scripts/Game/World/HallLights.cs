using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>The lights of the Hall that a scene can put out and light again.</summary>
    public enum HallLight
    {
        None = 0,
        LanternLeft,
        LanternRight,

        /// <summary>The way down: the amber doorway, its light on the steps, the mist and the lamp.</summary>
        Mouth,

        /// <summary>The two stone eyes.</summary>
        Eyes,

        /// <summary>The gate sigils on the jambs.</summary>
        Sigils,

        /// <summary>The campfire and the lamp in the tent.</summary>
        Camp,
    }

    /// <summary>
    /// The switchboard of the Hall's lights. Nearly all of them are baked into
    /// the Hall's two meshes, so turning one down rewrites the colours of its own
    /// vertices (found again through <see cref="WorldBaker.Baked.Spans"/>) and the
    /// levels of its live parts in <see cref="WorldMotion"/>. The Hall costs no
    /// draw call more for it, and with every light at 1 it is the Hall as baked.
    /// Levels move in steps of 1/<see cref="Steps"/>, and a mesh is only written
    /// when one of its lights has moved a step.
    /// </summary>
    public sealed class HallLights
    {
        /// <summary>The steps between out and full.</summary>
        public const int Steps = 40;

        private const int Count = 7;

        private readonly WorldBaker.Baked _baked;
        private readonly WorldMotion _motion;
        private readonly List<int>[] _entries = new List<int>[Count];
        private readonly List<ParticleSystem>[] _particles = new List<ParticleSystem>[Count];
        private readonly int[] _step = new int[Count];
        private readonly Color[] _tint = new Color[Count];
        private readonly Color[] _live = new Color[Count];
        private Color[] _solidBase;
        private Color[] _solid;
        private Color[] _glowBase;
        private Color[] _glow;
        private bool _solidDirty;
        private bool _glowDirty;

        public HallLights(WorldBaker.Baked baked, WorldMotion motion)
        {
            _baked = baked;
            _motion = motion;
            for (int i = 0; i < Count; i++)
            {
                _entries[i] = new List<int>(4);
                _particles[i] = new List<ParticleSystem>(3);
                _step[i] = Steps;
            }
        }

        /// <summary>A live part of the light: what <see cref="WorldMotion"/> returned for it.</summary>
        public void Add(HallLight light, int entry) => _entries[(int)light].Add(entry);

        public void Add(HallLight light, ParticleSystem particles)
        {
            if (particles != null) _particles[(int)light].Add(particles);
        }

        /// <summary>How bright the light is, 0 to 1.</summary>
        public float Level(HallLight light) => _step[(int)light] / (float)Steps;

        /// <summary>How much of the light that lies on the ground and the cliff burns, 0 to 1: the fire's and the mouth's most of all.</summary>
        public float Burning => Level(HallLight.Camp) * 0.4f + Level(HallLight.Mouth) * 0.3f + Level(HallLight.LanternLeft) * 0.15f + Level(HallLight.LanternRight) * 0.15f;

        /// <summary>The colour the light was given, or clear while it has its own.</summary>
        public Color Tint(HallLight light) => _tint[(int)light];

        /// <summary>Turns a light down (0: out) or up (1: as built).</summary>
        public void Set(HallLight light, float level)
        {
            int i = (int)light;
            int step = Mathf.RoundToInt(Mathf.Clamp01(level) * Steps);
            if (step == _step[i]) return;
            _step[i] = step;
            Touch(i);
            foreach (int entry in _entries[i]) _motion.SetLevel(entry, step / (float)Steps);
            foreach (var ps in _particles[i])
            {
                if (ps == null) continue;
                var emission = ps.emission;
                emission.enabled = step > Steps / 3;
                if (step == 0) ps.Clear();
            }
        }

        public void SetAll(float level)
        {
            for (int i = 1; i < Count; i++) Set((HallLight)i, level);
        }

        /// <summary>Gives the eyes or the sigils another colour; <see cref="Color.clear"/> gives back their own.</summary>
        public void Recolor(HallLight light, Color color, Color own)
        {
            int i = (int)light;
            if (_tint[i] == color) return;
            _tint[i] = color;
            Touch(i);
            var shown = color.a > 0f ? color : own;
            if (_live[i] == default) _live[i] = own;
            foreach (int entry in _entries[i]) _motion.SetColor(entry, shown.WithAlpha(own.a));
        }

        private void Touch(int group)
        {
            foreach (var span in _baked.Spans)
            {
                if (span.Group != group) continue;
                if (span.Glow) _glowDirty = true;
                else _solidDirty = true;
            }
        }

        /// <summary>Writes the meshes whose lights have moved; once a frame at the most.</summary>
        public void Commit()
        {
            if (_solidDirty && _baked.Solid != null)
            {
                Write(_baked.Solid, false, ref _solidBase, ref _solid);
                _solidDirty = false;
            }

            if (_glowDirty && _baked.Glow != null)
            {
                Write(_baked.Glow, true, ref _glowBase, ref _glow);
                _glowDirty = false;
            }
        }

        private void Write(Mesh mesh, bool glow, ref Color[] rest, ref Color[] work)
        {
            if (rest == null)
            {
                rest = mesh.colors;
                work = mesh.colors;
                mesh.MarkDynamic();
            }

            foreach (var span in _baked.Spans)
            {
                if (span.Glow != glow) continue;
                float level = _step[span.Group] / (float)Steps;
                var tint = _tint[span.Group];
                // Glass and stone keep a little of their colour when the light in them is out.
                float body = glow ? 1f : Mathf.Lerp(0.3f, 1f, level);
                for (int v = span.Start; v < span.Start + span.Count; v++)
                {
                    var c = tint.a > 0f ? new Color(tint.r, tint.g, tint.b, rest[v].a) : rest[v];
                    work[v] = new Color(c.r * body, c.g * body, c.b * body, c.a * level);
                }
            }

            mesh.colors = work;
        }
    }
}
