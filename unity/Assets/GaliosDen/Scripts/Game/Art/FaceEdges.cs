using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Finds the flat faces of a mesh and the straight edges around each. A
    /// face with three or four edges gives every vertex its distance to each
    /// edge; the distance to a straight line changes evenly across a flat face, so
    /// the graphics card can interpolate it and the shader knows, at every
    /// pixel, how far it is from the rim of its stone. That draws worn edges
    /// and soft faces without one extra triangle.
    /// </summary>
    internal sealed class FaceEdges
    {
        /// <summary>The distance written where a face has no such edge.</summary>
        public const float None = 9f;

        private const int CacheLimit = 256;
        private static readonly Dictionary<Mesh, FaceEdges> Cache = new Dictionary<Mesh, FaceEdges>();

        private struct Line
        {
            public int From;
            public int To;
        }

        private int[] _face;
        private List<Line>[] _lines;

        public static FaceEdges Of(Mesh mesh, Vector3[] vertices, int[] triangles)
        {
            if (Cache.TryGetValue(mesh, out var known)) return known;
            var made = new FaceEdges();
            made.Find(vertices, triangles);
            // Shapes made for one block are thrown away after the bake; only a shared shape is worth remembering, and those are few.
            if (Cache.Count >= CacheLimit) Cache.Clear();
            Cache[mesh] = made;
            return made;
        }

        /// <summary>The distances of vertex <paramref name="i"/> to its face's edges, measured on the placed vertices.</summary>
        public Vector4 Distances(int i, List<Vector3> placed, int start)
        {
            var result = new Vector4(None, None, None, None);
            int face = _face[i];
            if (face < 0 || _lines[face] == null) return result;
            var lines = _lines[face];
            var at = placed[start + i];
            for (int k = 0; k < lines.Count; k++)
            {
                var from = placed[start + lines[k].From];
                var along = placed[start + lines[k].To] - from;
                float length = along.magnitude;
                if (length > 1e-5f) result[k] = Vector3.Cross(along, at - from).magnitude / length;
            }

            return result;
        }

        private void Find(Vector3[] vertices, int[] triangles)
        {
            int count = triangles.Length / 3;
            var ids = new int[vertices.Length];
            var spots = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 5000f);
                if (!spots.TryGetValue(key, out int id)) spots[key] = id = spots.Count;
                ids[i] = id;
            }

            var normals = new Vector3[count];
            var parent = new int[count];
            var edges = new Dictionary<long, int>();
            for (int t = 0; t < count; t++)
            {
                parent[t] = t;
                Vector3 a = vertices[triangles[t * 3]], b = vertices[triangles[t * 3 + 1]], c = vertices[triangles[t * 3 + 2]];
                normals[t] = Vector3.Cross(b - a, c - a).normalized;
            }

            // Triangles side by side on one plane are one face.
            for (int t = 0; t < count; t++)
            {
                for (int e = 0; e < 3; e++)
                {
                    long key = Key(ids[triangles[t * 3 + e]], ids[triangles[t * 3 + (e + 1) % 3]]);
                    if (edges.TryGetValue(key, out int other))
                    {
                        if (Vector3.Dot(normals[t], normals[other]) > 0.9998f) parent[Root(parent, t)] = Root(parent, other);
                    }
                    else
                    {
                        edges[key] = t;
                    }
                }
            }

            _face = new int[vertices.Length];
            for (int i = 0; i < _face.Length; i++) _face[i] = -1;
            var numbers = new Dictionary<int, int>();
            var spoiled = new HashSet<int>();
            for (int t = 0; t < count; t++)
            {
                int root = Root(parent, t);
                if (!numbers.TryGetValue(root, out int face)) numbers[root] = face = numbers.Count;
                for (int e = 0; e < 3; e++)
                {
                    int v = triangles[t * 3 + e];
                    if (_face[v] >= 0 && _face[v] != face)
                    {
                        // A vertex shared round a curve belongs to no one face.
                        spoiled.Add(face);
                        spoiled.Add(_face[v]);
                    }

                    _face[v] = face;
                }
            }

            _lines = new List<Line>[numbers.Count];
            var uses = new Dictionary<long, int>();
            for (int t = 0; t < count; t++)
            {
                int face = numbers[Root(parent, t)];
                for (int e = 0; e < 3; e++)
                {
                    long key = Key(ids[triangles[t * 3 + e]], ids[triangles[t * 3 + (e + 1) % 3]]) * 4099L + face;
                    uses.TryGetValue(key, out int seen);
                    uses[key] = seen + 1;
                }
            }

            var tooMany = new HashSet<int>();
            for (int t = 0; t < count; t++)
            {
                int face = numbers[Root(parent, t)];
                if (spoiled.Contains(face) || tooMany.Contains(face)) continue;
                for (int e = 0; e < 3; e++)
                {
                    int from = triangles[t * 3 + e], to = triangles[t * 3 + (e + 1) % 3];
                    if (uses[Key(ids[from], ids[to]) * 4099L + face] != 1) continue;
                    var lines = _lines[face] ??= new List<Line>(4);
                    if (Known(lines, vertices, from, to)) continue;
                    if (lines.Count == 4)
                    {
                        tooMany.Add(face);
                        break;
                    }

                    lines.Add(new Line { From = from, To = to });
                }
            }

            for (int face = 0; face < _lines.Length; face++)
            {
                if (spoiled.Contains(face) || tooMany.Contains(face)) _lines[face] = null;
                else if (_lines[face] != null) Opposite(_lines[face], vertices);
            }

            // A face with a notch in it is not simple: an edge line would run through its middle.
            for (int v = 0; v < vertices.Length; v++)
            {
                int face = _face[v];
                if (face < 0 || _lines[face] == null) continue;
                foreach (var line in _lines[face])
                {
                    var along = vertices[line.To] - vertices[line.From];
                    var middle = Middle(_lines[face], vertices);
                    var n = Vector3.Cross(along, middle - vertices[line.From]);
                    if (Vector3.Dot(n, Vector3.Cross(along, vertices[v] - vertices[line.From])) < -1e-6f * n.magnitude)
                    {
                        _lines[face] = null;
                        break;
                    }
                }
            }
        }

        /// <summary>Puts edges that face each other two apart, so the shader can add a pair to get the face's width.</summary>
        private static void Opposite(List<Line> lines, Vector3[] vertices)
        {
            if (lines.Count != 4) return;
            var a = (vertices[lines[0].To] - vertices[lines[0].From]).normalized;
            int best = 1;
            float most = -1f;
            for (int i = 1; i < 4; i++)
            {
                float along = Mathf.Abs(Vector3.Dot(a, (vertices[lines[i].To] - vertices[lines[i].From]).normalized));
                if (along <= most) continue;
                most = along;
                best = i;
            }

            (lines[2], lines[best]) = (lines[best], lines[2]);
        }

        private static Vector3 Middle(List<Line> lines, Vector3[] vertices)
        {
            var sum = Vector3.zero;
            foreach (var line in lines) sum += vertices[line.From] + vertices[line.To];
            return sum / (lines.Count * 2);
        }

        private static bool Known(List<Line> lines, Vector3[] vertices, int from, int to)
        {
            foreach (var line in lines)
            {
                var start = vertices[line.From];
                var along = (vertices[line.To] - start).normalized;
                if (Vector3.Cross(along, vertices[from] - start).sqrMagnitude < 1e-8f && Vector3.Cross(along, vertices[to] - start).sqrMagnitude < 1e-8f) return true;
            }

            return false;
        }

        private static int Root(int[] parent, int t)
        {
            while (parent[t] != t) t = parent[t] = parent[parent[t]];
            return t;
        }

        private static long Key(int a, int b) => a < b ? ((long)a << 24) | (uint)b : ((long)b << 24) | (uint)a;
    }
}
