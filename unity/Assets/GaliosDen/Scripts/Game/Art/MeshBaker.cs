using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Merges every toon-shaded part under a root into one mesh with the part
    /// colours baked into vertex colours. A corridor segment of ~45 shapes
    /// becomes one draw call, which is what keeps WebGL at 60 fps.
    /// </summary>
    public static class MeshBaker
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");

        public static void Bake(Transform root, Material toon, Material baked)
        {
            var block = new MaterialPropertyBlock();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var toWorldInverse = root.worldToLocalMatrix;

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.sharedMaterial != toon || filter.sharedMesh == null) continue;

                renderer.GetPropertyBlock(block);
                var color = block.GetColor(ColorId);
                float emission = block.GetFloat(EmissionId);
                color.a = Mathf.Clamp01(emission / 3f);

                var mesh = filter.sharedMesh;
                var matrix = toWorldInverse * filter.transform.localToWorldMatrix;
                var normalMatrix = matrix.inverse.transpose;
                int start = vertices.Count;
                var meshVertices = mesh.vertices;
                var meshNormals = mesh.normals;
                for (int i = 0; i < meshVertices.Length; i++)
                {
                    vertices.Add(matrix.MultiplyPoint3x4(meshVertices[i]));
                    normals.Add(normalMatrix.MultiplyVector(meshNormals[i]).normalized);
                    colors.Add(color);
                }

                foreach (int index in mesh.triangles) triangles.Add(start + index);
                Object.Destroy(filter.gameObject);
            }

            if (vertices.Count == 0) return;

            var combined = new Mesh { name = root.name + " (baked)" };
            if (vertices.Count > 65000) combined.indexFormat = IndexFormat.UInt32;
            combined.SetVertices(vertices);
            combined.SetNormals(normals);
            combined.SetColors(colors);
            combined.SetTriangles(triangles, 0);
            combined.RecalculateBounds();

            var go = new GameObject("Baked");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = combined;
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = baked;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
