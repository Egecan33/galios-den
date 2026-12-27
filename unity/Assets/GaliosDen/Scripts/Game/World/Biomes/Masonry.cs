using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Dressed stone for the dressers: blocks with a bevelled edge that is
    /// lighter than the face, and hipped lids. Each call makes a mesh at its
    /// real size, handed to the segment so it is released once baked. The
    /// colour given is the bevel's; the face is that colour times
    /// <c>face</c>. Nothing is built while the kit is muted, and no dice are
    /// rolled here, so a cached segment stays identical.
    /// </summary>
    internal static class Masonry
    {
        /// <summary>A block with all its visible edges cut. The underside is left out unless asked for.</summary>
        public static void Block(WorldKit kit, Segment s, Transform parent, Vector3 centre, Vector3 size, float bevel, Color edge, float face = 0.86f,
            Vector3 euler = default, bool underside = false)
        {
            if (kit.Muted) return;
            kit.Solid(parent, s.Temporary(BlockMesh(size, bevel, face, underside)), centre, Vector3.one, edge, euler);
        }

        /// <summary>A hipped lid: four sloping sides up to a smaller flat top. The base sits at <paramref name="foot"/>.</summary>
        public static void Lid(WorldKit kit, Segment s, Transform parent, Vector3 foot, Vector2 bottom, Vector2 top, float height, Color color, float slope = 0.84f,
            Vector3 euler = default)
        {
            if (kit.Muted) return;
            kit.Solid(parent, s.Temporary(LidMesh(bottom, top, height, slope)), foot, Vector3.one, color, euler);
        }

        /// <summary>
        /// A stone of an arch seen from the front: inner edge from <paramref name="a"/>
        /// to <paramref name="b"/>, outer edge from <paramref name="c"/> (above b) to
        /// <paramref name="d"/>, all in the arch's plane; its front face is cut
        /// back at the rim. The hidden back is left out.
        /// </summary>
        public static void Voussoir(WorldKit kit, Segment s, Transform parent, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float depth, float bevel, Color edge, float face = 0.86f)
        {
            if (kit.Muted) return;
            var mesh = new WorldMeshBuilder();
            var centre = (a + b + c + d) * 0.25f;
            var stone = new Color(face, face, face, 1f);
            var front = new Vector3(0, 0, -depth * 0.5f);
            var rim = front + new Vector3(0, 0, bevel);
            var corners = new[] { a - centre, b - centre, c - centre, d - centre };
            var inset = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                var toNext = (corners[(i + 1) % 4] - corners[i]).normalized;
                var toLast = (corners[(i + 3) % 4] - corners[i]).normalized;
                inset[i] = corners[i] + (toNext + toLast) * bevel;
            }

            Out(mesh, inset[0] + front, inset[1] + front, inset[2] + front, inset[3] + front, stone);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Out(mesh, inset[i] + front, inset[j] + front, corners[j] + rim, corners[i] + rim, Color.white);

                // The underside is lit from the lane; the joints' cheeks and the top are only closed.
                Out(mesh, corners[i] + rim, corners[j] + rim, corners[j] - front, corners[i] - front, stone);
            }

            kit.Solid(parent, s.Temporary(mesh.ToMesh("Voussoir")), centre, Vector3.one, edge);
        }

        public static Mesh BlockMesh(Vector3 size, float bevel, float face, bool underside)
        {
            var b = new WorldMeshBuilder();
            var h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
            var n = h - Vector3.one * bevel;
            var stone = new Color(face, face, face, 1f);
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, w = (axis + 2) % 3;
                for (int side = -1; side <= 1; side += 2)
                {
                    // The face.
                    if (underside || axis != 1 || side > 0)
                    {
                        Out(b, At(axis, side * h[axis], u, -n[u], w, -n[w]), At(axis, side * h[axis], u, n[u], w, -n[w]),
                            At(axis, side * h[axis], u, n[u], w, n[w]), At(axis, side * h[axis], u, -n[u], w, n[w]), stone);
                    }

                    // The cut edges it shares with the next axis.
                    for (int other = -1; other <= 1; other += 2)
                    {
                        bool below = (axis == 1 && side < 0) || (u == 1 && other < 0);
                        if (below && !underside) continue;
                        Out(b, At(axis, side * h[axis], u, other * n[u], w, -n[w]), At(axis, side * h[axis], u, other * n[u], w, n[w]),
                            At(axis, side * n[axis], u, other * h[u], w, n[w]), At(axis, side * n[axis], u, other * h[u], w, -n[w]), Color.white);
                    }
                }
            }

            for (int i = 0; i < 8; i++)
            {
                var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                if (sign.y < 0 && !underside) continue;
                b.TriangleOut(Vector3.Scale(sign, new Vector3(h.x, n.y, n.z)), Vector3.Scale(sign, new Vector3(n.x, h.y, n.z)),
                    Vector3.Scale(sign, new Vector3(n.x, n.y, h.z)), Vector3.zero, Color.white);
            }

            return b.ToMesh("Block");
        }

        public static Mesh LidMesh(Vector2 bottom, Vector2 top, float height, float slope)
        {
            var b = new WorldMeshBuilder();
            var side = new Color(slope, slope, slope, 1f);
            var lo = bottom * 0.5f;
            var hi = top * 0.5f;
            Vector3 L(int x, int z) => new Vector3(x * lo.x, 0f, z * lo.y);
            Vector3 H(int x, int z) => new Vector3(x * hi.x, height, z * hi.y);
            Out(b, H(-1, -1), H(1, -1), H(1, 1), H(-1, 1), Color.white);
            Out(b, L(-1, -1), L(1, -1), H(1, -1), H(-1, -1), side);
            Out(b, L(-1, 1), L(1, 1), H(1, 1), H(-1, 1), side);
            Out(b, L(-1, -1), L(-1, 1), H(-1, 1), H(-1, -1), side);
            Out(b, L(1, -1), L(1, 1), H(1, 1), H(1, -1), side);
            return b.ToMesh("Lid");
        }

        private static Vector3 At(int a, float va, int b, float vb, int c, float vc)
        {
            var p = Vector3.zero;
            p[a] = va;
            p[b] = vb;
            p[c] = vc;
            return p;
        }

        /// <summary>A quad turned so its front looks away from the origin.</summary>
        private static void Out(WorldMeshBuilder b, Vector3 p, Vector3 q, Vector3 r, Vector3 t, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(q - p, r - p), p + q + r + t) >= 0f) b.Quad(p, q, r, t, color);
            else b.Quad(p, t, r, q, color);
        }
    }
}
