using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// Every particle effect, configured in code. One-shot effects are pooled
    /// per kind; looping ones (torches, rage aura, dust) are handed out once.
    /// </summary>
    public sealed class FxFactory
    {
        private readonly GameArt _art;
        private readonly Transform _root;
        private readonly Dictionary<string, Queue<ParticleSystem>> _pools = new Dictionary<string, Queue<ParticleSystem>>();
        private readonly Dictionary<ParticleSystem, string> _kinds = new Dictionary<ParticleSystem, string>();
        private readonly List<ParticleSystem> _busy = new List<ParticleSystem>();

        public FxFactory(GameArt art, Transform root)
        {
            _art = art;
            _root = root;
        }

        public bool ReducedMotion { get; set; }

        // ---------- One-shots ----------

        public void Sparks(Vector3 at, Color color, int count = 16, float speed = 6f)
        {
            var ps = Take("sparks", () => Build("Sparks", additive: true, s =>
            {
                var main = s.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                main.gravityModifier = 1.2f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.15f;
                SizeOverLife(s, 1f, 0f);
                Stretch(s);
            }));
            var main2 = ps.main;
            main2.startColor = color;
            main2.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            Fire(ps, at, ReducedMotion ? count / 2 : count);
        }

        public void Shockwave(Vector3 at, Color color, float size = 3f)
        {
            if (ReducedMotion) return;
            var ps = Take("shock", () => Build("Shockwave", additive: true, s =>
            {
                var main = s.main;
                main.startLifetime = 0.28f;
                main.startSpeed = 0f;
                main.startSize = 1f;
                SizeOverLife(s, 0.2f, 1f);
                FadeOut(s);
            }));
            var main2 = ps.main;
            main2.startColor = color.WithAlpha(0.7f);
            main2.startSize = size;
            Fire(ps, at, 1);
        }

        public void SlashArc(Vector3 at, Quaternion facing, Color color)
        {
            var ps = Take("slash", () => Build("Slash", additive: true, s =>
            {
                var main = s.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
                main.startSpeed = 0.6f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 1.0f;
                shape.arc = 150f;
                shape.radiusThickness = 0f;
                shape.rotation = new Vector3(0, 0, 0);
                SizeOverLife(s, 1f, 0.2f);
                FadeOut(s);
            }));
            var main2 = ps.main;
            main2.startColor = color;
            ps.transform.rotation = facing * Quaternion.Euler(-60, 0, 25);
            Fire(ps, at, 26);
        }

        public void Coins(Vector3 at, int count)
        {
            var ps = Take("coins", () => Build("Coins", additive: false, s =>
            {
                var main = s.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
                main.startColor = new ParticleSystem.MinMaxGradient(Palette.Gold, Palette.Ember);
                main.gravityModifier = 2.2f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 35f;
                shape.radius = 0.2f;
                shape.rotation = new Vector3(-90, 0, 0);
                var collision = s.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.Planes;
                collision.dampen = 0.4f;
                collision.bounce = 0.5f;
                var plane = new GameObject("CoinFloor").transform;
                plane.SetParent(s.transform, false);
                plane.localPosition = Vector3.zero;
                collision.SetPlane(0, plane);
                SizeOverLife(s, 1f, 0.6f);
            }, solid: true));
            // Keep the bounce plane on the floor wherever the burst happens.
            var floor = ps.transform.Find("CoinFloor");
            if (floor != null) floor.position = new Vector3(at.x, 0.02f, at.z);
            Fire(ps, at, Mathf.Clamp(count, 4, 30));
        }

        public void Poof(Vector3 at, Color color, float size = 1f)
        {
            var ps = Take("poof", () => Build("Poof", additive: false, s =>
            {
                var main = s.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
                main.gravityModifier = -0.15f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.4f;
                SizeOverLife(s, 0.6f, 1.3f);
                FadeOut(s);
            }));
            var main2 = ps.main;
            main2.startColor = color.WithAlpha(0.7f);
            main2.startSize = new ParticleSystem.MinMaxCurve(0.5f * size, 1.0f * size);
            Fire(ps, at, 14);
        }

        public void Sparkle(Vector3 at, Color color, float radius = 0.8f, int count = 18)
        {
            var ps = Take("sparkle", () => Build("Sparkle", additive: true, s =>
            {
                var main = s.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                main.gravityModifier = -0.6f;
                SizeOverLife(s, 1f, 0f);
            }));
            var main2 = ps.main;
            main2.startColor = color;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90, 0, 0);
            Fire(ps, at, count);
        }

        // ---------- Loops ----------

        public ParticleSystem TorchFlame(Transform parent, Color color)
        {
            var ps = Build("TorchFlame", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                main.startColor = new ParticleSystem.MinMaxGradient(color, Palette.Ember);
                main.gravityModifier = -0.4f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 18f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.06f;
                SizeOverLife(s, 1f, 0.1f);
            });
            ps.transform.SetParent(parent, false);
            ps.Play();
            return ps;
        }

        public ParticleSystem Aura(Transform parent, Color color)
        {
            var ps = Build("Aura", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
                main.startColor = color;
                main.gravityModifier = -0.5f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 26f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.55f;
                shape.rotation = new Vector3(90, 0, 0);
                SizeOverLife(s, 1f, 0f);
            });
            ps.transform.SetParent(parent, false);
            ps.transform.localPosition = new Vector3(0, 0.2f, 0);
            return ps;
        }

        public ParticleSystem Dust(Transform parent)
        {
            var ps = Build("Dust", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = 6f;
                main.startSpeed = 0.08f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = Palette.Ember.WithAlpha(0.35f);
                main.maxParticles = 120;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 14f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(6f, 4f, 14f);
                var noise = s.noise;
                noise.enabled = true;
                noise.strength = 0.15f;
                noise.frequency = 0.3f;
                FadeInOut(s);
            });
            ps.transform.SetParent(parent, false);
            ps.transform.localPosition = new Vector3(0, 2f, 6f);
            ps.Play();
            return ps;
        }

        /// <summary>Returns finished one-shots to their pools. Call once a frame.</summary>
        public void Tick()
        {
            for (int i = _busy.Count - 1; i >= 0; i--)
            {
                var ps = _busy[i];
                if (ps == null)
                {
                    _busy.RemoveAt(i);
                    continue;
                }

                if (ps.IsAlive(true)) continue;
                _busy.RemoveAt(i);
                ps.gameObject.SetActive(false);
                _pools[_kinds[ps]].Enqueue(ps);
            }
        }

        // ---------- Plumbing ----------

        private ParticleSystem Take(string kind, System.Func<ParticleSystem> create)
        {
            if (!_pools.TryGetValue(kind, out var pool))
            {
                pool = new Queue<ParticleSystem>();
                _pools[kind] = pool;
            }

            var ps = pool.Count > 0 ? pool.Dequeue() : create();
            _kinds[ps] = kind;
            ps.gameObject.SetActive(true);
            return ps;
        }

        private void Fire(ParticleSystem ps, Vector3 at, int count)
        {
            ps.transform.position = at;
            ps.Emit(count);
            if (!_busy.Contains(ps)) _busy.Add(ps);
        }

        private ParticleSystem Build(string name, bool additive, System.Action<ParticleSystem> configure, bool solid = false)
        {
            var go = new GameObject("FX_" + name);
            go.transform.SetParent(_root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = solid ? _art.glowAlpha : additive ? _art.glowAdditive : _art.glowAlpha;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = additive ? -10 : 0;

            configure(ps);
            return ps;
        }

        private static void SizeOverLife(ParticleSystem ps, float start, float end)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, start, 1, end));
        }

        private static void FadeOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        private static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        private static void Stretch(ParticleSystem ps)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.2f;
        }
    }
}
