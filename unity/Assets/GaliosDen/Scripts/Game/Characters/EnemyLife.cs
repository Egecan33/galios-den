using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The small idle motions an enemy has beyond what <see cref="CharacterRig"/>
    /// drives: flames that flicker, pages that flap, slime that drips, chains
    /// and lanterns that swing, shards that orbit, glows that breathe. The
    /// builder registers pivots while it builds, then <see cref="Seal"/> packs
    /// them into an array; the per-frame work walks that array and allocates
    /// nothing. Runs in LateUpdate on scaled time, after the rig has posed
    /// its pivots, so hitstop freezes it with everything else and a pivot
    /// that mirrors a rig pivot sees this frame's pose.
    /// </summary>
    public sealed class EnemyLife : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private enum Motion
        {
            Swing,
            Spin,
            Pulse,
            Flicker,
            Drip,
            Rise,
            Hover,
            Mirror,
            Halo,
        }

        private struct Entry
        {
            public Motion Kind;
            public Transform Target;
            public Vector3 Axis;
            public float Amount;
            public float Rate;
            public float Phase;
            public Vector3 BasePosition;
            public Quaternion BaseRotation;
            public Vector3 BaseScale;
            public Transform Source;
            public Renderer Renderer;
            public Color Color;
            public float Level;
            public float Goal;
            public float Timer;
        }

        private readonly List<Entry> _pending = new List<Entry>();
        private Entry[] _entries = new Entry[0];
        private MaterialPropertyBlock _block;
        private float _time;

        /// <summary>The camera halos turn to; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>1 while its flames burn, 0 when they are out: scales every flickering flame and its halo. The Keeper's lantern in his last scene.</summary>
        public float Burning { get; set; } = 1f;

        /// <summary>The share of the haze round its flames, 1 as built: a camera close to a lantern sees less of it, or it hides the glass.</summary>
        public float Haze { get; set; } = 1f;

        /// <summary>How fast its small motions run: 1 as built, 0 stopped (a statue going still).</summary>
        public float Pace { get; set; } = 1f;

        /// <summary>Motions running on this enemy.</summary>
        public int Count => _entries.Length;

        /// <summary>Rocks a pivot back and forth: <paramref name="degrees"/> per axis at <paramref name="hz"/>.</summary>
        public void Swing(Transform pivot, Vector3 degrees, float hz, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Swing, Target = pivot, Axis = degrees, Rate = hz, Phase = phase });

        /// <summary>Turns a pivot steadily, <paramref name="degreesPerSecond"/> about each axis.</summary>
        public void Spin(Transform pivot, Vector3 degreesPerSecond, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Spin, Target = pivot, Axis = degreesPerSecond, Phase = phase });

        /// <summary>Breathes a pivot's scale by ±<paramref name="amount"/> (a fraction) per axis weight.</summary>
        public void Pulse(Transform pivot, float amount, float hz, float phase = 0f, Vector3? axes = null) =>
            Add(new Entry { Kind = Motion.Pulse, Target = pivot, Amount = amount, Rate = hz, Phase = phase, Axis = axes ?? Vector3.one });

        /// <summary>Bobs a pivot along <paramref name="offset"/> and back.</summary>
        public void Hover(Transform pivot, Vector3 offset, float hz, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Hover, Target = pivot, Axis = offset, Rate = hz, Phase = phase });

        /// <summary>
        /// A candle flame: the scale jumps to a new level a few times a second
        /// and eases there. A halo, when given, turns to the camera and dims
        /// and brightens with the flame.
        /// </summary>
        public void Flicker(Transform flame, float amount, Renderer halo = null, Color haloColor = default) =>
            Add(new Entry { Kind = Motion.Flicker, Target = flame, Amount = amount, Renderer = halo, Color = haloColor, Level = 1f, Goal = 1f });

        /// <summary>A drop that swells, falls <paramref name="distance"/>, shrinks away and starts again, every 1 / hz seconds.</summary>
        public void Drip(Transform drop, float distance, float hz, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Drip, Target = drop, Amount = distance, Rate = hz, Phase = phase });

        /// <summary>A mote or wisp that rises <paramref name="distance"/>, fading in and out, every 1 / hz seconds.</summary>
        public void Rise(Transform mote, float distance, float hz, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Rise, Target = mote, Amount = distance, Rate = hz, Phase = phase });

        /// <summary>Copies <paramref name="source"/>'s rotation, reflected left to right: a twin that mirrors the other.</summary>
        public void Mirror(Transform pivot, Transform source) =>
            Add(new Entry { Kind = Motion.Mirror, Target = pivot, Source = source });

        /// <summary>A soft glow quad that faces the camera and breathes by ±<paramref name="amount"/> of its colour.</summary>
        public void Halo(Transform quad, Renderer renderer, Color color, float amount, float hz, float phase = 0f) =>
            Add(new Entry { Kind = Motion.Halo, Target = quad, Renderer = renderer, Color = color, Amount = amount, Rate = hz, Phase = phase });

        private void Add(Entry entry)
        {
            if (entry.Target == null) return;
            entry.BasePosition = entry.Target.localPosition;
            entry.BaseRotation = entry.Target.localRotation;
            entry.BaseScale = entry.Target.localScale;
            _pending.Add(entry);
        }

        /// <summary>Packs the registered motions for the frame loop and puts every pivot in its first pose.</summary>
        public void Seal()
        {
            if (_pending.Count > 0)
            {
                var merged = new Entry[_entries.Length + _pending.Count];
                _entries.CopyTo(merged, 0);
                _pending.CopyTo(merged, _entries.Length);
                _entries = merged;
                _pending.Clear();
            }

            _block = _block ?? new MaterialPropertyBlock();
            _time = Random.value * 10f;
            Tick(1f / 120f);
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>Degrees to either side at which something turning is measured: together they show three leaves round a middle at every 60 degrees.</summary>
        private const float SpinEnd = 30f;

        /// <summary>
        /// Holds everything that waves or hovers at one end of its way (-1 or 1), or where it is now (null): the
        /// room an enemy needs is measured on the whole of a wave, not on the moment it walked in. What turns round it
        /// is held at the same two angles every time: the Living Tome's three leaves gave it 50 pixels more or less.
        /// </summary>
        public void Reach(float? end)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                ref var e = ref _entries[i];
                if (e.Target == null) continue;
                float wave = end ?? Mathf.Sin((_time * e.Rate + e.Phase) * Mathf.PI * 2f);
                if (e.Kind == Motion.Swing) e.Target.localRotation = e.BaseRotation * Quaternion.Euler(e.Axis * wave);
                else if (e.Kind == Motion.Hover) e.Target.localPosition = e.BasePosition + e.Axis * wave;
                else if (e.Kind == Motion.Spin)
                    e.Target.localRotation = e.BaseRotation * Quaternion.Euler(end.HasValue ? e.Axis.normalized * (SpinEnd * wave) : e.Axis * (_time + e.Phase * 10f));
            }
        }

        /// <summary>Advances every motion by <paramref name="dt"/> seconds. Allocates nothing; the gallery steps it by hand.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _time += dt * Pace;
            Quaternion facing = Quaternion.identity;
            bool haveFacing = false;
            for (int i = 0; i < _entries.Length; i++)
            {
                ref var e = ref _entries[i];
                if (e.Target == null) continue;
                float wave = Mathf.Sin((_time * e.Rate + e.Phase) * Mathf.PI * 2f);
                switch (e.Kind)
                {
                    case Motion.Swing:
                        e.Target.localRotation = e.BaseRotation * Quaternion.Euler(e.Axis * wave);
                        break;
                    case Motion.Spin:
                        e.Target.localRotation = e.BaseRotation * Quaternion.Euler(e.Axis * (_time + e.Phase * 10f));
                        break;
                    case Motion.Pulse:
                    {
                        var k = e.Axis * (e.Amount * wave);
                        e.Target.localScale = new Vector3(e.BaseScale.x * (1f + k.x), e.BaseScale.y * (1f + k.y), e.BaseScale.z * (1f + k.z));
                        break;
                    }

                    case Motion.Hover:
                        e.Target.localPosition = e.BasePosition + e.Axis * wave;
                        break;
                    case Motion.Flicker:
                        TickFlicker(ref e, dt, ref facing, ref haveFacing);
                        break;
                    case Motion.Drip:
                    {
                        float t = Frac(_time * e.Rate + e.Phase);
                        // Hangs and swells for the first half, then falls and shrinks away.
                        float fall = t < 0.5f ? 0f : (t - 0.5f) * 2f;
                        float size = t < 0.5f ? Mathf.Lerp(0.35f, 1f, t * 2f) : 1f - fall * fall;
                        e.Target.localPosition = e.BasePosition + Vector3.down * (e.Amount * fall * fall);
                        e.Target.localScale = e.BaseScale * Mathf.Max(0.01f, size);
                        break;
                    }

                    case Motion.Rise:
                    {
                        float t = Frac(_time * e.Rate + e.Phase);
                        float size = Mathf.Sin(t * Mathf.PI);
                        e.Target.localPosition = e.BasePosition + Vector3.up * (e.Amount * t) + new Vector3(Mathf.Sin(t * 9f + e.Phase * 6f) * 0.04f, 0, 0);
                        e.Target.localScale = e.BaseScale * Mathf.Max(0.01f, size);
                        break;
                    }

                    case Motion.Mirror:
                        if (e.Source != null)
                        {
                            var q = e.Source.localRotation;
                            e.Target.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);
                        }

                        break;
                    case Motion.Halo:
                        Face(ref e, ref facing, ref haveFacing);
                        if (e.Renderer != null)
                        {
                            e.Renderer.GetPropertyBlock(_block);
                            _block.SetColor(ColorId, e.Color * (1f + e.Amount * wave));
                            e.Renderer.SetPropertyBlock(_block);
                        }

                        break;
                }
            }
        }

        private void TickFlicker(ref Entry e, float dt, ref Quaternion facing, ref bool haveFacing)
        {
            e.Timer -= dt;
            if (e.Timer <= 0f)
            {
                e.Timer = Random.Range(0.05f, 0.16f);
                e.Goal = Random.Range(1f - e.Amount, 1f + e.Amount * 0.6f);
            }

            e.Level = Mathf.Lerp(e.Level, e.Goal, 1f - Mathf.Exp(-dt * 18f));
            float sway = Mathf.Sin(_time * 7.3f + e.Phase) * e.Amount * 0.25f;
            e.Target.localScale = new Vector3(e.BaseScale.x * (2f - e.Level) * 0.5f + e.BaseScale.x * 0.5f, e.BaseScale.y * e.Level, e.BaseScale.z) * Mathf.Max(Burning, 0.001f);
            e.Target.localRotation = e.BaseRotation * Quaternion.Euler(0, 0, sway * 40f);
            if (e.Renderer == null) return;
            var halo = e.Renderer.transform;
            if (!haveFacing)
            {
                facing = ViewRotation();
                haveFacing = true;
            }

            halo.rotation = facing;
            e.Renderer.GetPropertyBlock(_block);
            _block.SetColor(ColorId, e.Color * (e.Level * Burning * Haze));
            e.Renderer.SetPropertyBlock(_block);
        }

        private void Face(ref Entry e, ref Quaternion facing, ref bool haveFacing)
        {
            if (!haveFacing)
            {
                facing = ViewRotation();
                haveFacing = true;
            }

            e.Target.rotation = facing;
        }

        private Quaternion ViewRotation()
        {
            var viewer = Viewer != null ? Viewer : Camera.main;
            return viewer != null ? viewer.transform.rotation : Quaternion.identity;
        }

        private static float Frac(float x) => x - Mathf.Floor(x);
    }
}
