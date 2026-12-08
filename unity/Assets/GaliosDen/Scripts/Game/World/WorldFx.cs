using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The looping particle systems the world uses: drifting motes, rising
    /// embers, flames, sparks, bubbles and smoke. There are few of them (the
    /// corridor runs two that follow the hero) and each is prewarmed, so a
    /// place is already alive on its first frame.
    /// </summary>
    public sealed class WorldFx
    {
        private readonly GameArt _art;

        public WorldFx(GameArt art)
        {
            _art = art;
        }

        /// <summary>Slow specks drifting in a box: dust, gold motes, moonlit flecks.</summary>
        public ParticleSystem Motes(Transform parent, Vector3 position, Vector3 box, Color color, float rate, float size)
        {
            var ps = Build(parent, "Motes", position, additive: true, max: 160);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            FadeInOut(ps, 0.25f);
            return Start(ps);
        }

        /// <summary>Hot flecks lifting off a surface and burning out on the way up.</summary>
        public ParticleSystem Embers(Transform parent, Vector3 position, Vector3 box, Color color, float rate)
        {
            var ps = Build(parent, "Embers", position, additive: true, max: 120);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Palette.Ember);
            main.gravityModifier = -0.12f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.3f;
            SizeOverLife(ps, 1f, 0f);
            return Start(ps);
        }

        /// <summary>A fire's licking body: additive puffs rising from a small sphere.</summary>
        public ParticleSystem Fire(Transform parent, Vector3 position, Color color, Color core, float size, float rate)
        {
            var ps = Build(parent, "Fire", position, additive: true, max: 80);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * size, 1.3f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f * size, 0.7f * size);
            main.startColor = new ParticleSystem.MinMaxGradient(color, core);
            main.gravityModifier = -0.35f * size;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f * size;
            SizeOverLife(ps, 1f, 0.15f);
            FadeInOut(ps, 0.1f);
            return Start(ps);
        }

        /// <summary>Bright streaks thrown up from a fire, falling back a little as they cool.</summary>
        public ParticleSystem Sparks(Transform parent, Vector3 position, Color color, float rate, float spread)
        {
            var ps = Build(parent, "Sparks", position, additive: true, max: 60);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Palette.Ember);
            main.gravityModifier = 0.15f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = spread;
            shape.rotation = new Vector3(-90, 0, 0);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 1.2f;
            SizeOverLife(ps, 1f, 0f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.5f;
            return Start(ps);
        }

        /// <summary>Bubbles that swell on a liquid surface and pop: a cauldron or a flask.</summary>
        public ParticleSystem Bubbles(Transform parent, Vector3 position, Color color, float radius, float rate, float size)
        {
            var ps = Build(parent, "Bubbles", position, additive: true, max: 40);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90, 0, 0);
            SizeOverLife(ps, 0.3f, 1.2f);
            FadeInOut(ps, 0.2f);
            return Start(ps);
        }

        /// <summary>Soft smoke or steam curling upward, alpha-blended.</summary>
        public ParticleSystem Smoke(Transform parent, Vector3 position, Color color, float radius, float rate, float size)
        {
            var ps = Build(parent, "Smoke", position, additive: false, max: 50);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = -0.04f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90, 0, 0);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;
            SizeOverLife(ps, 0.5f, 1.6f);
            FadeInOut(ps, 0.2f);
            return Start(ps);
        }

        /// <summary>Changes a running system's colour and rate in place, e.g. the corridor motes on a new biome.</summary>
        public static void Restyle(ParticleSystem ps, Color color, float rate)
        {
            var main = ps.main;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
        }

        /// <summary>Runs every system under a root forward, so an edit-mode render shows them mid-flow.</summary>
        public static void Prewarm(Transform root, float seconds)
        {
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Simulate(seconds, false, true, true);
            }
        }

        private ParticleSystem Build(Transform parent, string name, Vector3 position, bool additive, int max)
        {
            var go = new GameObject("FX_" + name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.duration = 4f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = additive ? _art.glowAdditive : _art.glowAlpha;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = additive ? -10 : 0;
            return ps;
        }

        private static ParticleSystem Start(ParticleSystem ps)
        {
            ps.Play();
            return ps;
        }

        private static void SizeOverLife(ParticleSystem ps, float start, float end)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, start, 1, end));
        }

        private static void FadeInOut(ParticleSystem ps, float edge)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, edge), new GradientAlphaKey(1, 1 - edge), new GradientAlphaKey(0, 1) });
            col.color = g;
        }
    }
}
