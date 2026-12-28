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
    /// block a touch lighter or darker than the next. It costs nothing per
    /// frame: the result is vertex colour in the mesh the place already draws.
    /// </summary>
    public sealed class WorldShade
    {
        /// <summary>Faces longer than this (metres) are cut, so shade and light have somewhere to land.</summary>
        public const float MaxEdge = 0.95f;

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
            public Vector3 Light;
            public float Range;
        }

        private readonly List<Lamp> _lamps = new List<Lamp>();
        private Vector3 _min;
        private float _cell;
        private int _nx, _ny, _nz;
        private float[] _near;
        private float[] _far;

        /// <summary>False when the place is too large and no focus was given.</summary>
        public bool Ready => _near != null;

        /// <summary>Follows the old-picture switch, like <see cref="FaceSeparation"/>.</summary>
        public static bool Enabled => FaceSeparation.Enabled;

        /// <summary>Lays out the grid over the solids' bounds, or over the focus box when one is given.</summary>
        public void Frame(Bounds solids, Bounds? focus)
        {
            _near = _far = null;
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
            float strength = Mathf.Min(color.a, 0.6f) * 1.5f;
            _lamps.Add(new Lamp
            {
                At = matrix.MultiplyPoint3x4(Vector3.zero),
                Light = new Vector3(color.r, color.g, color.b) * strength,
                Range = Mathf.Clamp(size * 1.5f, 0.9f, 4.2f),
            });
        }

        /// <summary>Softens the filled grid into a near and a far shade, once every part is in.</summary>
        public void Settle()
        {
            if (_near == null) return;
            var scratch = new float[_near.Length];
            Blur(_near, scratch, Mathf.Max(1, Mathf.RoundToInt(0.2f / _cell)));
            _far = (float[])_near.Clone();
            Blur(_far, scratch, Mathf.Max(1, Mathf.RoundToInt(0.55f / _cell)));
        }

        /// <summary>The colour of a vertex once shade, lamplight and the block's own tone are in it.</summary>
        public Color Paint(Vector3 position, Vector3 normal, Color color, float tone)
        {
            float near = Sample(_near, position + normal * 0.3f);
            float far = Sample(_far, position + normal * 0.8f);
            float shade = Mathf.Clamp01(near * 1.0f + far * 0.6f);
            shade = shade * shade * (3f - 2f * shade);

            // Shade is cooler than the lit stone, never black: the hue survives.
            tone *= Lift;
            float r = color.r * tone * Mathf.Lerp(1f, 0.46f, shade);
            float g = color.g * tone * Mathf.Lerp(1f, 0.44f, shade);
            float b = color.b * tone * Mathf.Lerp(1f, 0.56f, shade);

            var light = Vector3.zero;
            for (int i = 0; i < _lamps.Count; i++)
            {
                var lamp = _lamps[i];
                var to = lamp.At - position;
                float distance = to.magnitude;
                if (distance >= lamp.Range) continue;
                float falloff = 1f - distance / lamp.Range;
                float facing = distance < 1e-3f ? 1f : Vector3.Dot(to, normal) / distance;
                light += lamp.Light * (falloff * falloff * Mathf.Clamp01(facing * 0.75f + 0.25f));
            }

            float grey = color.r * 0.35f + color.g * 0.4f + color.b * 0.25f;
            float open = 1f - shade * 0.5f;
            r += light.x * (color.r * 0.55f + grey * 0.75f) * open;
            g += light.y * (color.g * 0.55f + grey * 0.75f) * open;
            b += light.z * (color.b * 0.55f + grey * 0.75f) * open;
            return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), color.a);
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
