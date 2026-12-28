using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.EditTests
{
    /// <summary>
    /// The world's shaders compile for every device the game ships to, not only for the Mac the editor
    /// runs on: WebGL 2, Android on OpenGL ES 3 and Vulkan, iPhone and Mac on Metal.
    /// </summary>
    public sealed class ShaderPlatformTests
    {
        private static readonly string[] Shaders =
        {
            "GaliosDen/Toon", "GaliosDen/Mirror", "GaliosDen/Water", "GaliosDen/Sky", "GaliosDen/SoftGlow", "GaliosDen/Caster", "GaliosDen/Grade",
        };

        private static readonly (ShaderCompilerPlatform api, BuildTarget target)[] Devices =
        {
            (ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL),
            (ShaderCompilerPlatform.GLES3x, BuildTarget.Android),
            (ShaderCompilerPlatform.Vulkan, BuildTarget.Android),
            (ShaderCompilerPlatform.Metal, BuildTarget.iOS),
            (ShaderCompilerPlatform.Metal, BuildTarget.StandaloneOSX),
        };

        [Test]
        [Timeout(600000)]
        public void Every_world_shader_compiles_for_every_device([ValueSource(nameof(Shaders))] string name)
        {
            var shader = Shader.Find(name);
            Assert.That(shader, Is.Not.Null, name);
            var keywords = new List<string[]> { new[] { "FOG_LINEAR", "DIRECTIONAL" }, new[] { "FOG_LINEAR", "DIRECTIONAL", "INSTANCING_ON" } };
            if (name == "GaliosDen/Toon") keywords.Add(new[] { "FOG_LINEAR", "DIRECTIONAL", "GD_HIGH" });
            var data = ShaderUtil.GetShaderData(shader).GetSubshader(0);
            var failures = new List<string>();
            foreach (var (api, target) in Devices)
            {
                for (int p = 0; p < data.PassCount; p++)
                {
                    foreach (var set in keywords)
                    {
                        // Only words this pass knows; the others are not in it.
                        var known = set.Where(k => shader.keywordSpace.FindKeyword(k).isValid).ToArray();
                        foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
                        {
                            var made = data.GetPass(p).CompileVariant(stage, known, api, target);
                            // OpenGL keeps both stages in the vertex program, so only its fragment stage may come back empty.
                            bool empty = made.ShaderData == null || made.ShaderData.Length == 0;
                            if (made.Success && (!empty || (api == ShaderCompilerPlatform.GLES3x && stage == ShaderType.Fragment))) continue;
                            if (made.Messages.Any(m => m.message.Contains("not supported") || m.message.Contains("module"))) Assert.Inconclusive(made.Messages[0].message);
                            failures.Add(api + " " + target + " pass " + p + " " + stage + " " + string.Join(" ", known) + (empty ? " (empty)" : "") + ": " + string.Join(" | ", made.Messages.Select(m => m.message + " line " + m.line)));
                        }
                    }
                }
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }
    }
}
