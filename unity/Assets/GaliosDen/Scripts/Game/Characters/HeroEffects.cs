using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The parts of a hero that are not baked into the toon meshes because
    /// they fade, glow, billboard or float: the Haunted parent's ghost, the
    /// Hothead's steam, the Night-Blind lantern's halo, the Echo Blade's
    /// afterimage, the Ghost-Touched aura, the alchemist's still puffs and the
    /// floating star and cloud. Each costs one draw call; most heroes have
    /// none of them.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static readonly Color GhostTint = Palette.Hex(0xBFE6FF);
        private static readonly Vector3 GhostLight = new Vector3(-0.4f, 0.8f, -0.45f);

        /// <summary>Where the ghost floats, beside the off shoulder in rig space; always screen left.</summary>
        private static readonly Vector3 GhostPlace = new Vector3(-0.84f, 1.25f, -0.05f);
        private const float GhostScale = 0.66f;

        private void Extras(Frame f, HeroModel model)
        {
            var art = _kit.Art;
            model.Anchors(f.SparkPivot, f.TipPivot, f.ShieldPivot, f.ThrowPivot, f.CastPivot);
            if (f.Floaters.Count > 0) model.SetFloaters(f.Floaters.ToArray());

            if (f.Has(GeneId.Haunted)) Ghost(f, model, art);
            if (f.Has(GeneId.Hothead)) model.SetSteam(Steam(f, art));
            if (f.Lantern != null) LanternGlow(f, model, art);
            if (f.Has(GeneId.EchoBlade)) Echo(f, model, art);
            if (f.Has(GeneId.GhostTouched)) Aura(f, model, art);
            if (f.Spec.HeroClass == HeroClassId.Alchemist) model.SetStill(StillPuffs(f, art));
        }

        // ---------- Ghost ----------

        /// <summary>
        /// The parent watches over the heir: a small see-through bust with the
        /// parent's own hair, beard and colours, trailing off into a wisp.
        /// Without a parent look the ghost is an older take on the heir.
        /// </summary>
        private static void Ghost(Frame f, HeroModel model, GameArt art)
        {
            var look = f.Spec.ParentLook ?? f.Spec.Look;
            bool elder = !f.Spec.ParentLook.HasValue;
            var root = new GameObject("Ghost").transform;
            root.SetParent(f.Rig.transform, false);
            root.localPosition = GhostPlace;
            root.localScale = Vector3.one * GhostScale;

            var k = new HeroKit();
            float a = 0.62f;
            var skin = Ghostly(HeroLooks.Skin(look), 0.55f, a);
            var hair = Ghostly(elder ? Color.Lerp(HeroLooks.Hair(look), HeroLooks.GreyHair, 0.6f) : HeroLooks.Hair(look), 0.45f, a);
            var cloth = Ghostly(HeroLooks.Crest(look), 0.5f, a * 0.85f);
            var eye = new Color(0.12f, 0.2f, 0.35f, 0.95f);

            // Body: shoulders into a tapering wisp.
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0, -0.12f, 0), new Vector3(0.62f, 0.5f, 0.45f), cloth);
            k.Shape(root, PrimitiveType.Capsule, new Vector3(0, -0.42f, -0.02f), new Vector3(0.42f, 0.32f, 0.34f), cloth);
            k.Shape(root, PrimitiveType.Capsule, new Vector3(0.05f, -0.72f, -0.05f), new Vector3(0.24f, 0.2f, 0.2f), new Color(cloth.r, cloth.g, cloth.b, a * 0.6f), new Vector3(0, 0, 12));
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0.1f, -0.92f, -0.08f), new Vector3(0.12f, 0.16f, 0.12f), new Color(cloth.r, cloth.g, cloth.b, a * 0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shape(root, PrimitiveType.Capsule, new Vector3(0.33f * s, -0.22f, 0.02f), new Vector3(0.16f, 0.2f, 0.16f), cloth, new Vector3(0, 0, 18f * s));
            }

            // Head.
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.36f, 0), new Vector3(0.5f, 0.5f, 0.5f), skin);
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.28f, 0.03f), new Vector3(0.44f, 0.3f, 0.42f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0.1f * s, 0.38f, 0.215f), new Vector3(0.09f, 0.11f, 0.06f), eye);
            }

            var style = HeroLooks.Style(look);
            if (style != HairStyle.Shaved)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.46f, -0.05f), new Vector3(0.54f, 0.42f, 0.52f), hair);
                if (style == HairStyle.Long || style == HairStyle.Braids)
                    k.Shape(root, PrimitiveType.Capsule, new Vector3(0, 0.22f, -0.2f), new Vector3(0.46f, 0.26f, 0.16f), hair);
                if (style == HairStyle.Ponytail)
                    k.Shape(root, PrimitiveType.Capsule, new Vector3(0, 0.36f, -0.3f), new Vector3(0.13f, 0.18f, 0.13f), hair, new Vector3(30, 0, 0));
                if (style == HairStyle.Curly)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i / 6f * Mathf.PI * 2f;
                        k.Shape(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(ang) * 0.24f, 0.5f, -0.06f + Mathf.Sin(ang) * 0.2f), Vector3.one * 0.18f, hair);
                    }
                }
            }

            var beard = elder ? BeardStyle.Full : HeroLooks.Beard(look);
            if (beard == BeardStyle.Full || beard == BeardStyle.Long)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.23f, 0.1f), new Vector3(0.4f, 0.3f, 0.36f), hair);
                if (beard == BeardStyle.Long) k.Shape(root, PrimitiveType.Capsule, new Vector3(0, 0.08f, 0.15f), new Vector3(0.24f, 0.2f, 0.18f), hair);
            }

            var body = k.BakeTranslucent(root, art.glowAlpha, GhostLight);

            // A soft halo behind it and a few wisps falling off the tail.
            var halo = Billboard(root, "GhostHalo", new Vector3(0, 0.0f, -0.1f), 1.9f, art.glowAlpha);
            var haloColor = new Color(GhostTint.r, GhostTint.g, GhostTint.b, 0.3f);
            var trail = Particles(root, "GhostTrail", art.glowAdditive, 40);
            trail.transform.localPosition = new Vector3(0.08f, -0.85f, -0.05f);
            var main = trail.main;
            main.startLifetime = 1.1f;
            main.startSpeed = 0.15f;
            main.startSize = 0.16f;
            main.startColor = new Color(GhostTint.r, GhostTint.g, GhostTint.b, 0.45f);
            main.gravityModifier = -0.04f;
            var emission = trail.emission;
            emission.rateOverTime = 7f;
            var shape = trail.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            FadeAndShrink(trail);
            trail.Play();

            model.SetGhost(root, body, halo, halo.GetComponent<Renderer>(), haloColor, trail);
        }

        private static Color Ghostly(Color c, float pull, float alpha)
        {
            var g = Color.Lerp(c, GhostTint, pull);
            g.a = alpha;
            return g;
        }

        // ---------- Steam, still, lantern, echo, aura ----------

        /// <summary>Hothead: puffs out of both ears, rising and spreading.</summary>
        private static ParticleSystem Steam(Frame f, GameArt art)
        {
            var ps = Particles(f.Head, "Steam", art.glowAlpha, 30);
            ps.transform.localPosition = new Vector3(0, 0.1f, -0.02f);
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 0.7f;
            main.startSize = 0.13f;
            main.startColor = new Color(1f, 1f, 1f, 0.7f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
            shape.radius = 0.28f;
            shape.radiusMode = ParticleSystemShapeMultiModeValue.Random;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
            FadeOnly(ps);
            return ps;
        }

        private static ParticleSystem StillPuffs(Frame f, GameArt art)
        {
            var ps = Particles(f.Body, "StillPuffs", art.glowAlpha, 12);
            ps.transform.localPosition = f.StillTop;
            var main = ps.main;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.35f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.85f, 1f, 0.9f, 0.6f);
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            FadeOnly(ps);
            return ps;
        }

        private static void LanternGlow(Frame f, HeroModel model, GameArt art)
        {
            var baked = f.Lantern.Find("Baked");
            if (baked == null) return;
            var halo = Billboard(f.Lantern, "LanternHalo", new Vector3(0, -0.22f, 0), 0.34f, art.glowAdditive);
            model.SetLantern(baked.GetComponent<Renderer>(), halo, halo.GetComponent<Renderer>(), new Color(1f, 0.72f, 0.32f, 0.7f));
        }

        /// <summary>Echo Blade: a cyan copy of the weapon that trails it a moment behind.</summary>
        private static void Echo(Frame f, HeroModel model, GameArt art)
        {
            var weapon = f.SparkPivot != null ? f.SparkPivot.parent : null;
            var baked = weapon != null ? weapon.Find("Baked") : null;
            if (baked == null) return;
            var source = baked.GetComponent<MeshFilter>().sharedMesh;
            var mesh = Object.Instantiate(source);
            mesh.name = "EchoBlade";
            var colors = mesh.colors;
            var uv = new Vector2[colors.Length];
            var cyan = new Color(0.45f, 0.95f, 1f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                var c = colors[i];
                colors[i] = Color.Lerp(new Color(c.r, c.g, c.b, 1f), cyan, 0.75f) * 0.55f;
                uv[i] = new Vector2(0.5f, 0.5f);
            }

            mesh.colors = colors;
            mesh.uv = uv;
            var go = new GameObject("Echo");
            go.transform.SetParent(f.Rig.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = art.glowAdditive;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            go.AddComponent<BakedMesh>().Mesh = mesh;
            model.SetEcho(go.transform, weapon);
        }

        /// <summary>Ghost-Touched: a pale glow behind the body that breathes slowly.</summary>
        private static void Aura(Frame f, HeroModel model, GameArt art)
        {
            var halo = Billboard(f.Rig.transform, "Aura", new Vector3(0, f.Hip + 0.55f, -0.25f), 2.6f, art.glowAlpha);
            model.SetAura(halo, halo.GetComponent<Renderer>(), new Color(0.75f, 0.88f, 1f, 0.38f));
        }

        // ---------- Helpers ----------

        private static Transform Billboard(Transform parent, string name, Vector3 position, float size, Material material)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            return t;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void FadeOnly(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        private static void FadeAndShrink(ParticleSystem ps)
        {
            FadeOnly(ps);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.2f));
        }
    }
}
