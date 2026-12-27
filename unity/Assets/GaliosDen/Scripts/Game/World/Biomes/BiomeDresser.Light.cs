using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The painted light every biome shares: warm pools under lamps, lamplight
    /// falling across the stone it hangs on, and the dark skirt that seats a
    /// prop on the floor. All of it bakes into the segment's haze and glow
    /// meshes, so it costs no draw call and no real light.
    /// </summary>
    internal abstract partial class BiomeDresser
    {
        /// <summary>Contact shadow: a near-black plum, so it stays inside the family of the stone.</summary>
        protected static readonly Color ShadowTone = Palette.Hex(0x0E0718);

        /// <summary>Pools lie just above slabs and carpets, shadows just below the pools.</summary>
        private const float PoolLift = 0.046f;
        private const float ShadowLift = 0.022f;

        private static Mesh _doorGlow;

        /// <summary>
        /// The colour a lamp gives the stone it falls on: its hue pushed away
        /// from the violet of the masonry, so amber lands orange and not pink.
        /// </summary>
        protected static Color Warm(Color glow)
        {
            float top = Mathf.Max(0.001f, Mathf.Max(glow.r, Mathf.Max(glow.g, glow.b)));
            return new Color(top * Mathf.Pow(glow.r / top, 1.45f), top * Mathf.Pow(glow.g / top, 1.45f), top * Mathf.Pow(glow.b / top, 1.45f), 1f);
        }

        /// <summary>
        /// Lamplight on the floor: a wide faint ellipse with a warmer heart. It is
        /// mostly laid over the stone rather than added to it, which keeps it amber.
        /// </summary>
        protected void FloorPool(Transform parent, Vector3 at, float radiusX, float radiusZ, Color glow, float strength = 0.36f)
        {
            if (Kit.Muted) return;
            var warm = Warm(glow);
            var flat = new Vector3(90f, 0, 0);
            Kit.Haze(parent, MeshFactory.Quad, at + Vector3.up * PoolLift, new Vector3(radiusX * 2f, radiusZ * 2f, 1f), warm.WithAlpha(strength * 0.5f), flat);
            Kit.Haze(parent, MeshFactory.Quad, at + Vector3.up * (PoolLift + 0.002f), new Vector3(radiusX * 1.15f, radiusZ * 1.15f, 1f), warm.WithAlpha(strength * 0.55f), flat);
            Kit.Shine(parent, MeshFactory.Quad, at + Vector3.up * (PoolLift + 0.004f), new Vector3(radiusX * 1.3f, radiusZ * 1.3f, 1f), warm.WithAlpha(strength * 0.3f), flat);
        }

        /// <summary>
        /// Lamplight on an upright face, a pier or a wall: a patch from
        /// <paramref name="corner"/> along two edges, brightest nearest the
        /// source and gone at <paramref name="reach"/>. The patch ends where the
        /// face does, so the light never hangs in the air beside it.
        /// </summary>
        protected void LitFace(Segment s, Vector3 corner, Vector3 right, Vector3 up, float width, float height, Vector3 source, float reach, Color glow, float strength)
        {
            if (Kit.Muted || strength <= 0f) return;
            int across = Mathf.Clamp(Mathf.CeilToInt(width / 0.3f), 2, 8);
            int tall = Mathf.Clamp(Mathf.CeilToInt(height / 0.3f), 2, 10);
            var warm = Warm(glow);
            var b = new WorldMeshBuilder();
            for (int x = 0; x < across; x++)
            {
                for (int y = 0; y < tall; y++)
                {
                    var p0 = corner + right * (width * x / across) + up * (height * y / tall);
                    var p1 = corner + right * (width * x / across) + up * (height * (y + 1) / tall);
                    var p2 = corner + right * (width * (x + 1) / across) + up * (height * (y + 1) / tall);
                    var p3 = corner + right * (width * (x + 1) / across) + up * (height * y / tall);
                    Color c0 = Lit(p0, source, reach, warm, strength), c1 = Lit(p1, source, reach, warm, strength);
                    Color c2 = Lit(p2, source, reach, warm, strength), c3 = Lit(p3, source, reach, warm, strength);
                    if (c0.a + c1.a + c2.a + c3.a < 0.004f) continue;
                    b.Quad(p0, p1, p2, p3, c0, c1, c2, c3);
                }
            }

            if (b.VertexCount == 0) return;
            Kit.Haze(s.Static, s.Temporary(b.ToMesh("Lamplight")), Vector3.zero, Vector3.one, Color.white);
        }

        private static Color Lit(Vector3 p, Vector3 source, float reach, Color warm, float strength)
        {
            float near = Mathf.Clamp01(1f - Vector3.Distance(p, source) / reach);
            // Hotter at the heart: the colour climbs towards the flame as the light thickens.
            var c = Color.Lerp(warm * 0.82f, Color.Lerp(warm, Color.white, 0.18f), near);
            c.a = strength * near * Mathf.Sqrt(near);
            return c;
        }

        /// <summary>
        /// The dark skirt around something that stands on the floor: tight and
        /// dark at its foot, gone after <paramref name="spread"/>. The sizes are the
        /// foot's own; a turned prop passes its pivot as the parent.
        /// </summary>
        protected void FootShadow(Segment s, Transform parent, Vector3 at, float sizeX, float sizeZ, float strength = 0.6f, float spread = 0.38f)
        {
            if (Kit.Muted) return;
            var b = new WorldMeshBuilder();
            var half = new Vector2(sizeX * 0.5f, sizeZ * 0.5f);
            const int points = 12;
            float[] rings = { 0f, spread * 0.36f, spread };
            float[] alpha = { strength, strength * 0.42f, 0f };
            for (int r = 0; r + 1 < rings.Length; r++)
            {
                Color inner = ShadowTone.WithAlpha(alpha[r]), outer = ShadowTone.WithAlpha(alpha[r + 1]);
                for (int i = 0; i < points; i++)
                {
                    int j = (i + 1) % points;
                    b.Quad(Skirt(half, rings[r], i), Skirt(half, rings[r + 1], i), Skirt(half, rings[r + 1], j), Skirt(half, rings[r], j), inner, outer, outer, inner);
                }
            }

            var foot = ShadowTone.WithAlpha(strength);
            b.Quad(new Vector3(-half.x, 0, -half.y), new Vector3(-half.x, 0, half.y), new Vector3(half.x, 0, half.y), new Vector3(half.x, 0, -half.y), foot);
            Kit.Haze(parent, s.Temporary(b.ToMesh("Foot Shadow")), at + Vector3.up * ShadowLift, Vector3.one, Color.white);
        }

        /// <summary>Point i of twelve on a rectangle grown by a rounded margin.</summary>
        private static Vector3 Skirt(Vector2 half, float grow, int i)
        {
            int corner = i / 3;
            float sx = corner == 0 || corner == 3 ? 1f : -1f;
            float sz = corner < 2 ? 1f : -1f;
            float a = (corner * 90f + (i % 3) * 45f) * Mathf.Deg2Rad;
            return new Vector3(sx * half.x + Mathf.Cos(a) * grow, 0, sz * half.y + Mathf.Sin(a) * grow);
        }

        /// <summary>
        /// A cut stone: a box whose top rim slopes in by <paramref name="inset"/>
        /// over <paramref name="drop"/>, the slope in the paler colour of a worn
        /// edge. <paramref name="hanging"/> turns it over, for capitals and corbels.
        /// </summary>
        protected Transform Block(Segment s, Transform parent, Vector3 centre, Vector3 size, float inset, float drop, Color color, Color edge, Vector3 euler = default, bool hanging = false)
        {
            if (Kit.Muted) return null;
            var b = new WorldMeshBuilder();
            CutStone(b, Vector3.zero, size, inset, drop, color, edge, hanging);
            return Kit.Solid(parent, s.Temporary(b.ToMesh("Cut Stone")), centre, Vector3.one, Color.white, euler);
        }

        private static void CutStone(WorldMeshBuilder b, Vector3 centre, Vector3 size, float inset, float drop, Color color, Color edge, bool hanging)
        {
            float up = hanging ? -1f : 1f;
            var h = size * 0.5f;
            drop = Mathf.Min(drop, size.y * 0.95f);
            Vector3 P(float x, float y, float z) => centre + new Vector3(x, y * up, z);
            Color dark = Color.Lerp(color, Color.black, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                // Corners a (this) and c (next) of side i, walking round the block.
                Corner(i, h.x, h.z, out float ax, out float az);
                Corner(i + 1, h.x, h.z, out float cx, out float cz);
                Corner(i, h.x - inset, h.z - inset, out float ix, out float iz);
                Corner(i + 1, h.x - inset, h.z - inset, out float jx, out float jz);
                Face(b, centre, P(ax, -h.y, az), P(ax, h.y - drop, az), P(cx, h.y - drop, cz), P(cx, -h.y, cz), dark, color, color, dark);
                Face(b, centre, P(ax, h.y - drop, az), P(ix, h.y, iz), P(jx, h.y, jz), P(cx, h.y - drop, cz), edge, edge, edge, edge);
            }

            Face(b, centre, P(-h.x + inset, h.y, -h.z + inset), P(-h.x + inset, h.y, h.z - inset), P(h.x - inset, h.y, h.z - inset), P(h.x - inset, h.y, -h.z + inset), color, color, color, color);
            Face(b, centre, P(-h.x, -h.y, -h.z), P(-h.x, -h.y, h.z), P(h.x, -h.y, h.z), P(h.x, -h.y, -h.z), dark, dark, dark, dark);
        }

        private static void Corner(int i, float hx, float hz, out float x, out float z)
        {
            i &= 3;
            x = i == 0 || i == 3 ? -hx : hx;
            z = i < 2 ? -hz : hz;
        }

        /// <summary>A quad turned so it faces away from a point inside the solid.</summary>
        private static void Face(WorldMeshBuilder b, Vector3 inside, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c0, Color c1, Color c2, Color c3)
        {
            var n = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(n, (p0 + p1 + p2 + p3) * 0.25f - inside) < 0f) b.Quad(p0, p3, p2, p1, c0, c3, c2, c1);
            else b.Quad(p0, p1, p2, p3, c0, c1, c2, c3);
        }

        /// <summary>
        /// The light inside a doorway, one unit wide and tall and standing on its
        /// base: hottest low in the middle, sinking to embers at the sides and the
        /// top. Tinted by the part's colour.
        /// </summary>
        private static Mesh DoorGlow
        {
            get
            {
                if (_doorGlow != null) return _doorGlow;
                var b = new WorldMeshBuilder();
                const int across = 6, tall = 8;
                Color At(int x, int y)
                {
                    float dx = Mathf.Abs(x / (float)across - 0.5f) * 2f;
                    float dy = Mathf.Abs(y / (float)tall - 0.3f) / 0.7f;
                    float heat = Mathf.Clamp01(1.08f - Mathf.Sqrt(dx * dx * 0.55f + dy * dy));
                    return new Color(Mathf.Lerp(0.42f, 1.1f, heat), Mathf.Lerp(0.26f, 0.74f, heat), Mathf.Lerp(0.42f, 1.1f, heat), 1f);
                }

                Vector3 P(int x, int y) => new Vector3(x / (float)across - 0.5f, y / (float)tall, 0f);
                for (int x = 0; x < across; x++)
                {
                    for (int y = 0; y < tall; y++)
                    {
                        // Clockwise as seen from -z, where the corridor is.
                        b.Quad(P(x, y), P(x, y + 1), P(x + 1, y + 1), P(x + 1, y), At(x, y), At(x, y + 1), At(x + 1, y + 1), At(x + 1, y));
                    }
                }

                _doorGlow = b.ToMesh("GD_DoorGlow");
                return _doorGlow;
            }
        }
    }
}
