using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// The light a place carries in its stone. While a corridor segment, a gate
    /// or a room is baked, this gathers the solid parts into a coarse grid and
    /// the baked halos into a list of small lamps, then paints every vertex:
    /// darker and cooler where stone meets stone (a pillar's foot, the joint
    /// under a coffin, the crook of an arch), warmer near a flame, and each
    /// block a touch lighter or darker than the next. A pillar between a flame
    /// and a wall throws a soft shadow on it. Molten seams, windows and
    /// crystals light their surroundings the same way. It costs nothing per
    /// frame: the result rides on the vertices of the mesh the place already draws.
    /// </summary>
    public sealed class WorldShade
    {
        /// <summary>Faces longer than this (metres) are cut, so shade and light have somewhere to land.</summary>
        public const float MaxEdge = 0.95f;

        /// <summary>Where shade or light changes quickly along an edge, the edge is cut again, down to this length.</summary>
        public const float MinEdge = 0.46f;

        /// <summary>How far the middle of an edge may lie from the mean of its ends before the edge is cut there.</summary>
        private const float Step = 0.09f;

        /// <summary>A place wider than this is open country (the Hall): shaded only inside a focus box.</summary>
        public const float MaxExtent = 26f;

        private const float FineCell = 0.2f;
        private const int MaxCells = 72;
        private const float Jitter = 0.07f;

        /// <summary>Shade only takes light away; open faces get this much back so the place keeps its value.</summary>
        private const float Lift = 1.12f;

        private struct Lamp
        {
            public Vector3 At;

            /// <summary>Half the size of a glowing part: light leaves from its nearest point, so a long seam lights its whole length.</summary>
            public Vector3 Half;
            public Vector3 Light;
            public float Range;
        }

        /// <summary>What the bake leaves on one vertex: its paint, the lamplight that reaches it, and how shut in it is (0 open, 1 buried).</summary>
        public struct Shaded
        {
            public Color Paint;
            public Vector3 Light;
            public float Shade;

            /// <summary>True when this point, halfway between two others, is lit so unlike their mean that the graphics card should not draw a straight line over it.</summary>
            public bool OffLine(Shaded a, Shaded b) =>
                Mathf.Abs(Shade - (a.Shade + b.Shade) * 0.5f) > Step
                || Mathf.Abs(Light.x - (a.Light.x + b.Light.x) * 0.5f) > Step || Mathf.Abs(Light.y - (a.Light.y + b.Light.y) * 0.5f) > Step || Mathf.Abs(Light.z - (a.Light.z + b.Light.z) * 0.5f) > Step;
        }

        private readonly List<Lamp> _lamps = new List<Lamp>();

        /// <summary>The lamps that reach the part being painted.</summary>
        private readonly List<Lamp> _around = new List<Lamp>();
        private Vector3 _min;
        private float _cell;
        private int _nx, _ny, _nz;
        private float[] _near;
        private float[] _far;

        /// <summary>The filled cells before they are softened: what stands between a lamp and a wall.</summary>
        private float[] _solid;

        /// <summary>False when the place is too large and no focus was given.</summary>
        public bool Ready => _near != null;

        /// <summary>Follows the old-picture switch, like <see cref="FaceSeparation"/>.</summary>
        public static bool Enabled => FaceSeparation.Enabled;

        /// <summary>Lays out the grid over the solids' bounds, or over the focus box when one is given.</summary>
        public void Frame(Bounds solids, Bounds? focus)
        {
            _near = _far = _solid = null;
            var b = focus ?? solids;
            float extent = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (extent <= 0.01f || extent > MaxExtent) return;
            _cell = Mathf.Max(FineCell, extent / (MaxCells - 2));
            _min = b.min;
            _nx = Mathf.Clamp(Mathf.CeilToInt(b.size.x / _cell), 1, MaxCells);
            _ny = Mathf.Clamp(Mathf.CeilToInt(b.size.y / _cell), 1, MaxCells);
            _nz = Mathf.Clamp(Mathf.CeilToInt(b.size.z / _cell), 1, MaxCells);
            _near = new float[_nx * _ny * _nz];
        }

        /// <summary>Marks the cells a solid part fills. Thin and flat parts cast no shade; hollow shapes are left out.</summary>
        public void Block(Mesh mesh, Matrix4x4 matrix)
        {
            if (_near == null) return;
            var bounds = mesh.bounds;
            var axisX = (Vector3)matrix.GetColumn(0) * bounds.size.x;
            var axisY = (Vector3)matrix.GetColumn(1) * bounds.size.y;
            var axisZ = (Vector3)matrix.GetColumn(2) * bounds.size.z;
            float sx = axisX.magnitude, sy = axisY.magnitude, sz = axisZ.magnitude;
            if (sx < 0.02f || sy < 0.02f || sz < 0.02f) return;
            if (sx < 0.12f && sy < 0.12f && sz < 0.12f) return;
            bool box = mesh.vertexCount == 24;
            int wide = (sx > 1.6f ? 1 : 0) + (sy > 1.6f ? 1 : 0) + (sz > 1.6f ? 1 : 0);
            if (!box && wide > 1) return;

            // Round shapes fill less of their box.
            float reach = box ? 0.5f : 0.4f;
            var centre = matrix.MultiplyPoint3x4(bounds.center);
            var half = new Vector3(
                Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
                Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
                Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)) * reach;
            var lo = (centre - half - _min) / _cell;
            var hi = (centre + half - _min) / _cell;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(lo.x)), x1 = Mathf.Min(_nx - 1, Mathf.FloorToInt(hi.x));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(lo.y)), y1 = Mathf.Min(_ny - 1, Mathf.FloorToInt(hi.y));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(lo.z)), z1 = Mathf.Min(_nz - 1, Mathf.FloorToInt(hi.z));
            var ux = axisX / sx;
            var uy = axisY / sy;
            var uz = axisZ / sz;
            float inv = 1f / _cell;
            for (int z = z0; z <= z1; z++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        var d = _min + new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * _cell - centre;
                        // How much of the cell the part covers along each of its own axes, so a face moves smoothly.
                        float cx = Mathf.Clamp01((sx * reach - Mathf.Abs(Vector3.Dot(d, ux))) * inv + 0.5f);
                        if (cx <= 0f) continue;
                        float cy = Mathf.Clamp01((sy * reach - Mathf.Abs(Vector3.Dot(d, uy))) * inv + 0.5f);
                        if (cy <= 0f) continue;
                        float cz = Mathf.Clamp01((sz * reach - Mathf.Abs(Vector3.Dot(d, uz))) * inv + 0.5f);
                        float fill = cx * cy * cz;
                        int at = x + _nx * (y + _ny * z);
                        if (fill > _near[at]) _near[at] = fill;
                    }
                }
            }
        }

        /// <summary>A baked halo is a flame's glow: it also warms the stone around it.</summary>
        public void Glow(Mesh mesh, Matrix4x4 matrix, Color color)
        {
            if (_near == null || mesh != MeshFactory.Quad || color.a <= 0.02f) return;
            var normal = matrix.MultiplyVector(Vector3.forward).normalized;
            // Pools lie on the floor and are already light on stone.
            if (Mathf.Abs(normal.y) > 0.7f) return;
            float size = Mathf.Max(((Vector3)matrix.GetColumn(0)).magnitude, ((Vector3)matrix.GetColumn(1)).magnitude);
            float strength = Mathf.Min(color.a * 3.6f, 1.5f);
            _lamps.Add(new Lamp
            {
                At = matrix.MultiplyPoint3x4(Vector3.zero),
                Light = new Vector3(color.r, color.g, color.b) * strength,
                Range = Mathf.Clamp(size * 2f, 1.3f, 5.2f),
            });
        }

        /// <summary>A part that glows by itself (a molten seam, a window, a crystal, a furnace mouth) lights the stone near it.</summary>
        public void Ember(Mesh mesh, Matrix4x4 matrix, Color color)
        {
            float glow = color.a * 3f;
            if (_near == null || glow < 0.35f) return;
            var bounds = mesh.bounds;
            var half = new Vector3(
                Mathf.Abs(matrix.m00) * bounds.extents.x + Mathf.Abs(matrix.m01) * bounds.extents.y + Mathf.Abs(matrix.m02) * bounds.extents.z,
                Mathf.Abs(matrix.m10) * bounds.extents.x + Mathf.Abs(matrix.m11) * bounds.extents.y + Mathf.Abs(matrix.m12) * bounds.extents.z,
                Mathf.Abs(matrix.m20) * bounds.extents.x + Mathf.Abs(matrix.m21) * bounds.extents.y + Mathf.Abs(matrix.m22) * bounds.extents.z);
            float x = half.x * 2f, y = half.y * 2f, z = half.z * 2f;
            // The glow of a surface grows with its face, the two longest sides together.
            float face = Mathf.Max(x * y, Mathf.Max(y * z, x * z));
            if (face < 0.004f) return;
            float size = Mathf.Sqrt(face);
            float strength = Mathf.Min(glow, 1.6f) * Mathf.Clamp01(0.35f + size * 0.9f) * 0.95f;
            _lamps.Add(new Lamp
            {
                At = matrix.MultiplyPoint3x4(bounds.center),
                Half = half,
                Light = new Vector3(color.r, color.g, color.b) * strength,
                Range = Mathf.Clamp(0.75f + size * 1.6f, 0.9f, 3.4f),
            });
        }

        /// <summary>Softens the filled grid into a near and a far shade, once every part is in.</summary>
        public void Settle()
        {
            if (_near == null) return;
            _solid = (float[])_near.Clone();
            var scratch = new float[_near.Length];
            Blur(_near, scratch, Mathf.Max(1, Mathf.RoundToInt(0.2f / _cell)));
            _far = (float[])_near.Clone();
            Blur(_far, scratch, Mathf.Max(1, Mathf.RoundToInt(0.55f / _cell)));
        }

        /// <summary>Picks the lamps that can reach a part, before its vertices are painted.</summary>
        public void Near(Bounds part)
        {
            _around.Clear();
            for (int i = 0; i < _lamps.Count; i++)
            {
                var lamp = _lamps[i];
                if (new Bounds(lamp.At, (lamp.Half + Vector3.one * lamp.Range) * 2f).Intersects(part)) _around.Add(lamp);
            }
        }

        /// <summary>
        /// Faces no camera in the den ever sees: the ones that look away down
        /// the corridor, the undersides of what lies on the floor and the
        /// outsides of the walls. They keep their shape and lose the fine cuts.
        /// </summary>
        public static bool Unseen(Vector3 position, Vector3 normal) =>
            normal.z > 0.6f || (normal.y < -0.7f && position.y < 0.7f) || (normal.x * position.x > 0f && Mathf.Abs(normal.x) > 0.7f && Mathf.Abs(position.x) > 2.9f);

        /// <summary>What shade, lamplight and the block's own tone make of a vertex.</summary>
        public Shaded Paint(Vector3 position, Vector3 normal, Color color, float tone)
        {
            float near = Sample(_near, position + normal * 0.3f);
            float far = Sample(_far, position + normal * 0.8f);
            float shade = Mathf.Clamp01(near * 1.0f + far * 0.6f);
            shade = shade * shade * (3f - 2f * shade);

            var light = Vector3.zero;
            for (int i = 0; i < _around.Count; i++)
            {
                var lamp = _around[i];
                var to = lamp.At - position;
                to.x -= Mathf.Clamp(to.x, -lamp.Half.x, lamp.Half.x);
                to.y -= Mathf.Clamp(to.y, -lamp.Half.y, lamp.Half.y);
                to.z -= Mathf.Clamp(to.z, -lamp.Half.z, lamp.Half.z);
                float square = to.sqrMagnitude;
                if (square >= lamp.Range * lamp.Range) continue;
                float distance = Mathf.Sqrt(square);
                float facing = distance < 1e-3f ? 1f : Vector3.Dot(to, normal) / distance;
                // Light wraps a little past the edge of a stone, the way a big soft flame does.
                facing = Mathf.Clamp01(facing * 0.72f + 0.28f);
                if (facing <= 0f) continue;
                float falloff = 1f - square / (lamp.Range * lamp.Range);
                falloff *= falloff / (1f + square * 0.7f);
                float strength = falloff * facing;
                if (strength < 0.012f) continue;
                light += lamp.Light * (strength * Clear(position + normal * (_cell * 1.2f), to, distance));
            }

            tone *= Lift;
            return new Shaded
            {
                Paint = new Color(Mathf.Clamp01(color.r * tone), Mathf.Clamp01(color.g * tone), Mathf.Clamp01(color.b * tone), color.a),
                Light = light,
                Shade = shade,
            };
        }

        /// <summary>How much of a lamp's light gets past what stands in between, 0 to 1: soft, because the cells are filled in parts.</summary>
        private float Clear(Vector3 from, Vector3 to, float distance)
        {
            // The last stretch is the lamp's own fitting.
            float reach = distance - 0.4f;
            if (reach <= _cell) return 1f;
            float step = _cell * 1.3f;
            int steps = Mathf.Min(12, Mathf.CeilToInt(reach / step));
            var stride = to * (reach / (distance * steps));
            float blocked = 0f;
            for (int i = 0; i < steps; i++)
            {
                int x = (int)((from.x - _min.x) / _cell), y = (int)((from.y - _min.y) / _cell), z = (int)((from.z - _min.z) / _cell);
                if (x >= 0 && y >= 0 && z >= 0 && x < _nx && y < _ny && z < _nz) blocked += _solid[x + _nx * (y + _ny * z)];
                if (blocked >= 1.2f) return 0f;
                from += stride;
            }

            return Mathf.Clamp01(1f - blocked / 1.2f);
        }

        /// <summary>One block's tone: a few percent either way for stones of some size, none for small parts.</summary>
        public static float Tone(Mesh mesh, Matrix4x4 matrix, int order)
        {
            var size = mesh.bounds.size;
            float x = ((Vector3)matrix.GetColumn(0)).magnitude * size.x;
            float y = ((Vector3)matrix.GetColumn(1)).magnitude * size.y;
            float z = ((Vector3)matrix.GetColumn(2)).magnitude * size.z;
            float largest = Mathf.Max(x, Mathf.Max(y, z));
            if (largest < 0.35f) return 1f;
            float roll = Mathf.Repeat(order * 0.61803f + 0.137f, 1f) * 2f - 1f;
            return 1f + roll * Jitter;
        }

        private float Sample(float[] grid, Vector3 at)
        {
            float x = Mathf.Clamp((at.x - _min.x) / _cell - 0.5f, 0f, _nx - 1);
            float y = Mathf.Clamp((at.y - _min.y) / _cell - 0.5f, 0f, _ny - 1);
            float z = Mathf.Clamp((at.z - _min.z) / _cell - 0.5f, 0f, _nz - 1);
            int x0 = (int)x, y0 = (int)y, z0 = (int)z;
            int x1 = Mathf.Min(x0 + 1, _nx - 1), y1 = Mathf.Min(y0 + 1, _ny - 1), z1 = Mathf.Min(z0 + 1, _nz - 1);
            float fx = x - x0, fy = y - y0, fz = z - z0;
            int sy = _nx, sz = _nx * _ny;
            float a = Mathf.Lerp(Mathf.Lerp(grid[x0 + y0 * sy + z0 * sz], grid[x1 + y0 * sy + z0 * sz], fx),
                Mathf.Lerp(grid[x0 + y1 * sy + z0 * sz], grid[x1 + y1 * sy + z0 * sz], fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(grid[x0 + y0 * sy + z1 * sz], grid[x1 + y0 * sy + z1 * sz], fx),
                Mathf.Lerp(grid[x0 + y1 * sy + z1 * sz], grid[x1 + y1 * sy + z1 * sz], fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        /// <summary>A box blur along each axis; the edge repeats, so a segment's end matches its neighbour's.</summary>
        private void Blur(float[] grid, float[] scratch, int radius)
        {
            Pass(grid, scratch, _nx, 1, _ny, _nx, _nz, _nx * _ny, radius);
            Pass(scratch, grid, _ny, _nx, _nx, 1, _nz, _nx * _ny, radius);
            Pass(grid, scratch, _nz, _nx * _ny, _nx, 1, _ny, _nx, radius);
            System.Array.Copy(scratch, grid, grid.Length);
        }

        private static void Pass(float[] from, float[] to, int count, int step, int countA, int stepA, int countB, int stepB, int radius)
        {
            float share = 1f / (radius * 2 + 1);
            for (int b = 0; b < countB; b++)
            {
                for (int a = 0; a < countA; a++)
                {
                    int start = a * stepA + b * stepB;
                    float sum = 0f;
                    for (int i = -radius; i <= radius; i++) sum += from[start + Mathf.Clamp(i, 0, count - 1) * step];
                    for (int i = 0; i < count; i++)
                    {
                        to[start + i * step] = sum * share;
                        sum += from[start + Mathf.Min(i + radius + 1, count - 1) * step] - from[start + Mathf.Max(i - radius, 0) * step];
                    }
                }
            }
        }
    }
}
