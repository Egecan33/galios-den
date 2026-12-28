using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Mountains made in code: a few summits, ridged noise laid over them, then
    /// weather. Rain runs down the slopes a drop at a time, cutting gullies and
    /// leaving what it carried at the foot; loose rock slides until no slope is
    /// steeper than it can hold, which gives the scree fans. The result is
    /// drawn in flat facets, dark on the steep faces, pale with snow only where
    /// the ground is high and gentle enough to hold it. The same seed makes the same
    /// mountains everywhere.
    /// </summary>
    public static class WorldTerrain
    {
        /// <summary>One summit of a range: where it stands (across, into the distance), how high and how wide.</summary>
        public struct Summit
        {
            public float X, Z, Height, Radius;

            public Summit(float x, float z, float height, float radius)
            {
                X = x;
                Z = z;
                Height = height;
                Radius = radius;
            }
        }

        /// <summary>The paints of a range.</summary>
        public struct Paints
        {
            public Color Rock;
            public Color Steep;
            public Color Scree;
            public Color Snow;

            /// <summary>Height at which snow starts to lie, in metres.</summary>
            public float SnowLine;

            /// <summary>Height below which gentle ground is loose stone.</summary>
            public float ScreeLine;
        }

        /// <summary>
        /// The heights of a range, weathered: a grid of (columns + 1) x (rows + 1), row by row.
        /// <paramref name="scale"/> is the size of its features (1 for mountains, less for crags),
        /// <paramref name="hold"/> the steepest slope loose rock can lie on.
        /// </summary>
        public static float[] Heights(Summit[] summits, Rect area, int columns, int rows, int seed, int drops, float scale = 1f, float hold = 1.9f)
        {
            int nx = columns + 1, nz = rows + 1;
            var h = new float[nx * nz];
            float cell = area.width / columns;
            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    float px = area.xMin + area.width * x / columns, pz = area.yMin + area.height * z / rows;
                    // The outline itself wanders, so no summit is a cone.
                    float ux = px / scale, uz = pz / scale;
                    float wx = px + (WorldNoise.Layers(ux * 0.16f, uz * 0.16f, seed, 3) - 0.5f) * 5f * scale;
                    float wz = pz + (WorldNoise.Layers(ux * 0.16f, uz * 0.16f, seed + 5, 3) - 0.5f) * 5f * scale;
                    float top = 0f;
                    foreach (var s in summits)
                    {
                        float d = Mathf.Sqrt((wx - s.X) * (wx - s.X) + (wz - s.Z) * (wz - s.Z)) / s.Radius;
                        float body = Mathf.Clamp01(1f - d);
                        // Steep near the summit, long at the foot.
                        body = Mathf.Pow(body, 1.35f);
                        top = Mathf.Max(top, body * s.Height);
                    }

                    float ridges = WorldNoise.Ridges(ux * 0.17f, uz * 0.17f, seed + 9, 4);
                    float rough = WorldNoise.Layers(ux * 0.55f, uz * 0.55f, seed + 13, 3) - 0.5f;
                    float share = Mathf.Clamp01(top / (3f * scale));
                    h[x + z * nx] = top * (0.5f + 0.85f * ridges) + rough * 1.9f * scale * share;
                }
            }

            Rain(h, nx, nz, cell, seed, drops);
            Slide(h, nx, nz, cell, hold, 4);
            return h;
        }

        /// <summary>Drops of rain: each runs downhill, takes rock where it is fast and leaves it where it slows.</summary>
        private static void Rain(float[] h, int nx, int nz, float cell, int seed, int drops)
        {
            for (int d = 0; d < drops; d++)
            {
                float x = WorldNoise.Hash(d, 1, seed) * (nx - 2), z = WorldNoise.Hash(d, 2, seed) * (nz - 2);
                float vx = 0f, vz = 0f, load = 0f, water = 1f;
                for (int step = 0; step < 26; step++)
                {
                    int ix = (int)x, iz = (int)z;
                    if (ix < 1 || iz < 1 || ix >= nx - 2 || iz >= nz - 2) break;
                    float fx = x - ix, fz = z - iz;
                    int i = ix + iz * nx;
                    float gx = Mathf.Lerp(h[i + 1] - h[i], h[i + nx + 1] - h[i + nx], fz) / cell;
                    float gz = Mathf.Lerp(h[i + nx] - h[i], h[i + nx + 1] - h[i + 1], fx) / cell;
                    vx = vx * 0.55f - gx;
                    vz = vz * 0.55f - gz;
                    float speed = Mathf.Sqrt(vx * vx + vz * vz);
                    if (speed < 0.02f) break;
                    float carry = Mathf.Min(speed, 2.2f) * water * 0.16f;
                    float change = load > carry ? (load - carry) * 0.35f : -(carry - load) * 0.32f;
                    if (h[i] + change < 0f) change = -h[i];
                    h[i] += change * (1f - fx) * (1f - fz);
                    h[i + 1] += change * fx * (1f - fz);
                    h[i + nx] += change * (1f - fx) * fz;
                    h[i + nx + 1] += change * fx * fz;
                    load -= change;
                    water *= 0.95f;
                    x += vx / speed;
                    z += vz / speed;
                }
            }
        }

        /// <summary>Loose rock slides off slopes steeper than <paramref name="hold"/> and heaps at their foot.</summary>
        private static void Slide(float[] h, int nx, int nz, float cell, float hold, int rounds)
        {
            float most = hold * cell;
            for (int r = 0; r < rounds; r++)
            {
                for (int z = 1; z < nz - 1; z++)
                {
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int i = x + z * nx;
                        int low = i;
                        float drop = most;
                        for (int k = 0; k < 4; k++)
                        {
                            int j = k == 0 ? i - 1 : k == 1 ? i + 1 : k == 2 ? i - nx : i + nx;
                            if (h[i] - h[j] <= drop) continue;
                            drop = h[i] - h[j];
                            low = j;
                        }

                        if (low == i) continue;
                        float move = (drop - most) * 0.4f;
                        h[i] -= move;
                        h[low] += move;
                    }
                }
            }
        }

        /// <summary>The range as flat facets. The lie of each quad's diagonal follows the slope, so crests stay sharp.</summary>
        public static void Build(WorldMeshBuilder b, float[] h, Rect area, int columns, int rows, Vector3 origin, Paints paints, int seed)
        {
            int nx = columns + 1;
            for (int z = 0; z < rows; z++)
            {
                for (int x = 0; x < columns; x++)
                {
                    int i = x + z * nx;
                    float a = h[i], c = h[i + 1], d = h[i + nx], e = h[i + nx + 1];
                    if (Mathf.Max(Mathf.Max(a, c), Mathf.Max(d, e)) < 0.12f) continue;
                    Vector3 pa = At(x, z, a), pc = At(x + 1, z, c), pd = At(x, z + 1, d), pe = At(x + 1, z + 1, e);
                    if (Mathf.Abs(a - e) < Mathf.Abs(c - d))
                    {
                        Facet(pa, pd, pe);
                        Facet(pa, pe, pc);
                    }
                    else
                    {
                        Facet(pa, pd, pc);
                        Facet(pd, pe, pc);
                    }
                }
            }

            Vector3 At(int x, int z, float y) => origin + new Vector3(area.xMin + area.width * x / columns, y, area.yMin + area.height * z / rows);

            void Facet(Vector3 p, Vector3 q, Vector3 r)
            {
                var n = Vector3.Cross(q - p, r - p).normalized;
                var middle = (p + q + r) / 3f;
                float y = middle.y - origin.y;
                float patch = WorldNoise.Value(middle.x * 0.7f, middle.z * 0.7f, seed + 3) - 0.5f;
                var paint = Color.Lerp(paints.Steep, paints.Rock, Mathf.InverseLerp(0.35f, 0.75f, n.y));
                paint = Color.Lerp(paint, paints.Scree, Mathf.InverseLerp(0.72f, 0.92f, n.y) * Mathf.InverseLerp(paints.ScreeLine, paints.ScreeLine * 0.2f, y));
                paint *= 1f + patch * 0.22f;
                float snow = Mathf.InverseLerp(paints.SnowLine - 0.8f, paints.SnowLine + 1.2f, y + patch * 2.4f) * Mathf.InverseLerp(0.5f, 0.68f, n.y);
                paint = Color.Lerp(paint, paints.Snow, snow);
                paint.a = 1f;
                b.Triangle(p, q, r, paint);
            }
        }
    }
}
