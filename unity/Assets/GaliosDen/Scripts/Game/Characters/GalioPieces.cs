using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Galio's loose stone in one renderer: chips knocked off by blows, grit
    /// shed from his shoulders, the blocks a slam lifts off the floor, the
    /// dust of a sweep, the sections of his chest arch that break away and
    /// orbit him in his last phase, the shoulder stones that fall when he is
    /// beaten and the rubble around them. Every piece is a small mesh copied
    /// into one shared vertex buffer at build time; each frame the pieces
    /// that move are re-posed on the CPU into a preallocated array and only the
    /// span of vertices that changed is uploaded, so the whole cloud is one
    /// draw call and allocates nothing after <see cref="Seal"/>. Positions are in the rig root's local space;
    /// the floor is y = 0.
    /// </summary>
    public sealed class GalioPieces
    {
        public enum Kind
        {
            Chip,
            Grit,
            Fragment,
            Rubble,
            Block,
            Dust,
        }

        private const int KindCount = 6;

        private enum Mode : byte
        {
            Off,
            Fly,
            Rest,
            Lift,
            Orbit,
        }

        private struct Piece
        {
            public int Start;
            public int Count;
            public Kind Kind;
            public Mode Mode;
            public Vector3 Position;
            public Vector3 Velocity;
            public Quaternion Rotation;
            public Vector3 Spin;
            public float Scale;
            public float Age;
            public float Life;
            public float Ground;
            public bool Pile;
            public int Bounces;
            public float Angle;
            public float Radius;
            public float Height;
            public float Speed;
            public float Tilt;
            public Vector3 From;
            public Quaternion FromRotation;
            public bool Face;
            public bool Dirty;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Vector3 Normal;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4, 1),
        };

        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontResetBoneBounds;

        private struct Range
        {
            public int First;
            public int Count;
            public int Next;
        }

        /// <summary>Gravity in model units: the game's 1.4 g over Galio's 1.9 scale.</summary>
        public const float Gravity = 7.2f;

        private readonly List<Vector3> _buildVertices = new List<Vector3>();
        private readonly List<Vector3> _buildNormals = new List<Vector3>();
        private readonly List<Color> _buildColors = new List<Color>();
        private readonly List<int> _buildTriangles = new List<int>();
        private readonly List<Piece> _buildPieces = new List<Piece>();
        private readonly Range[] _ranges = new Range[KindCount];

        private Vector3[] _base;
        private Vector3[] _baseNormals;
        private Vertex[] _stream;
        private Piece[] _pieces;
        private Mesh _mesh;
        private uint _seed = 2166136261u;

        /// <summary>Pieces currently out (flying, resting, orbiting).</summary>
        public int Active { get; private set; }

        public int Capacity => _pieces != null ? _pieces.Length : _buildPieces.Count;

        public Renderer Renderer { get; private set; }

        /// <summary>The centre the orbiting stones circle, in root space; the model moves it with the chest.</summary>
        public Vector3 OrbitCentre { get; set; }

        /// <summary>
        /// Adds <paramref name="count"/> pieces of one kind, each a copy of
        /// <paramref name="shape"/> sized by <paramref name="size"/> (with a
        /// little variation) in a colour picked from <paramref name="colors"/>.
        /// Call only before <see cref="Seal"/>.
        /// </summary>
        public void Add(Kind kind, Mesh shape, int count, Vector3 size, Color[] colors, float sizeJitter = 0.3f)
        {
            var range = _ranges[(int)kind];
            if (range.Count == 0) range.First = _buildPieces.Count;
            var vertices = shape.vertices;
            var normals = shape.normals;
            var triangles = shape.triangles;
            for (int n = 0; n < count; n++)
            {
                float jitter = 1f + (Next01() - 0.5f) * 2f * sizeJitter;
                var scale = new Vector3(size.x * (1f + (Next01() - 0.5f) * 0.3f), size.y * (1f + (Next01() - 0.5f) * 0.3f), size.z) * jitter;
                var color = colors[(int)(Next01() * colors.Length) % colors.Length];
                AddShape(kind, vertices, normals, triangles, Matrix4x4.Scale(scale), color);
            }

            range.Count += count;
            _ranges[(int)kind] = range;
        }

        /// <summary>
        /// Adds one piece with its own shape and pose baked in (a broken plate): call before <see cref="Seal"/>.
        /// A shape that brings its own colours keeps them, glow included; <paramref name="color"/> is for plain ones.
        /// </summary>
        public void AddShaped(Kind kind, Mesh shape, Matrix4x4 local, Color color)
        {
            var range = _ranges[(int)kind];
            if (range.Count == 0) range.First = _buildPieces.Count;
            AddShape(kind, shape.vertices, shape.normals, shape.triangles, local, color, shape.colors);
            range.Count++;
            _ranges[(int)kind] = range;
        }

        private void AddShape(Kind kind, Vector3[] vertices, Vector3[] normals, int[] triangles, Matrix4x4 local, Color color, Color[] own = null)
        {
            int start = _buildVertices.Count;
            var normalMatrix = local.inverse.transpose;
            bool flip = local.determinant < 0f;
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                float y = local.MultiplyPoint3x4(vertices[i]).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                _buildVertices.Add(local.MultiplyPoint3x4(vertices[i]));
                _buildNormals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                // Loose stone never glows: the baked toon material reads alpha as emission. Only a shape's own seams may.
                bool painted = own != null && own.Length == vertices.Length;
                var c = painted ? own[i] : color;
                float glow = painted ? c.a : 0f;
                // Dark at the foot and light at the head, so a big flat face reads as stone and not as a card.
                float up = high - low > 0.15f ? Mathf.InverseLerp(low, high, _buildVertices[_buildVertices.Count - 1].y) : 0.6f;
                float shade = Mathf.Lerp(0.62f, 1.12f, up) + 0.1f * _buildNormals[_buildNormals.Count - 1].y;
                if (glow > 0f) shade = 1f;
                _buildColors.Add(new Color(c.r * shade, c.g * shade, c.b * shade, glow));
            }

            for (int i = 0; i < triangles.Length; i += 3)
            {
                _buildTriangles.Add(start + triangles[i]);
                _buildTriangles.Add(start + triangles[flip ? i + 2 : i + 1]);
                _buildTriangles.Add(start + triangles[flip ? i + 1 : i + 2]);
            }

            _buildPieces.Add(new Piece { Start = start, Count = vertices.Length, Kind = kind, Rotation = Quaternion.identity, Dirty = true });
        }

        /// <summary>Builds the shared mesh and its renderer under <paramref name="parent"/>; every piece starts hidden.</summary>
        public Renderer Seal(Transform parent, Material material)
        {
            _pieces = _buildPieces.ToArray();
            _base = _buildVertices.ToArray();
            _baseNormals = _buildNormals.ToArray();
            _stream = new Vertex[_base.Length];
            for (int i = 0; i < _stream.Length; i++) _stream[i].Normal = Vector3.up;

            // Positions and normals in one stream, rewritten in spans; colours in a second that never changes.
            _mesh = new Mesh { name = "Galio pieces" };
            if (_base.Length > 65000) _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(_base.Length, Layout);
            _mesh.SetVertexBufferData(_stream, 0, 0, _stream.Length, 0, Quiet);
            _mesh.SetVertexBufferData(_buildColors, 0, 0, _buildColors.Count, 1, Quiet);
            _mesh.SetTriangles(_buildTriangles, 0, false);
            _mesh.bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(7f, 6f, 7f));
            _buildVertices.Clear();
            _buildNormals.Clear();
            _buildColors.Clear();
            _buildTriangles.Clear();
            _buildPieces.Clear();

            var go = new GameObject("Pieces");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            go.AddComponent<OwnedMesh>().Mesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Renderer = renderer;
            return renderer;
        }

        // ---------- Launching ----------

        /// <summary>Throws a piece of <paramref name="kind"/> from <paramref name="at"/>: it tumbles, bounces once or twice and fades after <paramref name="life"/> seconds on the floor.</summary>
        public void Throw(Kind kind, Vector3 at, Vector3 velocity, float life, float scale = 1f)
        {
            int i = Take(kind);
            if (i < 0) return;
            ref var p = ref _pieces[i];
            p.Mode = Mode.Fly;
            p.Position = at;
            p.Velocity = velocity;
            p.Rotation = Quaternion.Euler(Next01() * 360f, Next01() * 360f, Next01() * 360f);
            p.Spin = new Vector3(Signed() * 540f, Signed() * 540f, Signed() * 540f);
            p.Scale = scale;
            p.Age = 0f;
            p.Life = life;
            p.Ground = 0f;
            p.Pile = false;
            p.Face = false;
            p.Bounces = 0;
            p.Dirty = true;
        }

        /// <summary>
        /// A fragment, posed where it sat on the body, set flying: index into
        /// the fragments, in build order. It comes to rest with its centre at
        /// <paramref name="ground"/>; a <paramref name="life"/> of 0 keeps it there.
        /// </summary>
        public void Break(int fragment, Matrix4x4 pose, Vector3 velocity, float life, float ground = 0.04f)
        {
            var range = _ranges[(int)Kind.Fragment];
            if (fragment < 0 || fragment >= range.Count) return;
            ref var p = ref _pieces[range.First + fragment];
            if (p.Mode == Mode.Off) Active++;
            p.Mode = Mode.Fly;
            p.Position = pose.GetColumn(3);
            p.Rotation = pose.rotation;
            p.Velocity = velocity;
            p.Spin = new Vector3(Signed() * 240f, Signed() * 120f, Signed() * 240f);
            p.Scale = 1f;
            p.Age = 0f;
            p.Life = life;
            p.Ground = ground;
            p.Pile = false;
            p.Face = false;
            p.Bounces = 0;
            p.Dirty = true;
        }

        /// <summary>
        /// Sends a fragment, posed where it sat on the body, into a slow orbit
        /// round <see cref="OrbitCentre"/> at <paramref name="height"/> above
        /// it, its face turned outward. The ring is tipped by
        /// <paramref name="tilt"/>: that much higher in front of him (-Z) and
        /// lower behind. With <paramref name="lift"/> it eases off the body
        /// first; without, it is placed on the orbit at once.
        /// </summary>
        public void OrbitFragment(int fragment, Matrix4x4 pose, float angle, float radius, float height, float tilt, float speed, bool lift)
        {
            var range = _ranges[(int)Kind.Fragment];
            if (fragment < 0 || fragment >= range.Count) return;
            ref var p = ref _pieces[range.First + fragment];
            if (p.Mode == Mode.Off) Active++;
            p.Angle = angle;
            p.Radius = radius;
            p.Height = height;
            p.Tilt = tilt;
            p.Speed = speed;
            p.Face = true;
            p.Spin = Vector3.zero;
            p.Scale = 1f;
            p.Age = 0f;
            p.From = pose.GetColumn(3);
            p.FromRotation = pose.rotation;
            if (lift)
            {
                p.Mode = Mode.Lift;
                p.Position = p.From;
                p.Rotation = p.FromRotation;
            }
            else
            {
                p.Mode = Mode.Orbit;
                p.Scale = OrbitScale;
                p.Position = OrbitPoint(ref p);
                p.Rotation = Facing(ref p);
            }

            p.Dirty = true;
        }

        /// <summary>Drops a piece onto the growing pile around <paramref name="centre"/>: it lands on a mound and stays.</summary>
        public void Heap(Kind kind, Vector3 at, Vector3 velocity, Vector3 centre, float mound, float radius, float scale = 1f)
        {
            int i = Take(kind);
            if (i < 0) return;
            ref var p = ref _pieces[i];
            p.Mode = Mode.Fly;
            p.Position = at;
            p.Velocity = velocity;
            p.Rotation = Quaternion.Euler(Next01() * 360f, Next01() * 360f, Next01() * 360f);
            p.Spin = new Vector3(Signed() * 360f, Signed() * 360f, Signed() * 360f);
            p.Scale = scale;
            p.Age = 0f;
            p.Life = 0f;
            p.Pile = true;
            p.Face = false;
            p.Bounces = 0;
            // The landing height follows a mound: highest in the middle, the floor at its rim.
            var flat = new Vector2(at.x + velocity.x * 0.45f - centre.x, at.z + velocity.z * 0.45f - centre.z);
            float r = Mathf.Clamp01(flat.magnitude / radius);
            p.Ground = mound * (1f - r * r) + 0.04f * scale;
            p.From = centre;
            p.Dirty = true;
        }

        /// <summary>Sends every orbiting stone flying outward (a death, a reset).</summary>
        public void ScatterOrbit(float speed)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref var p = ref _pieces[i];
                if (p.Mode != Mode.Orbit && p.Mode != Mode.Lift) continue;
                var out2 = new Vector3(p.Position.x - OrbitCentre.x, 0, p.Position.z - OrbitCentre.z).normalized;
                p.Mode = Mode.Fly;
                p.Velocity = out2 * speed + Vector3.up * speed * 0.4f;
                p.Spin = new Vector3(Signed() * 200f, Signed() * 120f, Signed() * 200f);
                p.Face = false;
                p.Life = 1.2f;
                p.Ground = 0.04f;
                p.Pile = false;
                p.Bounces = 0;
                p.Age = 0f;
            }
        }

        /// <summary>Hides every piece at once.</summary>
        public void Clear()
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (_pieces[i].Mode == Mode.Off) continue;
                _pieces[i].Mode = Mode.Off;
                _pieces[i].Dirty = true;
            }

            Active = 0;
        }

        /// <summary>Stones currently circling.</summary>
        public int Orbiting
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _pieces.Length; i++)
                {
                    if (_pieces[i].Mode == Mode.Orbit || _pieces[i].Mode == Mode.Lift) n++;
                }

                return n;
            }
        }

        /// <summary>Pieces of <paramref name="kind"/> out now.</summary>
        public int Out(Kind kind)
        {
            var range = _ranges[(int)kind];
            if (_pieces == null) return 0;
            int n = 0;
            for (int i = range.First; i < range.First + range.Count; i++)
            {
                if (_pieces[i].Mode != Mode.Off) n++;
            }

            return n;
        }

        /// <summary>Fragments built (arch sections, then shoulder stones).</summary>
        public int Fragments => _ranges[(int)Kind.Fragment].Count;

        /// <summary>Where fragment <paramref name="fragment"/> is now, in root space; false while it is still on the body.</summary>
        public bool FragmentOut(int fragment, out Vector3 position)
        {
            var range = _ranges[(int)Kind.Fragment];
            position = Vector3.zero;
            if (_pieces == null || fragment < 0 || fragment >= range.Count) return false;
            var p = _pieces[range.First + fragment];
            position = p.Position;
            return p.Mode != Mode.Off;
        }

        private int Take(Kind kind)
        {
            var range = _ranges[(int)kind];
            if (range.Count == 0 || _pieces == null) return -1;
            // Prefer a free piece; when all are out, reuse the oldest in turn.
            for (int n = 0; n < range.Count; n++)
            {
                int i = range.First + (range.Next + n) % range.Count;
                if (_pieces[i].Mode != Mode.Off) continue;
                range.Next = (i - range.First + 1) % range.Count;
                _ranges[(int)kind] = range;
                Active++;
                return i;
            }

            int reuse = range.First + range.Next;
            range.Next = (range.Next + 1) % range.Count;
            _ranges[(int)kind] = range;
            return reuse;
        }

        // ---------- Frame ----------

        /// <summary>Moves every live piece and uploads the cloud if anything changed. Allocates nothing.</summary>
        public void Tick(float dt)
        {
            if (_pieces == null) return;
            int lo = int.MaxValue;
            int hi = 0;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref var p = ref _pieces[i];
                if (p.Mode != Mode.Off && dt > 0f) Step(ref p, dt);
                if (!p.Dirty) continue;
                Write(ref p);
                p.Dirty = false;
                if (p.Start < lo) lo = p.Start;
                if (p.Start + p.Count > hi) hi = p.Start + p.Count;
            }

            // Only the span that changed goes up: in the last phase that is just the orbiting arch.
            if (hi > lo) _mesh.SetVertexBufferData(_stream, lo, lo, hi - lo, 0, Quiet);
        }

        private void Step(ref Piece p, float dt)
        {
            p.Age += dt;
            switch (p.Mode)
            {
                case Mode.Fly:
                {
                    p.Velocity.y -= Gravity * dt;
                    p.Position += p.Velocity * dt;
                    p.Rotation = Normalised(p.Rotation * Quaternion.Euler(p.Spin * dt));
                    if (p.Position.y <= p.Ground && p.Velocity.y < 0f)
                    {
                        p.Position.y = p.Ground;
                        if (p.Pile || p.Bounces >= 1 || p.Velocity.y > -1.2f)
                        {
                            p.Mode = Mode.Rest;
                            p.Age = 0f;
                        }
                        else
                        {
                            p.Velocity = new Vector3(p.Velocity.x * 0.45f, -p.Velocity.y * 0.3f, p.Velocity.z * 0.45f);
                            p.Spin *= 0.5f;
                            p.Bounces++;
                        }
                    }

                    p.Dirty = true;
                    break;
                }

                case Mode.Rest:
                    if (p.Life > 0f && p.Age > p.Life)
                    {
                        p.Scale = Mathf.MoveTowards(p.Scale, 0f, dt * 2.5f);
                        p.Position.y -= dt * 0.05f;
                        p.Dirty = true;
                        if (p.Scale <= 0f)
                        {
                            p.Mode = Mode.Off;
                            Active--;
                        }
                    }

                    break;
                case Mode.Lift:
                {
                    float k = Mathf.Clamp01(p.Age / 1.4f);
                    float e = k * k * (3f - 2f * k);
                    p.Angle += p.Speed * dt * e;
                    var target = OrbitPoint(ref p);
                    // It bursts outward from where it sat before swinging round, so it never passes through him.
                    var away = new Vector3(p.From.x - OrbitCentre.x, 0f, p.From.z - OrbitCentre.z).normalized;
                    p.Position = Vector3.Lerp(p.From, target, e) + away * (Mathf.Sin(k * Mathf.PI) * 0.55f);
                    p.Rotation = p.Face
                        ? Quaternion.Slerp(p.FromRotation, Facing(ref p), e)
                        : Normalised(p.Rotation * Quaternion.Euler(p.Spin * dt));
                    p.Scale = Mathf.Lerp(1f, OrbitScale, k);
                    if (k >= 1f) p.Mode = Mode.Orbit;
                    p.Dirty = true;
                    break;
                }

                case Mode.Orbit:
                    p.Angle += p.Speed * dt;
                    p.Position = OrbitPoint(ref p);
                    p.Rotation = p.Face ? Facing(ref p) : Normalised(p.Rotation * Quaternion.Euler(p.Spin * dt));
                    p.Dirty = true;
                    break;
            }
        }

        /// <summary>The orbit is flat in front of him: a section passes close to his chest, never as a wall before the camera.</summary>
        private const float FrontReach = 0.45f;

        /// <summary>The arch sections close up a little once they leave the body.</summary>
        private const float OrbitScale = 0.8f;

        private Vector3 OrbitPoint(ref Piece p)
        {
            float bob = Mathf.Sin(p.Age * 1.3f + p.Radius * 9f) * 0.04f;
            float sin = Mathf.Sin(p.Angle);
            return OrbitCentre + new Vector3(Mathf.Cos(p.Angle) * p.Radius, p.Height - p.Tilt * sin + bob, sin * p.Radius * (sin < 0f ? FrontReach : 0.8f));
        }

        /// <summary>An orbiting arch section keeps its carved face turned outward, rocking a little as it goes.</summary>
        private static Quaternion Facing(ref Piece p)
        {
            var outward = new Vector3(Mathf.Cos(p.Angle), 0f, Mathf.Sin(p.Angle) * 0.8f);
            float rock = Mathf.Sin(p.Age * 1.7f + p.Height * 5f) * 8f;
            return Quaternion.LookRotation(-outward, Vector3.up) * Quaternion.Euler(0f, 0f, rock);
        }

        /// <summary>Spin integrated every frame drifts off unit length; this keeps the rotation valid without allocating.</summary>
        private static Quaternion Normalised(Quaternion q)
        {
            float n = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (n < 1e-6f) return Quaternion.identity;
            float inv = 1f / n;
            return new Quaternion(q.x * inv, q.y * inv, q.z * inv, q.w * inv);
        }

        private void Write(ref Piece p)
        {
            int end = p.Start + p.Count;
            if (p.Mode == Mode.Off || p.Scale <= 0.001f)
            {
                for (int v = p.Start; v < end; v++) _stream[v].Position = Vector3.zero;
                return;
            }

            var m = Matrix4x4.TRS(p.Position, p.Rotation, new Vector3(p.Scale, p.Scale, p.Scale));
            for (int v = p.Start; v < end; v++)
            {
                _stream[v].Position = m.MultiplyPoint3x4(_base[v]);
                _stream[v].Normal = p.Rotation * _baseNormals[v];
            }
        }

        // ---------- Randomness (no System.Random, no allocation) ----------

        public float Next01()
        {
            _seed ^= _seed << 13;
            _seed ^= _seed >> 17;
            _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / 16777216f;
        }

        public float Signed() => Next01() * 2f - 1f;
    }
}
