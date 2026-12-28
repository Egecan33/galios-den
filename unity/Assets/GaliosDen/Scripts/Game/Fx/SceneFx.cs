using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// What drifts through the air of a scene: the Hexmother's loose pages and
    /// the pale motes of somebody leaving. Each is one particle system and one
    /// draw call, built when a scene is staged and gone with its set.
    /// </summary>
    public static class SceneFx
    {
        /// <summary>Pages coming down slowly, turning as they fall, over a box of this size.</summary>
        public static ParticleSystem Pages(GameArt art, Transform parent, Vector3 at, Vector3 box)
        {
            var ps = New("Pages", art.toonBaked, parent, at);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.15f, 0.2f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.21f, 0.27f);
            main.startSizeZ = 0.006f;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Hex(0xE9DDBE).WithAlpha(0.1f), Palette.Hex(0xC9B78F).WithAlpha(0.04f));
            main.gravityModifier = 0.012f;
            main.maxParticles = 40;
            main.prewarm = true;
            var any = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotation3D = true;
            main.startRotationX = any;
            main.startRotationY = any;
            main.startRotationZ = any;
            var emission = ps.emission;
            emission.rateOverTime = 4.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.5f, -0.3f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var turn = ps.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = new ParticleSystem.MinMaxCurve(-1.1f, 1.1f);
            turn.y = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            turn.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            Solid(ps, MeshFactory.Primitive(PrimitiveType.Cube));
            ps.Play();
            return ps;
        }

        /// <summary>Pale motes that rise off somebody who is leaving. Silent until <see cref="ParticleSystem.Play()"/>.</summary>
        public static ParticleSystem Motes(GameArt art, Transform parent, Vector3 at, Vector3 box, Color color, float rate)
        {
            var ps = New("Motes", art.glowAdditive, parent, at);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = color;
            main.gravityModifier = -0.05f;
            main.maxParticles = 140;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.5f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            return ps;
        }

        private static ParticleSystem New(string name, Material material, Transform parent, Vector3 at)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(true);
            return ps;
        }

        private static void Solid(ParticleSystem ps, Mesh mesh)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.enableGPUInstancing = false;
        }
    }
}
