using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Builds characters and props from shapes. Every part shares one material
    /// and gets its colour through a MaterialPropertyBlock, so a whole cast
    /// costs a handful of materials.
    /// </summary>
    public sealed class ModelKit
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");

        private readonly GameArt _art;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public ModelKit(GameArt art)
        {
            _art = art;
        }

        public GameArt Art => _art;

        public Transform Pivot(Transform parent, string name, Vector3 localPosition, Vector3 localEuler = default)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localEulerAngles = localEuler;
            return t;
        }

        public Transform Box(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Box", MeshFactory.Primitive(PrimitiveType.Cube), position, scale, euler, color, emission);

        public Transform Ball(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Ball", MeshFactory.Primitive(PrimitiveType.Sphere), position, scale, euler, color, emission);

        public Transform Pill(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Pill", MeshFactory.Primitive(PrimitiveType.Capsule), position, scale, euler, color, emission);

        public Transform Can(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Can", MeshFactory.Primitive(PrimitiveType.Cylinder), position, scale, euler, color, emission);

        public Transform Cone(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Cone", MeshFactory.Cone, position, scale, euler, color, emission);

        public Transform Ring(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Part(parent, "Ring", MeshFactory.Torus, position, scale, euler, color, emission);

        /// <summary>A shape that ignores lighting: eyes, flames, runes.</summary>
        public Transform Glow(Transform parent, Vector3 position, Vector3 scale, Color color, PrimitiveType shape = PrimitiveType.Sphere)
        {
            var t = Part(parent, "Glow", MeshFactory.Primitive(shape), position, scale, Vector3.zero, color, 0, _art.unlit);
            return t;
        }

        /// <summary>A cartoon eye: white ball, dark pupil looking at the camera side.</summary>
        public Transform Eye(Transform parent, Vector3 position, float size, Color? iris = null)
        {
            var eye = Pivot(parent, "Eye", position);
            Ball(eye, Vector3.zero, Vector3.one * size, Color.white).GetComponent<Renderer>();
            var pupilColor = iris ?? new Color(0.08f, 0.06f, 0.1f);
            Ball(eye, new Vector3(0, 0, -size * 0.38f), Vector3.one * size * 0.55f, pupilColor);
            Glow(eye, new Vector3(size * 0.12f, size * 0.14f, -size * 0.62f), Vector3.one * size * 0.16f, Color.white);
            return eye;
        }

        /// <summary>A soft dark disc on the floor under a character.</summary>
        public Transform BlobShadow(Transform parent, float radius)
        {
            var go = new GameObject("BlobShadow");
            var t = go.transform;
            t.SetParent(parent, false);
            // Over slabs, carpets and their borders, under the lamps' pools.
            t.localPosition = new Vector3(0, 0.034f, 0);
            t.localEulerAngles = new Vector3(90, 0, 0);
            t.localScale = new Vector3(radius * 2, radius * 2, 1);
            go.AddComponent<MeshFilter>().sharedMesh = Blob;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _art.glowAlpha;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _block.Clear();
            _block.SetColor(ColorId, new Color(0.05f, 0.02f, 0.09f, 0.82f));
            renderer.SetPropertyBlock(_block);
            return t;
        }

        private static Mesh _blob;

        /// <summary>
        /// The shadow under a figure, one unit across in the XY plane: tight and
        /// dark between the feet, then a wide soft skirt. Two layers in one mesh,
        /// so it is still a single draw.
        /// </summary>
        private static Mesh Blob
        {
            get
            {
                if (_blob != null) return _blob;
                float[] radii = { 0f, 0.2f, 0.32f, 0.45f, 0.62f };
                float[] alpha = { 1f, 0.92f, 0.56f, 0.24f, 0f };
                const int sides = 20;
                var b = new WorldMeshBuilder();
                Vector3 At(int ring, int i)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radii[ring];
                }

                for (int ring = 0; ring + 1 < radii.Length; ring++)
                {
                    Color inner = new Color(1, 1, 1, alpha[ring]), outer = new Color(1, 1, 1, alpha[ring + 1]);
                    for (int i = 0; i < sides; i++) b.Quad(At(ring, i), At(ring + 1, i), At(ring + 1, i + 1), At(ring, i + 1), inner, outer, outer, inner);
                }

                _blob = b.ToMesh("GD_Blob");
                return _blob;
            }
        }

        public void Recolor(Renderer renderer, Color color, float emission = 0)
        {
            renderer.GetPropertyBlock(_block);
            _block.SetColor(ColorId, color);
            _block.SetFloat(EmissionId, emission);
            renderer.SetPropertyBlock(_block);
        }

        private Transform Part(Transform parent, string name, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler,
            Color color, float emission, Material material = null)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            t.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material != null ? material : _art.toon;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            _block.Clear();
            _block.SetColor(ColorId, color);
            if (material == null)
            {
                _block.SetFloat(EmissionId, emission);
                _block.SetFloat(RimId, 0.35f);
            }

            renderer.SetPropertyBlock(_block);
            return t;
        }
    }
}
