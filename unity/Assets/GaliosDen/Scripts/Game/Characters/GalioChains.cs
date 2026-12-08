using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The two thick chain links hanging from each of Galio's wrist cuffs, in
    /// one renderer. Each link has its own pivot: the first hangs from the
    /// cuff, the second from the first, turned a quarter, and both swing as a
    /// small two-point pendulum that lags behind the fist. The links are
    /// re-posed on the CPU into preallocated arrays and uploaded only when
    /// one has moved enough to see, so an idle Galio costs almost nothing.
    /// Positions are in the rig root's local space. Allocates nothing after
    /// construction.
    /// </summary>
    public sealed class GalioChains
    {
        private const int LinksPerCuff = 2;
        private const float Damping = 0.9f;
        private const float MoveEpsilon = 0.0015f;

        private readonly Transform _root;
        private readonly Transform[] _anchors;
        private readonly float _link;
        private readonly Vector3[] _base;
        private readonly Vector3[] _baseNormals;
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        private readonly int _linkVertices;
        private readonly Vector3[] _points;
        private readonly Vector3[] _previous;
        private readonly Vector3[] _written;
        private readonly Quaternion[] _turns;
        private readonly Mesh _mesh;
        private bool _started;

        /// <param name="anchors">One pivot per cuff, under the forearm: the links hang from it.</param>
        /// <param name="link">Outer height of one link, in model units.</param>
        public GalioChains(Transform root, Material material, Transform[] anchors, float link, Color iron, Color rust)
        {
            _root = root;
            _anchors = anchors;
            _link = link;
            var shape = LinkMesh();
            var v = shape.vertices;
            var n = shape.normals;
            var t = shape.triangles;
            _linkVertices = v.Length;
            int links = anchors.Length * LinksPerCuff;
            _base = new Vector3[_linkVertices * links];
            _baseNormals = new Vector3[_base.Length];
            _vertices = new Vector3[_base.Length];
            _normals = new Vector3[_base.Length];
            var colors = new Color[_base.Length];
            var triangles = new int[t.Length * links];
            for (int l = 0; l < links; l++)
            {
                // The lower link of each pair has rusted through.
                var color = l % LinksPerCuff == 1 ? Color.Lerp(iron, rust, 0.55f) : iron;
                color.a = 0f;
                for (int i = 0; i < _linkVertices; i++)
                {
                    _base[l * _linkVertices + i] = v[i] * link;
                    _baseNormals[l * _linkVertices + i] = n[i];
                    colors[l * _linkVertices + i] = color;
                }

                for (int i = 0; i < t.Length; i++) triangles[l * t.Length + i] = t[i] + l * _linkVertices;
            }

            _points = new Vector3[links];
            _previous = new Vector3[links];
            _written = new Vector3[links * 2];
            _turns = new Quaternion[links];

            _mesh = new Mesh { name = "Galio chains" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.colors = colors;
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(new Vector3(0, 1f, 0), new Vector3(5f, 4f, 5f));

            var go = new GameObject("Chains");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            go.AddComponent<OwnedMesh>().Mesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Renderer = renderer;
        }

        public Renderer Renderer { get; }

        /// <summary>Centre of link <paramref name="i"/> (cuff by cuff, upper link first) in root space.</summary>
        public Vector3 Link(int i) => _points[i];

        public int Count => _points.Length;

        /// <summary>Swings the links after the fists have been posed and uploads them if they moved.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            dt = Mathf.Min(dt, 1f / 30f);
            var gravity = Vector3.down * (GalioPieces.Gravity * dt * dt);
            bool moved = !_started;
            for (int c = 0; c < _anchors.Length; c++)
            {
                var anchor = _root.InverseTransformPoint(_anchors[c].position);
                var forward = _root.InverseTransformDirection(_anchors[c].forward);
                var above = anchor;
                for (int l = 0; l < LinksPerCuff; l++)
                {
                    int i = c * LinksPerCuff + l;
                    // The first link's centre hangs a little under the cuff's lug; the second threads through it.
                    float reach = l == 0 ? _link * 0.38f : _link * 0.6f;
                    if (!_started)
                    {
                        _points[i] = above + Vector3.down * reach;
                        _previous[i] = _points[i];
                    }

                    // Verlet: carry on moving, fall, then keep the link at its reach from the one above.
                    var p = _points[i];
                    var next = p + (p - _previous[i]) * Damping + gravity;
                    var hang = next - above;
                    float length = hang.magnitude;
                    next = length > 1e-5f ? above + hang * (reach / length) : above + Vector3.down * reach;
                    _previous[i] = p;
                    _points[i] = next;

                    // The upper link hangs in the cuff's plane, the lower one a quarter turn from it.
                    var up = (above - next) / reach;
                    var face = l == 0 ? forward : Vector3.Cross(up, forward);
                    if (Vector3.ProjectOnPlane(face, up).sqrMagnitude < 1e-6f) face = Vector3.forward;
                    var turn = Quaternion.LookRotation(face, up);
                    var faceAt = turn * Vector3.forward * 0.1f;
                    if ((next - _written[i * 2]).sqrMagnitude > MoveEpsilon * MoveEpsilon || (faceAt - _written[i * 2 + 1]).sqrMagnitude > MoveEpsilon * MoveEpsilon)
                    {
                        moved = true;
                    }

                    _turns[i] = turn;
                    above = next;
                }
            }

            _started = true;
            if (!moved) return;
            for (int i = 0; i < _points.Length; i++)
            {
                var m = Matrix4x4.TRS(_points[i], _turns[i], Vector3.one);
                int start = i * _linkVertices;
                for (int v = 0; v < _linkVertices; v++)
                {
                    _vertices[start + v] = m.MultiplyPoint3x4(_base[start + v]);
                    _normals[start + v] = _turns[i] * _baseNormals[start + v];
                }

                _written[i * 2] = _points[i];
                _written[i * 2 + 1] = _turns[i] * Vector3.forward * 0.1f;
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
        }

        /// <summary>
        /// A thick oval link in the XY plane, one unit tall (its long axis on Y)
        /// and about 0.7 wide, the bar a fifth of its height: eight segments
        /// round, six round the bar, flat-shaded enough to read as forged.
        /// </summary>
        private static Mesh _linkMesh;

        private static Mesh LinkMesh()
        {
            if (_linkMesh != null) return _linkMesh;
            const int major = 10;
            const int minor = 6;
            const float bar = 0.11f;
            var vertices = new Vector3[(major + 1) * (minor + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[major * minor * 6];
            for (int i = 0; i <= major; i++)
            {
                float u = i * Mathf.PI * 2f / major;
                var dir = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                var centre = new Vector3(dir.x * (0.35f - bar), dir.y * (0.5f - bar), 0f);
                for (int j = 0; j <= minor; j++)
                {
                    float w = j * Mathf.PI * 2f / minor;
                    var normal = dir * Mathf.Cos(w) + Vector3.forward * Mathf.Sin(w);
                    vertices[i * (minor + 1) + j] = centre + normal * bar;
                    normals[i * (minor + 1) + j] = normal;
                }
            }

            int k = 0;
            for (int i = 0; i < major; i++)
            {
                for (int j = 0; j < minor; j++)
                {
                    int a = i * (minor + 1) + j;
                    int b = a + minor + 1;
                    triangles[k++] = a;
                    triangles[k++] = b;
                    triangles[k++] = a + 1;
                    triangles[k++] = b;
                    triangles[k++] = b + 1;
                    triangles[k++] = a + 1;
                }
            }

            _linkMesh = new Mesh { name = "GD_GalioLink" };
            _linkMesh.vertices = vertices;
            _linkMesh.normals = normals;
            _linkMesh.triangles = triangles;
            return _linkMesh;
        }
    }
}
