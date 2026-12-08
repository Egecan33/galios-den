using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Galio's light in one additive renderer: soft camera-facing discs for
    /// his eyes, the lantern in his mouth, the core behind his chest gate, the
    /// runes in his cracks, the candles on his shoulder, rising embers and the
    /// light he gathers before a Charge. The model sets each slot's centre,
    /// size and colour every frame (alpha is strength); <see cref="Commit"/>
    /// turns them into quads facing the camera and uploads them. Allocates
    /// nothing after construction.
    /// </summary>
    public sealed class GalioSprites
    {
        private readonly Vector3[] _centres;
        private readonly Vector2[] _sizes;
        private readonly Color[] _colors;
        private readonly float[] _spins;
        private readonly Vector3[] _vertices;
        private readonly Color[] _vertexColors;
        private readonly Mesh _mesh;

        public GalioSprites(Transform parent, Material additive, int slots)
        {
            Count = slots;
            _centres = new Vector3[slots];
            _sizes = new Vector2[slots];
            _colors = new Color[slots];
            _spins = new float[slots];
            _vertices = new Vector3[slots * 4];
            _vertexColors = new Color[slots * 4];
            var uvs = new Vector2[slots * 4];
            var triangles = new int[slots * 6];
            for (int i = 0; i < slots; i++)
            {
                uvs[i * 4] = new Vector2(0, 0);
                uvs[i * 4 + 1] = new Vector2(0, 1);
                uvs[i * 4 + 2] = new Vector2(1, 1);
                uvs[i * 4 + 3] = new Vector2(1, 0);
                triangles[i * 6] = i * 4;
                triangles[i * 6 + 1] = i * 4 + 1;
                triangles[i * 6 + 2] = i * 4 + 2;
                triangles[i * 6 + 3] = i * 4;
                triangles[i * 6 + 4] = i * 4 + 2;
                triangles[i * 6 + 5] = i * 4 + 3;
            }

            _mesh = new Mesh { name = "Galio light" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.colors = _vertexColors;
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(new Vector3(0, 1.3f, 0), new Vector3(7f, 6f, 7f));

            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            go.AddComponent<OwnedMesh>().Mesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = additive;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Renderer = renderer;
        }

        public int Count { get; }

        public Renderer Renderer { get; }

        /// <summary>Places slot <paramref name="i"/>: centre in root space, width and height in model units, colour with strength in alpha.</summary>
        public void Set(int i, Vector3 centre, float width, float height, Color color, float spin = 0f)
        {
            _centres[i] = centre;
            _sizes[i] = new Vector2(width, height);
            _colors[i] = color;
            _spins[i] = spin;
        }

        public void Set(int i, Vector3 centre, float size, Color color) => Set(i, centre, size, size, color);

        public void Hide(int i) => _colors[i] = Color.clear;

        public bool Visible(int i) => _colors[i].a > 0.001f;

        /// <summary>Builds the quads facing the camera, whose right and up are given in root space, and uploads them.</summary>
        public void Commit(Vector3 right, Vector3 up)
        {
            for (int i = 0; i < Count; i++)
            {
                int v = i * 4;
                var color = _colors[i];
                if (color.a <= 0.001f)
                {
                    _vertices[v] = _vertices[v + 1] = _vertices[v + 2] = _vertices[v + 3] = Vector3.zero;
                    continue;
                }

                var r = right;
                var u = up;
                if (_spins[i] != 0f)
                {
                    float c = Mathf.Cos(_spins[i]);
                    float s = Mathf.Sin(_spins[i]);
                    r = right * c + up * s;
                    u = up * c - right * s;
                }

                var x = r * (_sizes[i].x * 0.5f);
                var y = u * (_sizes[i].y * 0.5f);
                var p = _centres[i];
                _vertices[v] = p - x - y;
                _vertices[v + 1] = p - x + y;
                _vertices[v + 2] = p + x + y;
                _vertices[v + 3] = p + x - y;
                _vertexColors[v] = _vertexColors[v + 1] = _vertexColors[v + 2] = _vertexColors[v + 3] = color;
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_vertexColors);
        }
    }
}
