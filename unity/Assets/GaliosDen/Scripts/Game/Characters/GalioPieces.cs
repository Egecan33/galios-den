using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Galio's loose stone in one renderer: chips knocked off by blows, grit
    /// shed from his shoulders, the debris that orbits him when he is angry,
    /// the armour plates that break away in his last phase and the rubble he
    /// crumbles into. Every piece is a small mesh copied into one shared
    /// vertex buffer at build time; each frame the pieces that move are
    /// re-posed on the CPU into preallocated arrays and uploaded together, so
    /// the whole cloud is one draw call and allocates nothing after
    /// <see cref="Seal"/>. Positions are in the rig root's local space; the
    /// floor is y = 0.
    /// </summary>
    public sealed class GalioPieces
    {
        public enum Kind
        {
            Chip,
            Grit,
            Orbit,
            Fragment,
            Rubble,
        }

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
            public Vector3 From;
            public bool Dirty;
        }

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
        private readonly Range[] _ranges = new Range[5];

        private Vector3[] _base;
        private Vector3[] _baseNormals;
        private Vector3[] _vertices;
        private Vector3[] _normals;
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

        /// <summary>Adds one piece with its own shape and pose baked in (a broken plate): call before <see cref="Seal"/>.</summary>
        public void AddShaped(Kind kind, Mesh shape, Matrix4x4 local, Color color)
        {
            var range = _ranges[(int)kind];
            if (range.Count == 0) range.First = _buildPieces.Count;
            AddShape(kind, shape.vertices, shape.normals, shape.triangles, local, color);
            range.Count++;
            _ranges[(int)kind] = range;
        }

        private void AddShape(Kind kind, Vector3[] vertices, Vector3[] normals, int[] triangles, Matrix4x4 local, Color color)
        {
            int start = _buildVertices.Count;
            var normalMatrix = local.inverse.transpose;
            bool flip = local.determinant < 0f;
            for (int i = 0; i < vertices.Length; i++)
            {
                _buildVertices.Add(local.MultiplyPoint3x4(vertices[i]));
                _buildNormals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                // Loose stone never glows: the baked toon material reads alpha as emission.
                _buildColors.Add(new Color(color.r, color.g, color.b, 0f));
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
            _vertices = new Vector3[_base.Length];
            _normals = new Vector3[_base.Length];
            for (int i = 0; i < _normals.Length; i++) _normals[i] = Vector3.up;

            _mesh = new Mesh { name = "Galio pieces" };
            if (_base.Length > 65000) _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetColors(_buildColors);
            _mesh.SetTriangles(_buildTriangles, 0);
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
            p.Bounces = 0;
            p.Dirty = true;
        }

        /// <summary>A plate fragment, posed where it sat on the body, set flying: index into the fragments, in build order.</summary>
        public void Break(int fragment, Matrix4x4 pose, Vector3 velocity, float life)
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
            p.Ground = 0.04f;
            p.Pile = false;
            p.Bounces = 0;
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
            p.Bounces = 0;
            // The landing height follows a mound: highest in the middle, the floor at its rim.
            var flat = new Vector2(at.x + velocity.x * 0.45f - centre.x, at.z + velocity.z * 0.45f - centre.z);
            float r = Mathf.Clamp01(flat.magnitude / radius);
            p.Ground = mound * (1f - r * r) + 0.04f * scale;
            p.From = centre;
            p.Dirty = true;
        }

        /// <summary>Lifts a stone off the floor at <paramref name="radius"/> into a slow orbit round <see cref="OrbitCentre"/>.</summary>
        public void Orbit(float angle, float radius, float height, float speed)
        {
            int i = Take(Kind.Orbit);
            if (i < 0) return;
            ref var p = ref _pieces[i];
            p.Mode = Mode.Lift;
            p.Angle = angle;
            p.Radius = radius;
            p.Height = height;
            p.Speed = speed;
            p.Position = OrbitCentre + new Vector3(Mathf.Cos(angle) * radius, -OrbitCentre.y + 0.05f, Mathf.Sin(angle) * radius);
            p.From = p.Position;
            p.Rotation = Quaternion.Euler(Next01() * 360f, Next01() * 360f, Next01() * 360f);
            p.Spin = new Vector3(Signed() * 40f, Signed() * 60f, Signed() * 40f);
            p.Scale = 1f;
            p.Age = 0f;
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
                p.Life = 1.2f;
                p.Ground = 0f;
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
            bool changed = false;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref var p = ref _pieces[i];
                if (p.Mode != Mode.Off && dt > 0f) Step(ref p, dt);
                if (!p.Dirty) continue;
                Write(ref p);
                p.Dirty = false;
                changed = true;
            }

            if (!changed) return;
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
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
                    p.Position = Vector3.Lerp(p.From, target, e);
                    p.Rotation = Normalised(p.Rotation * Quaternion.Euler(p.Spin * dt));
                    if (k >= 1f) p.Mode = Mode.Orbit;
                    p.Dirty = true;
                    break;
                }

                case Mode.Orbit:
                    p.Angle += p.Speed * dt;
                    p.Position = OrbitPoint(ref p);
                    p.Rotation = Normalised(p.Rotation * Quaternion.Euler(p.Spin * dt));
                    p.Dirty = true;
                    break;
            }
        }

        private Vector3 OrbitPoint(ref Piece p)
        {
            float bob = Mathf.Sin(p.Age * 1.3f + p.Radius * 9f) * 0.06f;
            return OrbitCentre + new Vector3(Mathf.Cos(p.Angle) * p.Radius, p.Height + bob, Mathf.Sin(p.Angle) * p.Radius * 0.8f);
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
                for (int v = p.Start; v < end; v++) _vertices[v] = Vector3.zero;
                return;
            }

            var m = Matrix4x4.TRS(p.Position, p.Rotation, new Vector3(p.Scale, p.Scale, p.Scale));
            for (int v = p.Start; v < end; v++)
            {
                _vertices[v] = m.MultiplyPoint3x4(_base[v]);
                _normals[v] = p.Rotation * _baseNormals[v];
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
