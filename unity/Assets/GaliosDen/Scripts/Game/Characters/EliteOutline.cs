using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Marks any enemy rig as an elite: a gold outline round its silhouette
    /// and a soft gold glow behind and under it. The outline is an inverted
    /// hull: each moving part's meshes are merged once, pushed out along
    /// welded normals and drawn back-faces-only in flat gold with the stock
    /// unlit shader (the winding is reversed, so plain back-face culling does
    /// the work and the Built-in WebGL path needs no new shader). One hull per
    /// moving part, one shared material whose colour breathes, and two glow
    /// quads: a dozen cheap draws on the one elite on screen, nothing allocated
    /// per frame. The hulls are not in the rig's flash list, so a hit whitens
    /// the body while the gold edge stays.
    /// </summary>
    public sealed class EliteOutline : MonoBehaviour
    {
        public const string HullName = "EliteHull";
        public const string AuraName = "EliteAura";

        /// <summary>Outline width in metres at a person-sized enemy.</summary>
        public const float DefaultWidth = 0.028f;

        public static readonly Color Gold = new Color(1f, 0.78f, 0.22f, 1f);
        public static readonly Color PaleGold = new Color(1f, 0.93f, 0.62f, 1f);

        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<Renderer> _hulls = new List<Renderer>();
        private Material _material;
        private MaterialPropertyBlock _block;
        private Transform _aura;
        private Renderer _auraRenderer;
        private Renderer _floorRenderer;
        private float _time;

        /// <summary>The camera the glow turns to; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>Outline meshes made, one per moving part.</summary>
        public int HullCount => _hulls.Count;

        /// <summary>
        /// Outlines <paramref name="rig"/> in gold. Works on any rig: shape-built
        /// enemies, baked enemies and hero-built shades. Calling it twice returns
        /// the first outline.
        /// </summary>
        public static EliteOutline Apply(CharacterRig rig, GameArt art, float width = DefaultWidth)
        {
            if (rig == null || art == null) return null;
            var existing = rig.GetComponent<EliteOutline>();
            if (existing != null) return existing;
            var outline = rig.gameObject.AddComponent<EliteOutline>();
            outline.Build(rig, art, width);
            return outline;
        }

        private void Build(CharacterRig rig, GameArt art, float width)
        {
            _block = new MaterialPropertyBlock();
            _material = new Material(art.unlit) { name = "EliteGold" };
            _material.SetColor(ColorId, Gold);

            // Every toon mesh rides some pivot; a hull per pivot moves with it.
            var groups = new Dictionary<Transform, List<MeshFilter>>();
            var order = new List<Transform>();
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                var material = renderer.sharedMaterial;
                if (material != art.toon && material != art.toonBaked) continue;
                var owner = filter.transform.parent != null ? filter.transform.parent : filter.transform;
                if (!groups.TryGetValue(owner, out var list))
                {
                    list = new List<MeshFilter>();
                    groups[owner] = list;
                    order.Add(owner);
                }

                list.Add(filter);
            }

            // Bosses and giants get a slightly bolder line so it reads at their size.
            float scale = Mathf.Abs(rig.transform.lossyScale.x);
            float worldWidth = width * Mathf.Sqrt(Mathf.Max(0.5f, scale));
            foreach (var owner in order) _hulls.Add(Hull(owner, groups[owner], worldWidth));

            var focus = rig.focus != null ? rig.focus : rig.transform;
            _auraRenderer = Quad(rig.transform, AuraName, art.glowAdditive);
            _aura = _auraRenderer.transform;
            _aura.position = focus.position + rig.transform.forward * 0.1f;
            _aura.localScale = Vector3.one * 2.5f;
            _floorRenderer = Quad(rig.transform, AuraName, art.glowAdditive);
            var floor = _floorRenderer.transform;
            floor.localPosition = new Vector3(0, 0.03f, 0);
            floor.localEulerAngles = new Vector3(90, 0, 0);
            floor.localScale = Vector3.one * 2.1f;
            Tick(0.0001f);
        }

        /// <summary>Merges a pivot's meshes in its own space, pushes them out along welded normals, reverses the winding.</summary>
        private Renderer Hull(Transform owner, List<MeshFilter> filters, float worldWidth)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var toOwner = owner.worldToLocalMatrix;
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                var matrix = toOwner * filter.transform.localToWorldMatrix;
                var normalMatrix = matrix.inverse.transpose;
                bool mirrored = matrix.determinant < 0f;
                int start = vertices.Count;
                var source = mesh.vertices;
                var sourceNormals = mesh.normals;
                bool hasNormals = sourceNormals != null && sourceNormals.Length == source.Length;
                for (int i = 0; i < source.Length; i++)
                {
                    vertices.Add(matrix.MultiplyPoint3x4(source[i]));
                    normals.Add(hasNormals ? normalMatrix.MultiplyVector(sourceNormals[i]).normalized : Vector3.up);
                }

                var tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    // Reversed so the hull's outer faces are culled and only its far side draws.
                    triangles.Add(start + tris[i]);
                    triangles.Add(start + tris[mirrored ? i + 1 : i + 2]);
                    triangles.Add(start + tris[mirrored ? i + 2 : i + 1]);
                }
            }

            // Weld normals by position, so hard-edged boxes and slabs push out without cracking at the corners.
            var welded = new Dictionary<Vector3Int, Vector3>();
            const float cell = 500f;
            for (int i = 0; i < vertices.Count; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * cell);
                welded.TryGetValue(key, out var sum);
                welded[key] = sum + normals[i];
            }

            var lossy = owner.lossyScale;
            float ownerScale = Mathf.Max(0.0001f, (Mathf.Abs(lossy.x) + Mathf.Abs(lossy.y) + Mathf.Abs(lossy.z)) / 3f);
            float push = worldWidth / ownerScale;
            for (int i = 0; i < vertices.Count; i++)
            {
                var dir = welded[Vector3Int.RoundToInt(vertices[i] * cell)];
                if (dir.sqrMagnitude < 1e-8f) dir = normals[i];
                vertices[i] += dir.normalized * push;
            }

            var hull = new Mesh { name = owner.name + " (elite hull)" };
            if (vertices.Count > 65000) hull.indexFormat = IndexFormat.UInt32;
            hull.SetVertices(vertices);
            hull.SetTriangles(triangles, 0);
            hull.RecalculateBounds();
            hull.UploadMeshData(true);

            var go = new GameObject(HullName);
            go.transform.SetParent(owner, false);
            go.AddComponent<MeshFilter>().sharedMesh = hull;
            go.AddComponent<OwnedMesh>().Mesh = hull;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            Quiet(renderer);
            return renderer;
        }

        private static Renderer Quad(Transform parent, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Quiet(renderer);
            return renderer;
        }

        private static void Quiet(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>Breathes the gold and turns the glow to the camera. Allocates nothing; the gallery steps it by hand.</summary>
        public void Tick(float dt)
        {
            if (_material == null) return;
            _time += dt;
            float wave = Mathf.Sin(_time * 2.4f) * 0.5f + 0.5f;
            _material.SetColor(ColorId, Color.Lerp(Gold, PaleGold, wave * 0.6f));

            if (_aura != null)
            {
                var viewer = Viewer != null ? Viewer : Camera.main;
                if (viewer != null) _aura.rotation = viewer.transform.rotation;
                _auraRenderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, new Color(1f, 0.74f, 0.25f, 0.2f + wave * 0.08f));
                _auraRenderer.SetPropertyBlock(_block);
            }

            if (_floorRenderer != null)
            {
                _floorRenderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, new Color(1f, 0.72f, 0.2f, 0.32f + wave * 0.1f));
                _floorRenderer.SetPropertyBlock(_block);
            }
        }

        private void OnDestroy()
        {
            if (_material == null) return;
            if (Application.isPlaying) Destroy(_material);
            else DestroyImmediate(_material);
        }
    }
}
