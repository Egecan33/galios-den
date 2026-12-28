using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// All the small idle motion of one place (a corridor segment, an event
    /// room, the Hall) in one Update: bobbing books, swaying banners, flames
    /// and their lights wobbling together, pulsing glows, a rattling chest lid.
    /// Every motion is a pure function of time and its rest pose, so it is
    /// frame-rate independent, and entries are structs in a list built once,
    /// so a frame allocates nothing.
    /// </summary>
    public sealed class WorldMotion : MonoBehaviour
    {
        private const float FlameNoiseSpeed = 4.6f;

        /// <summary>Light moves slower than the flame that gives it, and in one soft octave: a wall that breathes, never one that strobes.</summary>
        private const float LightNoiseSpeed = 1.9f;

        private const float RattleFrequency = 38f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");

        private enum Kind
        {
            Bob,
            Hover,
            Spin,
            Sway,
            Fire,
            Flicker,
            Pulse,
            Heat,
            Breathe,
            Rattle,
            Peek,
            Spike,
        }

        private struct Entry
        {
            public Kind Kind;
            public Transform Target;
            public Light Light;
            public Renderer Renderer;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public Vector3 Axis;
            public Color Color;
            public float Amount;
            public float Speed;
            public float Phase;
            public float Base;

            /// <summary>How much of a light is left: 1 as built, 0 put out (<see cref="SetLevel"/>).</summary>
            public float Level;
        }

        private readonly List<Entry> _entries = new List<Entry>(16);
        private MaterialPropertyBlock _block;

        public int Count => _entries.Count;

        /// <summary>Floats up and down along local up.</summary>
        public void Bob(Transform target, float height, float speed, float phase) =>
            Add(new Entry { Kind = Kind.Bob, Target = target, Amount = height, Speed = speed, Phase = phase, Axis = Vector3.up });

        /// <summary>Bobs, turns slowly back and forth and tilts a little: a floating book or shard.</summary>
        public void Hover(Transform target, float height, float speed, float phase, float turnDegrees) =>
            Add(new Entry { Kind = Kind.Hover, Target = target, Amount = height, Speed = speed, Phase = phase, Base = turnDegrees });

        /// <summary>Turns steadily about a local axis.</summary>
        public void Spin(Transform target, Vector3 axis, float degreesPerSecond, float phase = 0f) =>
            Add(new Entry { Kind = Kind.Spin, Target = target, Axis = axis.normalized, Speed = degreesPerSecond, Phase = phase });

        /// <summary>Swings about a local axis like cloth or a chain in a draught: two sines, so it never looks mechanical.</summary>
        public void Sway(Transform target, Vector3 axis, float degrees, float speed, float phase) =>
            Add(new Entry { Kind = Kind.Sway, Target = target, Axis = axis.normalized, Amount = degrees, Speed = speed, Phase = phase });

        /// <summary>A flame that stretches and leans on noise, with its light breathing slower on noise of its own.</summary>
        public int Fire(Transform flame, Light light, float amount, float seed) =>
            Add(new Entry { Kind = Kind.Fire, Target = flame, Light = light, Amount = amount, Phase = seed, Base = light != null ? light.intensity : 0f });

        /// <summary>A light whose intensity breathes on noise, with no flame of its own.</summary>
        public int Flicker(Light light, float amount, float seed) =>
            Add(new Entry { Kind = Kind.Flicker, Light = light, Amount = amount, Phase = seed, Base = light.intensity });

        /// <summary>Brightens and dims an additive or unlit renderer's colour: lava, runes, halos.</summary>
        public int Pulse(Renderer renderer, Color color, float amount, float speed, float phase) =>
            Add(new Entry { Kind = Kind.Pulse, Renderer = renderer, Color = color, Amount = amount, Speed = speed, Phase = phase });

        /// <summary>A toon part that glows, cools over a period and flares again: a blade fresh from the forge.</summary>
        public void Heat(Renderer renderer, Color color, float emission, float period, float phase) =>
            Add(new Entry { Kind = Kind.Heat, Renderer = renderer, Color = color, Base = emission, Speed = period, Phase = phase });

        /// <summary>Scales gently up and down: a glow swelling and settling.</summary>
        public void Breathe(Transform target, float amount, float speed, float phase) =>
            Add(new Entry { Kind = Kind.Breathe, Target = target, Amount = amount, Speed = speed, Phase = phase });

        /// <summary>Still most of the time, then a short shiver about an axis, once per period: a chest lid that wants out.</summary>
        public void Rattle(Transform target, Vector3 axis, float degrees, float period, float phase) =>
            Add(new Entry { Kind = Kind.Rattle, Target = target, Axis = axis.normalized, Amount = degrees, Speed = period, Phase = phase });

        /// <summary>Slides out by an offset, sniffs, and slips back, once per period: a rat's nose at its hole.</summary>
        public void Peek(Transform target, Vector3 offset, float period, float phase) =>
            Add(new Entry { Kind = Kind.Peek, Target = target, Axis = offset, Speed = period, Phase = phase });

        /// <summary>Snaps up out of the floor and sinks back, once per period: a spike trap ticking over.</summary>
        public void Spike(Transform target, float height, float period, float phase) =>
            Add(new Entry { Kind = Kind.Spike, Target = target, Amount = height, Speed = period, Phase = phase });

        /// <summary>Forgets every motion: used when a place is rebuilt.</summary>
        public void Clear() => _entries.Clear();

        /// <summary>
        /// Turns one light down (0: out) or back up (1: as built): a flame with
        /// its lamp, a lamp alone, or a pulsing glow. <paramref name="entry"/>
        /// is what <see cref="Fire"/>, <see cref="Flicker"/> or <see cref="Pulse"/> returned.
        /// </summary>
        public void SetLevel(int entry, float level)
        {
            if (entry < 0 || entry >= _entries.Count) return;
            var e = _entries[entry];
            e.Level = Mathf.Max(0f, level);
            _entries[entry] = e;
        }

        /// <summary>Gives a pulsing glow another colour.</summary>
        public void SetColor(int entry, Color color)
        {
            if (entry < 0 || entry >= _entries.Count) return;
            var e = _entries[entry];
            e.Color = color;
            _entries[entry] = e;
        }

        private int Add(Entry entry)
        {
            entry.Level = 1f;
            if (entry.Target != null)
            {
                entry.Position = entry.Target.localPosition;
                entry.Rotation = entry.Target.localRotation;
                entry.Scale = entry.Target.localScale;
            }

            _entries.Add(entry);
            return _entries.Count - 1;
        }

        private void Update() => Sample(Time.time);

        /// <summary>Poses everything for a moment in time. The gallery calls this in edit mode, where Update never runs.</summary>
        public void Sample(float time)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                switch (e.Kind)
                {
                    case Kind.Bob:
                        if (e.Target == null) break;
                        e.Target.localPosition = e.Position + e.Axis * (Mathf.Sin(time * e.Speed + e.Phase) * e.Amount);
                        break;

                    case Kind.Hover:
                    {
                        if (e.Target == null) break;
                        float s = time * e.Speed + e.Phase;
                        e.Target.localPosition = e.Position + Vector3.up * (Mathf.Sin(s) * e.Amount);
                        float yaw = Mathf.Sin(s * 0.37f) * e.Base;
                        float tilt = Mathf.Sin(s * 0.71f + 1.3f) * 6f;
                        e.Target.localRotation = e.Rotation * Quaternion.Euler(tilt, yaw, tilt * 0.5f);
                        break;
                    }

                    case Kind.Spin:
                        if (e.Target == null) break;
                        e.Target.localRotation = e.Rotation * Quaternion.AngleAxis(time * e.Speed + e.Phase, e.Axis);
                        break;

                    case Kind.Sway:
                    {
                        if (e.Target == null) break;
                        float s = time * e.Speed + e.Phase;
                        float angle = (Mathf.Sin(s) * 0.75f + Mathf.Sin(s * 2.3f + 0.7f) * 0.25f) * e.Amount;
                        e.Target.localRotation = e.Rotation * Quaternion.AngleAxis(angle, e.Axis);
                        break;
                    }

                    case Kind.Fire:
                    {
                        float n = Noise(e.Phase, time * FlameNoiseSpeed);
                        if (e.Target != null)
                        {
                            float stretch = 1f + (n - 0.5f) * 2f * e.Amount;
                            float squeeze = 1f - (n - 0.5f) * e.Amount * 0.6f;
                            e.Target.localScale = new Vector3(e.Scale.x * squeeze, e.Scale.y * stretch, e.Scale.z * squeeze) * e.Level;
                            float lean = (Mathf.PerlinNoise(e.Phase + 31f, time * 2.1f) - 0.5f) * 16f * e.Amount;
                            e.Target.localRotation = e.Rotation * Quaternion.Euler(lean * 0.5f, 0, lean);
                        }

                        if (e.Light != null) e.Light.intensity = e.Base * e.Level * (1f + LightNoise(e.Phase, time) * 1.4f * e.Amount);
                        break;
                    }

                    case Kind.Flicker:
                        if (e.Light == null) break;
                        e.Light.intensity = e.Base * e.Level * (1f + LightNoise(e.Phase, time) * 2f * e.Amount);
                        break;

                    case Kind.Pulse:
                    {
                        if (e.Renderer == null) break;
                        float s = time * e.Speed + e.Phase;
                        float wave = Mathf.Sin(s) * 0.65f + (Mathf.PerlinNoise(e.Phase, time * 0.9f) - 0.5f) * 0.7f;
                        float k = Mathf.Max(0f, 1f + wave * e.Amount) * e.Level;
                        _block.Clear();
                        _block.SetColor(ColorId, new Color(e.Color.r * k, e.Color.g * k, e.Color.b * k, e.Color.a));
                        e.Renderer.SetPropertyBlock(_block);
                        break;
                    }

                    case Kind.Heat:
                    {
                        if (e.Renderer == null) break;
                        // Cools along an ease-out curve, then flares back over the last tenth.
                        float u = Mathf.Repeat(time + e.Phase, e.Speed) / e.Speed;
                        float heat = u < 0.9f ? 1f - Mathf.Sqrt(u / 0.9f) * 0.75f : Mathf.Lerp(0.25f, 1f, (u - 0.9f) / 0.1f);
                        _block.Clear();
                        _block.SetColor(ColorId, Color.Lerp(new Color(0.45f, 0.32f, 0.3f), e.Color, heat));
                        _block.SetFloat(EmissionId, e.Base * heat);
                        e.Renderer.SetPropertyBlock(_block);
                        break;
                    }

                    case Kind.Breathe:
                        if (e.Target == null) break;
                        e.Target.localScale = e.Scale * (1f + Mathf.Sin(time * e.Speed + e.Phase) * e.Amount);
                        break;

                    case Kind.Rattle:
                    {
                        if (e.Target == null) break;
                        float u = Mathf.Repeat(time + e.Phase, e.Speed);
                        const float length = 0.55f;
                        float shake = u < length ? Mathf.Sin(u / length * Mathf.PI) * Mathf.Sin(time * RattleFrequency) : 0f;
                        e.Target.localRotation = e.Rotation * Quaternion.AngleAxis(shake * e.Amount, e.Axis);
                        break;
                    }

                    case Kind.Peek:
                    {
                        if (e.Target == null) break;
                        float u = Mathf.Repeat(time + e.Phase, e.Speed) / e.Speed;
                        float out01 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.6f, u)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 0.92f, u)));
                        float sniff = out01 > 0.95f ? Mathf.Sin(time * 22f) * 0.08f : 0f;
                        e.Target.localPosition = e.Position + e.Axis * (out01 + sniff);
                        break;
                    }

                    case Kind.Spike:
                    {
                        if (e.Target == null) break;
                        float u = Mathf.Repeat(time + e.Phase, e.Speed) / e.Speed;
                        // Out fast, hold, sink slowly.
                        float up = u < 0.08f ? Mathf.SmoothStep(0f, 1f, u / 0.08f) : u < 0.3f ? 1f : u < 0.55f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.3f) / 0.25f) : 0f;
                        e.Target.localPosition = e.Position + Vector3.up * ((up - 1f) * e.Amount);
                        break;
                    }
                }
            }
        }

        /// <summary>A lamp's slow breath around 0, about -0.5 to 0.5. The seed also moves it along the noise, so no two lamps breathe together.</summary>
        private static float LightNoise(float seed, float time) => Mathf.PerlinNoise(seed + 17.7f, time * LightNoiseSpeed + seed * 3.7f) - 0.5f;

        /// <summary>Two octaves of Perlin noise in 0..1.</summary>
        private static float Noise(float seed, float t) => Mathf.PerlinNoise(seed, t) * 0.7f + Mathf.PerlinNoise(seed + 9.3f, t * 2.9f) * 0.3f;
    }
}
