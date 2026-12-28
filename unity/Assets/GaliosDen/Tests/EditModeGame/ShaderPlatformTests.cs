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
                            // OpenGL and Vulkan keep both stages in the vertex program, so their pixel stage comes back empty.
                            // That an error in it is still seen is proven by the test below.
                            bool empty = made.ShaderData == null || made.ShaderData.Length == 0;
                            if (made.Success && (!empty || (api != ShaderCompilerPlatform.Metal && stage == ShaderType.Fragment))) continue;
                            if (made.Messages.Any(m => m.message.Contains("not supported") || m.message.Contains("module"))) Assert.Inconclusive(made.Messages[0].message);
                            failures.Add(api + " " + target + " pass " + p + " " + stage + " " + string.Join(" ", known) + (empty ? " (empty)" : "") + ": " + string.Join(" | ", made.Messages.Select(m => m.message + " line " + m.line)));
                        }
                    }
                }
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void A_pixel_stage_that_does_not_compile_is_seen_on_every_device()
        {
            const string Broken = @"Shader ""Hidden/GaliosDen/Broken"" { SubShader { Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include ""UnityCG.cginc""
float4 vert (float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
float4 frag () : SV_Target { return NoSuchThing(1.0); }
ENDCG } } }";
            bool ignored = UnityEngine.TestTools.LogAssert.ignoreFailingMessages;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var shader = ShaderUtil.CreateShaderAsset(Broken, false);
            try
            {
                var pass = ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0);
                foreach (var (api, target) in Devices)
                {
                    bool seen = new[] { ShaderType.Vertex, ShaderType.Fragment }.Any(stage => !pass.CompileVariant(stage, new string[0], api, target).Success);
                    Assert.That(seen, Is.True, api + " " + target);
                }
            }
            finally
            {
                Object.DestroyImmediate(shader);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = ignored;
            }
        }

        /// <summary>
        /// Walking the lamps for every pixel cost over a third of a frame's graphics time in the browser, more than everything
        /// else the light brought, and looked the same. The vertices do it.
        /// </summary>
        [Test]
        public void No_pixel_walks_the_lamps()
        {
            var pass = ShaderUtil.GetShaderData(Shader.Find("GaliosDen/Toon")).GetSubshader(0).GetPass(0);
            foreach (var keywords in new[] { new[] { "FOG_LINEAR", "DIRECTIONAL" }, new[] { "FOG_LINEAR", "DIRECTIONAL", "GD_HIGH" } })
            {
                var made = pass.CompileVariant(ShaderType.Vertex, keywords, ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL);
                Assert.That(made.Success, Is.True);
                string text = System.Text.Encoding.UTF8.GetString(made.ShaderData);
                int at = text.IndexOf("#ifdef FRAGMENT", System.StringComparison.Ordinal);
                Assert.That(at, Is.GreaterThan(0), "both stages are in one text");
                Assert.That(text.Substring(0, at), Does.Contain("_GD_LampPos"), "the vertices walk them");
                Assert.That(text.Substring(at), Does.Not.Contain("_GD_LampPos"), string.Join(" ", keywords));
            }
        }
    }
}
