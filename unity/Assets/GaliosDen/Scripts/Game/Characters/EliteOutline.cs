using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Marks any enemy rig as an elite: one continuous gold contour round its
    /// silhouette and a soft gold glow behind and under it. Each moving part's
    /// meshes are merged once into a hull with welded normals. On the elite
    /// outline shader (in Resources, so WebGL builds carry it) the hull draws
    /// twice: a mask marks the elite's own pixels in the stencil, then the
    /// hull's far side is pushed out in screen space and drawn flat gold
    /// outside the mask. The line is the same width at any distance (2.5 px
    /// on a 360 px tall view, scaling with the view), ignores scene lights and
    /// fog, and never draws inside the body, so overlapping parts make no
    /// inner lines; its depth is pulled a little towards the camera so it
    /// wraps feet planted on the floor. Where that shader cannot run, the hull falls back
    /// to a world-width inverted hull on the stock unlit material. One hull
    /// per moving part and two glow quads, nothing allocated per frame. The
    /// hulls are not in the rig's flash list, so a hit whitens the body while
    /// the gold edge stays.
    /// </summary>
    public sealed class EliteOutline : MonoBehaviour
    {
        public const string HullName = "EliteHull";
        public const string AuraName = "EliteAura";

        /// <summary>
        /// The default width. The screen-space line reads it as 2 px on a
        /// 360 px tall view (a width of twice this is 4 px); the fallback hull
        /// reads it as metres at a person-sized enemy.
        /// </summary>
        public const float DefaultWidth = 0.028f;

        /// <summary>Line width at <see cref="DefaultWidth"/>, in pixels of a view this many pixels tall.</summary>
        public const float ReferencePixels = 2.5f;

        /// <summary>How far the line's depth comes towards the camera, in metres at a person-sized enemy.</summary>
        public const float DepthPull = 0.45f;
        public const float ReferenceHeight = 360f;

        /// <summary>The elite gold, #FFBF35.</summary>
        public static readonly Color Gold = new Color(1f, 0.749f, 0.208f, 1f);
        public static readonly Color PaleGold = new Color(1f, 0.93f, 0.62f, 1f);

        private const string ShaderResource = "GaliosDenEliteOutline";
        private const int MaskQueue = 2001;
        private const int LineQueue = 2002;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static Shader _shader;
        private static bool _shaderLooked;

        private readonly List<Renderer> _hulls = new List<Renderer>();
        private Material _material;
        private Material _mask;
        private bool _screenSpace;
        private MaterialPropertyBlock _block;
        private Transform _aura;
        private Renderer _auraRenderer;
        private Renderer _floorRenderer;
        private float _time;

        /// <summary>The camera the glow turns to; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>Outline meshes made, one per moving part.</summary>
        public int HullCount => _hulls.Count;

        /// <summary>True when the line is the screen-space contour; false on the inverted-hull fallback.</summary>
        public bool ScreenSpace => _screenSpace;

        /// <summary>The gold line's material (shared by every hull of this elite).</summary>
        public Material LineMaterial => _material;

        /// <summary>The elite outline shader, or null where it is missing or cannot run.</summary>
        public static Shader OutlineShader
        {
            get
            {
                if (_shaderLooked) return _shader;
                _shaderLooked = true;
                var shader = Resources.Load<Shader>(ShaderResource);
                _shader = shader != null && shader.isSupported ? shader : null;
                return _shader;
            }
        }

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
            var shader = OutlineShader;
            _screenSpace = shader != null;
            if (_screenSpace)
            {
                // Mask: every pixel of the body, into the stencil only, before any line draws.
                _mask = new Material(shader) { name = "EliteMask", renderQueue = MaskQueue };
                _mask.SetFloat("_Width", 0f);
                _mask.SetFloat("_Cull", (float)CullMode.Off);
                _mask.SetFloat("_ZTest", (float)CompareFunction.Always);
                _mask.SetFloat("_ZWrite", 0f);
                _mask.SetFloat("_ColorMask", 0f);
                _mask.SetFloat("_StencilComp", (float)CompareFunction.Always);
                _mask.SetFloat("_StencilPass", (float)StencilOp.Replace);

                // Line: the hull's far side pushed out on screen, drawn only outside the mask.
                _material = new Material(shader) { name = "EliteGold", renderQueue = LineQueue };
                _material.SetFloat(WidthId, 2f * ReferencePixels / ReferenceHeight * (width / DefaultWidth));
                _material.SetFloat("_Pull", DepthPull * Mathf.Max(1f, Mathf.Abs(rig.transform.lossyScale.x)));
                _material.SetFloat("_Cull", (float)CullMode.Front);
                _material.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                _material.SetFloat("_ZWrite", 1f);
                _material.SetFloat("_ColorMask", 15f);
                _material.SetFloat("_StencilComp", (float)CompareFunction.NotEqual);
                _material.SetFloat("_StencilPass", (float)StencilOp.Keep);
            }
            else
            {
                _material = new Material(art.unlit) { name = "EliteGold" };
            }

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

        /// <summary>
        /// Merges a pivot's meshes in its own space with normals welded by
        /// position. On the outline shader the hull keeps its shape and winding
        /// (the shader pushes it out on screen); on the fallback it is pushed
        /// out by <paramref name="worldWidth"/> and its winding reversed.
        /// </summary>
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
                // The fallback reverses the winding so the hull's outer faces are culled and only its far side draws.
                bool reverse = mirrored != !_screenSpace;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    triangles.Add(start + tris[i]);
                    triangles.Add(start + tris[reverse ? i + 2 : i + 1]);
                    triangles.Add(start + tris[reverse ? i + 1 : i + 2]);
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
            float push = _screenSpace ? 0f : worldWidth / ownerScale;
            for (int i = 0; i < vertices.Count; i++)
            {
                var dir = welded[Vector3Int.RoundToInt(vertices[i] * cell)];
                if (dir.sqrMagnitude < 1e-8f) dir = normals[i];
                dir.Normalize();
                normals[i] = dir;
                vertices[i] += dir * push;
            }

            var hull = new Mesh { name = owner.name + " (elite hull)" };
            if (vertices.Count > 65000) hull.indexFormat = IndexFormat.UInt32;
            hull.SetVertices(vertices);
            if (_screenSpace) hull.SetNormals(normals);
            hull.SetTriangles(triangles, 0);
            hull.RecalculateBounds();
            hull.UploadMeshData(true);

            var go = new GameObject(HullName);
            go.transform.SetParent(owner, false);
            go.AddComponent<MeshFilter>().sharedMesh = hull;
            go.AddComponent<OwnedMesh>().Mesh = hull;
            var renderer = go.AddComponent<MeshRenderer>();
            if (_screenSpace) renderer.sharedMaterials = new[] { _mask, _material };
            else renderer.sharedMaterial = _material;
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

        /// <summary>
        /// Breathes the glow and turns it to the camera; the screen-space line
        /// stays a steady #FFBF35, the fallback hull breathes towards pale gold.
        /// Allocates nothing; the gallery steps it by hand.
        /// </summary>
        public void Tick(float dt)
        {
            if (_material == null) return;
            _time += dt;
            float wave = Mathf.Sin(_time * 2.4f) * 0.5f + 0.5f;
            if (!_screenSpace) _material.SetColor(ColorId, Color.Lerp(Gold, PaleGold, wave * 0.6f));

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
            Release(_material);
            Release(_mask);
        }

        private static void Release(Material material)
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }
}
