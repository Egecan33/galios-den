using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Keeps the faces of parts that are baked together off each other's planes.
    /// The kit builds walls, floors, statues and props from boxes whose faces are
    /// often flush with a neighbour's (a stone set into a wall, a slab on a floor).
    /// Two faces on one plane fight in the depth buffer: each pixel picks one of the
    /// two colours by rounding, and the pick changes whenever the camera moves, a
    /// crawling speckle that a phone's screen shows at its worst. Each part is grown
    /// about its own centre by a few millimetres, smaller parts more than larger ones,
    /// so of two flush faces the smaller part's is always the one in front. A flat
    /// part (a quad) is lifted along its facing instead. Off under <c>?gfx=oldgfx</c>.
    /// </summary>
    public static class FaceSeparation
    {
        /// <summary>How far (metres) a world part the size of a point would move; a part of size s moves Reach / (1 + s).</summary>
        public const float Reach = 0.004f;

        /// <summary>The same for a character's parts: seen from a few metres, a fifth of a millimetre already settles it.</summary>
        public const float CharacterReach = 0.0008f;

        /// <summary>
        /// A further step of this much per place in the bake order (seven steps, then round again), so two
        /// parts of one size, as two floor slabs, still settle which is in front.
        /// </summary>
        public const float TieStep = 0.0001f;

        /// <summary>How far every other corridor segment is moved across and up, so overlapping ends of neighbours never share a plane.</summary>
        public const float SeamShift = 0.0005f;

        /// <summary>On unless the session asked for the old picture.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>How far a part whose largest side is <paramref name="size"/> metres moves out.</summary>
        public static float Push(float size, float reach = Reach) => reach / (1f + Mathf.Max(0f, size));

        /// <summary>
        /// <paramref name="matrix"/> (mesh to bake space) with the part grown or lifted
        /// so its faces sit in front of any larger part's flush faces.
        /// </summary>
        public static Matrix4x4 Apply(Mesh mesh, Matrix4x4 matrix, float reach = Reach, int order = 0)
        {
            if (!Enabled || mesh == null) return matrix;
            var bounds = mesh.bounds;
            var scale = new Vector3(matrix.GetColumn(0).magnitude, matrix.GetColumn(1).magnitude, matrix.GetColumn(2).magnitude);
            var extent = Vector3.Scale(bounds.size, scale);
            float size = Mathf.Max(extent.x, Mathf.Max(extent.y, extent.z));
            if (size <= 0f) return matrix;
            float push = Push(size, reach) + TieStep * (((order % 7) + 7) % 7) * (reach / Reach);

            const float flat = 1e-4f;
            var grow = Vector3.one;
            var lift = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
            {
                if (extent[axis] > flat)
                {
                    grow[axis] = (extent[axis] + 2f * push) / extent[axis];
                }
                else if (scale[axis] > 0f)
                {
                    // A flat part: move it along the side it faces, in its own units.
                    lift[axis] = Facing(mesh, axis) * push / scale[axis];
                }
            }

            var centre = bounds.center;
            return matrix * Matrix4x4.Translate(centre + lift) * Matrix4x4.Scale(grow) * Matrix4x4.Translate(-centre);
        }

        /// <summary>+1 or -1: which way a flat mesh's normals point along <paramref name="axis"/> (0 when they do not agree).</summary>
        private static float Facing(Mesh mesh, int axis)
        {
            var normals = mesh.normals;
            float sum = 0f;
            foreach (var n in normals) sum += n[axis];
            return Mathf.Abs(sum) < 1e-3f ? 0f : Mathf.Sign(sum);
        }
    }
}
